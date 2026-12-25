using DivaModManager.Common.Config;
using DivaModManager.Common.Helpers;
using DivaModManager.Common.MessageWindow;
using DivaModManager.Features.Debug;
using DivaModManager.Features.Download;
using DivaModManager.Features.Extract;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace DivaModManager
{
    public partial class App : Application
    {
        public static readonly string Version = Assembly.GetExecutingAssembly().GetName().Version.ToString();

        public static readonly string TestVersion = "";

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int nIndex);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        // 定義定数
        const uint SWP_NOSIZE = 0x0001;
        const uint SWP_SHOWWINDOW = 0x0040;
        const uint SWP_NOZORDER = 0x0004;
        const int SW_RESTORE = 9;
        const int SM_CXSCREEN = 0;
        const int SM_CYSCREEN = 1;

        //public App()
        //{
        //    this.DispatcherUnhandledException += (s, e) =>
        //    {
        //        MessageBox.Show(e.Exception.ToString(), "UnhandledException");
        //        e.Handled = true;
        //    };
        //    AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        //    {
        //        MessageBox.Show(e.ExceptionObject.ToString(), "DomainUnhandled");
        //    };
        //    TaskScheduler.UnobservedTaskException += (s, e) =>
        //    {
        //        MessageBox.Show(e.Exception.ToString(), "TaskUnhandled");
        //    };
        //}

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            this.ShutdownMode = ShutdownMode.OnExplicitShutdown;
#if MODE_TESTS
            Dispatcher.InvokeAsync(async ()=>{await GuardTests.Test();Shutdown();});
            return;
#endif
            if(e.Args.Length==1 && e.Args[0]=="--check")
            {
                Dispatcher.InvokeAsync(async ()=>{
                    try {GuardDialog.Tell(await Diagnostics.Check());}
                    catch(Exception ex){GuardDialog.Tell("防護自我檢查未通過。請先排除問題再使用。\n"+ex.Message);}
                    Shutdown();
                });
                return;
            }

            Logger.Init(e);
            var args = ObjectDumper.Dump(e.Args, "e.Args");
            Logger.WriteLine($"App.OnStartup Start. Version:{Version}", LoggerType.Debug, dump: args);

            // 正常終了時、異常終了時のイベントハンドラ
            Exit += App_Exit;
            DispatcherUnhandledException += App_DispatcherUnhandledException;

            // 設定ファイル初期化
            // 初期化順をミスるとNull Pointer Exceptionで落ちるので注意
            if (!WindowList.InitWindowList())
            {
                Environment.Exit(0);
            }
            if (!Global.IsWindows)
            {
                Environment.Exit(0);
            }
            if (Global.IsWine)
            {
                var ret = WindowHelper.MessageBoxOpen(78);
                if (ret == MessageBoxResult.Cancel)
                {
                    Environment.Exit(0);
                }
            }

            ConfigJson.InitConfig();
            ConfigJson.SetupGame();

            ConfigTomlDmm.InitToml();

            SetLanguage();

            if (Global.ConfigToml.GitHubSposorsWindow || Global.IsUpdateConfigVersion)
            {
                var resWindow = WindowHelper.DMMWindowOpenAsync(87).Result;
                if (resWindow == WindowHelper.WindowCloseStatus.YesCheck) { Global.ConfigToml.GitHubSposorsWindow = false; }
            }

            if ((int)Logger.Mode >= (int)Logger.DEBUG_MODE.DEBUG && Global.ConfigToml.DebugDialog)
            {
                var resWindow = WindowHelper.DMMWindowOpenAsync(42).Result;
                if (resWindow == WindowHelper.WindowCloseStatus.YesCheck) { Global.ConfigToml.DebugDialog = false; }
            }

            
            Extractor.InitSevenZipLocal();
            //Extractor.InitWinRar();

            // Safe Diva Mod Manager: URL registration is controlled by Setup.
            InitHttpClientSetting();

            // check arguments
            var argsIndex = e.Args.ToList().IndexOf("-download");

            var noneOtherProcess = -1;

            // -downloadの場合は既存プロセスチェックを行わない(起動中にワンクリックインストールを押したら落ちるので)
            if (argsIndex != -1 && argsIndex+1<e.Args.Length)
            {
                if (Application.Current.Dispatcher.CheckAccess())
                {
                    new ModDownloader().Download(e.Args[argsIndex + 1]);
                }
            }
            else
            {
                noneOtherProcess = IsAlreadyRunningOtherProcess();
            }

            if (noneOtherProcess == 0)
            {
                ShutdownMode = ShutdownMode.OnMainWindowClose;

                MainWindow mw = new(e);
                MainWindow = mw;
                mw.Show();
            }
            else if (noneOtherProcess > 0)
            {
                Logger.WriteLine($"App.OnStartup End (other instance already running).", LoggerType.Debug, dump: args);
                Environment.Exit(0);
            }
            Logger.WriteLine($"App.OnStartup End.", LoggerType.Debug, dump: args);
        }

        private static string TryGetProcessFileName(Process p)
        {
            try
            {
                return p.MainModule?.FileName;
            }
            catch
            {
                return null;
            }
        }

        private static List<Process> GetOtherRunningProcesses()
        {
            List<Process> otherProsessList = new();
            Process currentProcess = Process.GetCurrentProcess();
            string currentFileName = TryGetProcessFileName(currentProcess);
            if (string.IsNullOrEmpty(currentFileName))
            {
                return otherProsessList;
            }

            foreach (var p in Process.GetProcessesByName(currentProcess.ProcessName))
            {
                if (p.Id != currentProcess.Id &&
                    string.Equals(TryGetProcessFileName(p), currentFileName, StringComparison.OrdinalIgnoreCase))
                {
                    otherProsessList.Add(p);
                }
            }

            return otherProsessList;
        }

        public static int IsAlreadyRunningOtherProcess(bool killOtherProccess = true, [CallerMemberName] string caller = "")
        {
            string MeInfo = Logger.GetMeInfo(new StackFrame());
            string ParamInfo = $"caller:{caller}, id:{Thread.CurrentThread.ManagedThreadId}, Global.IsMainWindowLoaded:{Global.IsMainWindowLoaded}, Global.IsModGridLoaded:{Global.IsModGridLoaded}";
            //Logger.WriteLine(string.Join(" ", MeInfo, $"Start."), LoggerType.Debug, param: ParamInfo);

            List<Process> otherProsessList = GetOtherRunningProcesses();
            if (otherProsessList.Count > 0 && killOtherProccess)
            {
                if (KilledAlreadyRunningOtherProcess(caller))
                {
                    return 0;
                }
            }

            //Logger.WriteLine(string.Join(" ", MeInfo, $"End.", $"Return:{otherProsessList.Count}"), LoggerType.Debug, param: ParamInfo);
            return otherProsessList.Count;
        }

        protected static bool KilledAlreadyRunningOtherProcess([CallerMemberName] string caller = "")
        {
            string MeInfo = Logger.GetMeInfo(new StackFrame());
            string ParamInfo = $"caller:{caller}, id:{Thread.CurrentThread.ManagedThreadId}, Global.IsMainWindowLoaded:{Global.IsMainWindowLoaded}, Global.IsModGridLoaded:{Global.IsModGridLoaded}";
            //Logger.WriteLine(string.Join(" ", MeInfo, $"Start."), LoggerType.Debug, param: ParamInfo);

            var ret = true;
            List<Process> otherProsessList = GetOtherRunningProcesses();
            if (otherProsessList.Count != 0)
            {
                var dumpStr = ObjectDumper.Dump(otherProsessList, "otherProsessList");
                var paramStr = $"[otherProsessList.Count:{otherProsessList.Count}]";
                Logger.WriteLine("", LoggerType.Debug, param: paramStr, dump: dumpStr);
                var cnt = 0;
                foreach (Process p in otherProsessList)
                {
                    bool responding;
                    try
                    {
                        if (p.HasExited)
                        {
                            continue;
                        }
                        responding = p.Responding;
                    }
                    catch
                    {
                        continue;
                    }

                    if (!responding)
                    {
                        cnt++;
                        var resMessageBox = MessageBox.Show($"DivaModManager by Enomoto ({cnt}) is already running but is not responding.\nDo you want to force quit it?", "Warning", MessageBoxButton.OKCancel, MessageBoxImage.Exclamation);
                        if (resMessageBox == MessageBoxResult.OK)
                        {
                            try
                            {
                                p.Kill();
                            }
                            catch (Exception ex)
                            {
                                ret = false;
                                MessageBox.Show($"Couldn't kill the process ({ex.Message})", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                        else
                        {
                            ret = false;
                        }
                    }
                    else
                    {
                        try
                        {
                            // 応答しているプロセスが存在する場合、アクティブにして画面内に移動
                            ActiveAndMoveRunningProcess(p);
                            Logger.WriteLine(string.Join(" ", MeInfo, "Other Process ActiveAndMoveRunningProcess."), LoggerType.Debug, param: ParamInfo);
                            ret = false;
                        }
                        catch (ArgumentException)
                        {
                            // 応答しているプロセスが見つからなかった場合、killする
                            try
                            {
                                if (!p.HasExited)
                                {
                                    p.Kill();
                                }
                                Logger.WriteLine(string.Join(" ", MeInfo, "Other Process Killed."), LoggerType.Debug, param: ParamInfo);
                            }
                            catch (Exception ex)
                            {
                                Logger.WriteLine(string.Join(" ", MeInfo, $"Other Process Kill skipped ({ex.Message})."), LoggerType.Debug, param: ParamInfo);
                            }
                        }
                    }
                }
            }
            //Logger.WriteLine(string.Join(" ", MeInfo, "End."), LoggerType.Debug, param: ParamInfo);
            return ret;
        }

        private static IntPtr FindProcessWindowHandle(Process p)
        {
            try
            {
                p.Refresh();
                if (p.HasExited)
                {
                    return IntPtr.Zero;
                }

                IntPtr mainWindowHandle = p.MainWindowHandle;
                if (mainWindowHandle != IntPtr.Zero)
                {
                    return mainWindowHandle;
                }
            }
            catch
            {
                return IntPtr.Zero;
            }

            uint targetPid = (uint)p.Id;
            IntPtr foundHandle = IntPtr.Zero;
            EnumWindows((hWnd, _) =>
            {
                GetWindowThreadProcessId(hWnd, out uint pid);
                if (pid == targetPid && IsWindowVisible(hWnd))
                {
                    foundHandle = hWnd;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            return foundHandle;
        }

        private static void ActiveAndMoveRunningProcess(Process p)
        {
            // 応答するが画面に表示されないプロセスはここでエラーになる
            IntPtr mainWindowHandle = FindProcessWindowHandle(p);
            if (mainWindowHandle == IntPtr.Zero)
            {
                throw new ArgumentException($"Process '{p.Id}' has no visible window.");
            }

            if (IsIconic(mainWindowHandle))
            {
                ShowWindow(mainWindowHandle, SW_RESTORE);
            }
            SetForegroundWindow(mainWindowHandle);

            MessageBox.Show("DivaModManager by Enomoto is already running", "Warning", MessageBoxButton.OK, MessageBoxImage.Exclamation);

            if (IsIconic(mainWindowHandle))
            {
                ShowWindow(mainWindowHandle, SW_RESTORE);
            }

            if (!IsZoomed(mainWindowHandle))
            {
                int width = 1024;
                int height = 576;
                if (GetWindowRect(mainWindowHandle, out RECT rect))
                {
                    int rectWidth = rect.Right - rect.Left;
                    int rectHeight = rect.Bottom - rect.Top;
                    if (rectWidth > 0 && rectHeight > 0)
                    {
                        width = rectWidth;
                        height = rectHeight;
                    }
                }

                int screenWidth = GetSystemMetrics(SM_CXSCREEN);
                int screenHeight = GetSystemMetrics(SM_CYSCREEN);
                int x = Math.Max(0, (screenWidth - width) / 2);
                int y = Math.Max(0, (screenHeight - height) / 2);

                // ウィンドウを最前面に移動し、表示状態にする
                // IntPtr.Zero後の引数が座標X、Y
                SetWindowPos(mainWindowHandle, IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_SHOWWINDOW);
            }

            SetForegroundWindow(mainWindowHandle);
        }

        private void App_Exit(object sender, EventArgs e)
        {
            string MeInfo = Logger.GetMeInfo(new StackFrame());
            string ParamInfo = $"id:{Thread.CurrentThread.ManagedThreadId}";
            Logger.WriteLine($"{MeInfo} Start.", LoggerType.Debug);

            ConfigJson.UpdateConfig();
            Global.ConfigToml.Update();
            Global.GBclient.Dispose();
            Global.DMAclient.Dispose();
            Global.GitHubclient.Dispose();

#if DEBUG
#else
            Logger.WriteLine(string.Join(" ", MeInfo, $"Dump:\n{ObjectDumper.Dump(Global.ConfigJson, "Global.ConfigJson")}"), LoggerType.Debug, param: ParamInfo);
#endif
            Logger.WriteLine(string.Join(" ", MeInfo, $"Dump:\n{ObjectDumper.Dump(Global.ConfigToml, "Global.ConfigToml")}"), LoggerType.Debug, param: ParamInfo);
            Logger.WriteLine($"{MeInfo} End.", LoggerType.Debug);
            Logger.WriteOut();
            Logger.OpenEditor();
            Environment.Exit(0);
        }

        private static void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            string MeInfo = Logger.GetMeInfo(new StackFrame());
            string ParamInfo = $"id:{Thread.CurrentThread.ManagedThreadId},\n" +
                $"e.Exception.Message:{e.Exception.Message}\n" +
                $"e.Exception.Message:{e.Exception.Message},\n" +
                $"e.Exception.Demystify().StackTrace:{e.Exception.Demystify().StackTrace}";
            Logger.WriteLine(string.Join(" ", MeInfo, $"Start."), LoggerType.Info, param: ParamInfo);

            // メッセージを表示して終了
            var message = $"Save a screenshot of this message or contact the developer with the text you see after the process is complete.\n\n\nUnhandled exception occured:\n{e.Exception.Message}\n\nInner Exception:\n{e.Exception.Demystify().InnerException}" +
                $"\n\nStack Trace:\n{e.Exception.Demystify().StackTrace}\n";
            MessageBox.Show(message, "Critical", MessageBoxButton.OK, MessageBoxImage.Error);

            ConfigJson.UpdateConfig();
            Global.ConfigToml.Update();
            Global.GBclient.Dispose();
            Global.DMAclient.Dispose();
            Global.GitHubclient.Dispose();
#if DEBUG
#else
            var dumpJson = ObjectDumper.Dump(Global.ConfigJson, "Global.ConfigJson");
            Logger.WriteLine($"{MeInfo} End.", LoggerType.Debug, dump: dumpJson);
#endif
            var dumpToml = ObjectDumper.Dump(Global.ConfigToml, "Global.ConfigToml");
            Logger.WriteLine($"{MeInfo} End.", LoggerType.Debug, dump: dumpToml);
            Logger.WriteOut();
            Logger.OpenEditor();

            Environment.Exit(0);
        }

        /// <summary>
        /// 言語選択
        /// </summary>
        private static void SetLanguage()
        {
            if (Global.ConfigToml.LanguageDialog)
            {
                var ret = WindowHelper.DMMWindowOpenAsync(28);
                if (ret.Result == WindowHelper.WindowCloseStatus.Cancel)
                    Environment.Exit(0);
                else if (ret.Result == WindowHelper.WindowCloseStatus.Yes || ret.Result == WindowHelper.WindowCloseStatus.YesCheck)
                    Global.ConfigToml.Language = ConfigTomlDmm.Lang.JP.ToString().ToUpper();
                else
                    Global.ConfigToml.Language = ConfigTomlDmm.Lang.EN.ToString().ToUpper();
                if (ret.Result == WindowHelper.WindowCloseStatus.YesCheck || ret.Result == WindowHelper.WindowCloseStatus.NoCheck)
                    Global.ConfigToml.LanguageDialog = false;
            }
        }


        private static void InitHttpClientSetting()
        {
            string userAgent = Global.ConfigToml.BrowserUserAgent;
            ServicePointManager.SecurityProtocol =
                SecurityProtocolType.Tls | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12;
            Global.GBclient.DefaultRequestHeaders.Add("User-Agent", userAgent);
            Global.GBclient.DefaultRequestHeaders.Referrer = new Uri("https://gamebanana.com/");
            Global.GBclient.DefaultRequestHeaders.CacheControl = new() { MaxAge = TimeSpan.FromSeconds(Global.ConfigToml.GameBananaCacheControlMaxAge) };
            Global.GBclient.Timeout = TimeSpan.FromSeconds(Global.ConfigToml.GameBananaApiTimeoutSec);
            Global.DMAclient.DefaultRequestHeaders.Add("User-Agent", userAgent);
            Global.DMAclient.DefaultRequestHeaders.Referrer = new Uri("https://divamodarchive.com/");
            Global.DMAclient.DefaultRequestHeaders.CacheControl = new() { MaxAge = TimeSpan.FromSeconds(Global.ConfigToml.DivaModArchiveCacheControlMaxAge) };
            Global.DMAclient.Timeout = TimeSpan.FromSeconds(Global.ConfigToml.DivaModArchiveApiTimeoutSec);
            Global.GitHubclient.DefaultRequestHeaders.Add("User-Agent", userAgent);
            Global.GitHubclient.DefaultRequestHeaders.Referrer = new Uri("https://github.com/");
            Global.GitHubclient.DefaultRequestHeaders.CacheControl = new() { MaxAge = TimeSpan.FromSeconds(Global.ConfigToml.GitHubCacheControlMaxAge) };
            Global.GitHubclient.Timeout = TimeSpan.FromSeconds(Global.ConfigToml.GitHubApiTimeoutSec);
        }
    }
}

