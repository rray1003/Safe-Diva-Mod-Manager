using System;
using System.Diagnostics;
using DivaModManager.Common.Config;
using DivaModManager.Features.Extract;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using static DivaModManager.Locale;

namespace DivaModManager;

internal sealed class ManagerUpdate
{
    const string Repo="rray1003/Safe-Diva-Mod-Manager";
    internal const string Setup="Safe-Diva-Mod-Manager-Setup.exe";
    internal static readonly TimeSpan CheckInterval=TimeSpan.FromMinutes(5);
    internal static readonly Color ArrowColor=Color.FromRgb(0xFF,0x3B,0x30);
    const string PublicKey="MIIBojANBgkqhkiG9w0BAQEFAAOCAY8AMIIBigKCAYEAyXiP19hhnegvkcRfjhgFD3/1S/NHm7yS9hXi2LdWuptYQfMCSJKl3DwXe8EO6Jdx0uR6XWrk+gjOe1jzx3U9BBwmjVMakyky7SkIelqgKQTe/xjgBAUQMQEPhBVdNm4jmED8FT2BtnHFfOQd6pQ0IMrf0pH4TKIFaFVwni8pvWislwaRSrLSWKgTX3Xzo4mwc7oIOf5KbZxJ1Ig8/2EPk4WlUzI3X0O8R86BwsZMSu8uHSuGxgVBwplYOYfOGNYgC0pfu68D+X2VcmcvskkghGlq5kp8ZSBSUKqFV6xkRyhoOrBaAPdZaI/LKnbENxV7e4LoCrBZ6+wYjMYRoxHKH6DCcE+qZuD4Csw36dRtYwh7OQAr5GOv2BQ0YgXng+5zFTMxpDEmf3YWUcKkTtuqisdHXAqHtbsFYZPGGRQVC98uCdBnpS5hLThbPNql+cAEHrHxaI8Rrz/NuW/9GeG2zFad9gw2IMG6nwsnWOAcK4zKScA7NkL6aO4DiWSy2ngpAgMBAAE=";
    internal sealed record Release(Version Version,long Size,string Digest){
        internal string Url(string name)=>$"https://github.com/{Repo}/releases/download/v{Version}/{name}";
    }
    internal static Release Parse(string json,Version current)
    {
        using var doc=JsonDocument.Parse(json);
        var data=doc.RootElement;
        if(data.GetProperty("draft").GetBoolean()||data.GetProperty("prerelease").GetBoolean())return null;
        string tag=data.GetProperty("tag_name").GetString();
        if(tag==null||!tag.StartsWith("v")||!Version.TryParse(tag[1..],out var next)||next.Build<0||next.ToString(3)!=tag[1..]||next<=current)return null;
        var assets=data.GetProperty("assets").EnumerateArray().ToList();
        var file=assets.Single(x=>x.GetProperty("name").GetString()==Setup);
        var sig=assets.Single(x=>x.GetProperty("name").GetString()==Setup+".sig");
        var digest=file.GetProperty("digest").GetString();
        long size=file.GetProperty("size").GetInt64();
        if(size<1||size>2147483647||sig.GetProperty("size").GetInt64() is <256 or >1024||digest==null||!digest.StartsWith("sha256:")||digest.Length!=71)throw new InvalidDataException();
        return new(next,size,Convert.ToHexString(Convert.FromHexString(digest[7..])));
    }
    internal static bool Verify(Release release,byte[] hash,byte[] signature)
    {
        using var key=RSA.Create();
        key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(PublicKey),out _);
        return Convert.ToHexString(hash)==release.Digest && key.VerifyData(System.Text.Encoding.ASCII.GetBytes($"SDMM|{release.Version}|{release.Digest}"),signature,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
    }
    internal static System.Windows.Shapes.Path RedUpArrow(double size,Thickness margin)
    {
        return new System.Windows.Shapes.Path{
            Data=Geometry.Parse("M 6,0 L 12,6 L 8.5,6 L 8.5,12 L 3.5,12 L 3.5,6 L 0,6 Z"),
            Fill=new SolidColorBrush(ArrowColor),
            Width=size,
            Height=size,
            Stretch=Stretch.Uniform,
            VerticalAlignment=VerticalAlignment.Center,
            Margin=margin,
            Visibility=Visibility.Collapsed
        };
    }
    static SolidColorBrush Ink(string hex)=>new((Color)ColorConverter.ConvertFromString(hex));
    internal static Window BuildPrompt(Window owner,Version current,Release latest,Action<bool> onDecision)
    {
        bool decided=false;
        var dialog=new Window{
            Title="Safe Diva Mod Manager",
            Background=Ink("#192733"),
            FontFamily=new FontFamily("Microsoft JhengHei UI"),
            Width=440,
            SizeToContent=SizeToContent.Height,
            ResizeMode=ResizeMode.NoResize,
            ShowInTaskbar=false
        };
        if(owner!=null && owner.IsVisible && owner.WindowState!=WindowState.Minimized){
            dialog.Owner=owner;
            dialog.WindowStartupLocation=WindowStartupLocation.CenterOwner;
        }else{
            dialog.WindowStartupLocation=WindowStartupLocation.CenterScreen;
        }
        var body=new StackPanel{Margin=new Thickness(24,20,24,20)};
        var header=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,10)};
        var arrow=RedUpArrow(18,new Thickness(0,0,10,0));
        arrow.Visibility=Visibility.Visible;
        header.Children.Add(arrow);
        header.Children.Add(new TextBlock{
            Text=Pick("發現新版本","New version available","新しいバージョンがあります"),
            FontSize=20,
            FontWeight=FontWeights.SemiBold,
            Foreground=Brushes.White,
            VerticalAlignment=VerticalAlignment.Center
        });
        body.Children.Add(header);
        body.Children.Add(new TextBlock{
            Text=$"Safe Diva Mod Manager {current.ToString(3)} → {latest.Version} ({latest.Size/1e6:F0} MB)",
            FontSize=15,
            FontWeight=FontWeights.SemiBold,
            Foreground=Ink("#A6D9FA"),
            TextWrapping=TextWrapping.Wrap,
            Margin=new Thickness(0,0,0,10)
        });
        body.Children.Add(new TextBlock{
            Text=Pick(
                "已有新版本可供更新，要立即下載並重新啟動管理器嗎？\n若選擇「稍後」，選項頁面會顯示紅色上升箭頭提示您隨時更新。",
                "A newer version is ready. Download and restart the manager now?\nIf you choose Later, a red upward arrow will stay on the Option tab.",
                "新しいバージョンを利用できます。今すぐ更新して再起動しますか？\n「後で」を選ぶと、オプションに赤い上向き矢印が表示されます。"),
            FontSize=14,
            Foreground=Ink("#DCE7F0"),
            TextWrapping=TextWrapping.Wrap,
            LineHeight=22,
            Margin=new Thickness(0,0,0,18)
        });
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var later=new Button{
            Content=Pick("稍後","Later","後で"),
            Style=null,
            Background=Ink("#31485B"),
            Foreground=Brushes.White,
            BorderThickness=new Thickness(0),
            FontSize=14,
            FontWeight=FontWeights.SemiBold,
            Padding=new Thickness(20,8,20,8),
            Margin=new Thickness(0,0,10,0),
            MinWidth=92,
            IsCancel=true,
            Cursor=Cursors.Hand
        };
        var update=new Button{
            Content=Pick("更新","Update","更新"),
            Style=null,
            Background=Ink("#A6D9FA"),
            Foreground=Ink("#102C43"),
            BorderThickness=new Thickness(0),
            FontSize=14,
            FontWeight=FontWeights.SemiBold,
            Padding=new Thickness(20,8,20,8),
            MinWidth=92,
            IsDefault=false,
            Cursor=Cursors.Hand
        };
        void Decide(bool answer){
            if(decided)return;
            decided=true;
            onDecision(answer);
            dialog.Close();
        }
        later.Click+=(_,_)=>Decide(false);
        update.Click+=(_,_)=>Decide(true);
        dialog.Closed+=(_,_)=>{if(!decided){decided=true;onDecision(false);}};
        actions.Children.Add(later);
        actions.Children.Add(update);
        body.Children.Add(actions);
        dialog.Content=body;
        return dialog;
    }
    internal static Grid Overlay(ProgressBar progress,TextBlock label,Button cancel)
    {
        var layer=new Grid{Background=new SolidColorBrush(Color.FromArgb(170,0,0,0))};
        System.Windows.Controls.Panel.SetZIndex(layer,10000);
        var layout=new Grid{Width=420,Height=160};
        layout.Children.Add(label);layout.Children.Add(progress);layout.Children.Add(cancel);
        layer.Children.Add(new Border{Background=new SolidColorBrush(Color.FromRgb(25,39,51)),CornerRadius=new CornerRadius(12),Padding=new Thickness(24,8,24,8),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Child=layout});
        return layer;
    }
    internal static ProcessStartInfo InstallerStart(string installer,int parent){
        var start=new ProcessStartInfo(installer){UseShellExecute=false,WorkingDirectory=AppContext.BaseDirectory};
        foreach(var arg in new[]{"/SILENT","/NORESTART","/SP-","/LANG="+(Code=="TW"?"chinesetraditional":Code=="JP"?"japanese":"english"),"/SDMMUPDATE="+parent,"/DIR="+System.IO.Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory)})
            start.ArgumentList.Add(arg);
        return start;
    }
    static string Disabled=>System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SafeDivaModManager","updates-disabled");
    internal static event Action AutomaticChanged;
    internal static bool Automatic{
        get=>!File.Exists(Disabled);
        set{
            if(value){if(File.Exists(Disabled))File.Delete(Disabled);}
            else{Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Disabled));File.WriteAllText(Disabled,"1");}
            AutomaticChanged?.Invoke();
        }
    }
    bool running;
    bool started;
    string lastEtag;
    string lastJson;
    Version dismissed;
    Release pendingPrompt;
    readonly Window owner;
    readonly Grid root;
    readonly CancellationTokenSource closed=new();
    readonly DispatcherTimer timer;
    internal Release Available {get;private set;}
    internal event Action<Release> AvailableChanged;
    internal ManagerUpdate(Window main,Grid parent)
    {
        owner=main;
        root=parent;
        timer=new DispatcherTimer{Interval=CheckInterval};
        timer.Tick+=(_,_)=>{if(AutoCheckEnabled()) _=Check(false);};
        owner.Activated+=(_,_)=>TryPromptPending();
        owner.StateChanged+=(_,_)=>TryPromptPending();
        owner.IsEnabledChanged+=(_,_)=>TryPromptPending();
        AutomaticChanged+=OnAutomaticChanged;
        owner.Closed+=(_,_)=>{
            timer.Stop();
            AutomaticChanged-=OnAutomaticChanged;
            closed.Cancel();
        };
    }
    void OnAutomaticChanged()
    {
        if(!started||closed.IsCancellationRequested)return;
        if(!AutoCheckEnabled()){pendingPrompt=null;return;}
        owner.Dispatcher.BeginInvoke(()=>{if(AutoCheckEnabled()) _=Check(false);});
    }
    bool AutoCheckEnabled()=>
#if MODE_TESTS
        TestFeed!=null ||
#endif
        Automatic && (Global.ConfigToml==null || Global.ConfigToml.DivaModManagerUpdateCheck);
    static Version CurrentVersion()=>Version.Parse(FileVersionInfo.GetVersionInfo(typeof(ManagerUpdate).Assembly.Location).FileVersion);
#if MODE_TESTS
    internal Func<Release> TestFeed;
    internal Func<bool> TestLater;
    internal void SetTestInterval(TimeSpan interval)=>timer.Interval=interval;
#endif
    bool CanPromptNow()=>owner.IsVisible && owner.IsEnabled && owner.WindowState!=WindowState.Minimized;
    internal void SetAvailable(Release release)
    {
        if(Equals(Available,release))return;
        Available=release;
        AvailableChanged?.Invoke(release);
    }
    internal void Start()
    {
        if(started||closed.IsCancellationRequested)return;
        started=true;
        timer.Start();
        if(AutoCheckEnabled()) _=Check(false);
    }
    static HttpClient CreateClient()
    {
        var client=new HttpClient{Timeout=TimeSpan.FromSeconds(45),MaxResponseContentBufferSize=1048576};
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Safe-Diva-Mod-Manager/1.7");
        return client;
    }
    async Task<Release> FetchLatest(HttpClient client,Version current,CancellationToken token)
    {
#if MODE_TESTS
        if(TestFeed!=null)return TestFeed();
#endif
        using var request=new HttpRequestMessage(HttpMethod.Get,$"https://api.github.com/repos/{Repo}/releases/latest");
        if(!string.IsNullOrEmpty(lastEtag) && lastJson!=null)
            request.Headers.TryAddWithoutValidation("If-None-Match",lastEtag);
        using var response=await client.SendAsync(request,token);
        string json;
        if(response.StatusCode==HttpStatusCode.NotModified && lastJson!=null){
            json=lastJson;
        }else{
            response.EnsureSuccessStatusCode();
            json=await response.Content.ReadAsStringAsync(token);
            lastJson=json;
            lastEtag=response.Headers.ETag?.ToString();
        }
        return Parse(json,current);
    }
    bool AskUser(Version current,Release latest)
    {
#if MODE_TESTS
        if(TestLater!=null)return TestLater();
#endif
        bool accepted=false;
        var dialog=BuildPrompt(owner,current,latest,answer=>accepted=answer);
        dialog.ShowDialog();
        return accepted;
    }
    void TryPromptPending()
    {
        if(running||closed.IsCancellationRequested||pendingPrompt==null)return;
        if(!AutoCheckEnabled()||!CanPromptNow())return;
        if(dismissed!=null && pendingPrompt.Version<=dismissed){pendingPrompt=null;return;}
        var release=pendingPrompt;
        pendingPrompt=null;
        _=PromptAndInstall(release);
    }
    async Task PromptAndInstall(Release latest)
    {
        if(running||closed.IsCancellationRequested)return;
        running=true;
        using var stop=CancellationTokenSource.CreateLinkedTokenSource(closed.Token);
        try{
            var current=CurrentVersion();
            if(latest.Version<=current){SetAvailable(null);return;}
            if(!AskUser(current,latest)){
                dismissed=latest.Version;
                SetAvailable(latest);
                return;
            }
            using var client=CreateClient();
            await DownloadAndInstall(client,latest,true,stop);
        }catch(OperationCanceledException)when(stop.IsCancellationRequested){}
        catch(Exception){
            if(!closed.IsCancellationRequested)MessageBox.Show(owner,Pick("更新失敗，請檢查網路、空間與版本簽章。已保留現有版本。","Update failed. Check connection, disk space and signature. Current version retained.","更新失敗。接続、空き容量、署名を確認してください。現行版を保持しました。"),"Safe Diva Mod Manager");
        }finally{
            running=false;
        }
    }
    internal async Task Check(bool manual)
    {
        if(running||closed.IsCancellationRequested)return;
        running=true;
        using var stop=CancellationTokenSource.CreateLinkedTokenSource(closed.Token);
        try{
            using var client=CreateClient();
            var token=stop.Token;
            var current=CurrentVersion();
            var latest=await FetchLatest(client,current,token);
            if(latest==null){
                pendingPrompt=null;
                SetAvailable(null);
                if(manual)MessageBox.Show(owner,Pick("目前已是最新版。","You are up to date.","最新版です。"),"Safe Diva Mod Manager");
                return;
            }
            if(token.IsCancellationRequested||(!manual&&!AutoCheckEnabled()))return;
            SetAvailable(latest);
            if(!manual){
                if(dismissed!=null && latest.Version<=dismissed)return;
                if(!CanPromptNow()){pendingPrompt=latest;return;}
            }
            pendingPrompt=null;
            if(!AskUser(current,latest)){
                dismissed=latest.Version;
                SetAvailable(latest);
                return;
            }
            await DownloadAndInstall(client,latest,manual,stop);
        }catch(OperationCanceledException)when(stop.IsCancellationRequested){}
        catch(Exception){
            if(manual && !closed.IsCancellationRequested)MessageBox.Show(owner,Pick("更新失敗，請檢查網路、空間與版本簽章。已保留現有版本。","Update failed. Check connection, disk space and signature. Current version retained.","更新失敗。接続、空き容量、署名を確認してください。現行版を保持しました。"),"Safe Diva Mod Manager");
        }finally{
            running=false;
        }
    }
    async Task DownloadAndInstall(HttpClient client,Release latest,bool reportError,CancellationTokenSource stop)
    {
        string temp=null;
        Grid layer=null;
        var token=stop.Token;
        string title=$"Safe Diva Mod Manager {latest.Version} ({latest.Size/1e6:F0} MB)";
        try{
            var label=new TextBlock{Text=title,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,16,0,0),FontSize=16};
            var progress=new ProgressBar{Height=14,VerticalAlignment=VerticalAlignment.Center,Foreground=Ink("#A6D9FA")};
            var cancel=new Button{Content=Pick("取消下載","Cancel download","ダウンロードを中止"),Style=null,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Padding=new Thickness(18,6,18,6),Margin=new Thickness(0,0,0,8)};
            cancel.Click+=(_,_)=>stop.Cancel();
            layer=Overlay(progress,label,cancel);
            root.Children.Add(layer);cancel.Focus();
            string folder=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SafeDivaModManager","Updates");
            Directory.CreateDirectory(folder);
            foreach(var old in Directory.EnumerateFiles(folder,"update-*.exe")){
                if(Guid.TryParseExact(System.IO.Path.GetFileNameWithoutExtension(old)[7..],"N",out _))
                    try{File.Delete(old);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
            temp=System.IO.Path.Combine(folder,"update-"+Guid.NewGuid().ToString("N")+".partial");
            var signature=await client.GetByteArrayAsync(latest.Url(Setup+".sig"),token);
            if(!Verify(latest,Convert.FromHexString(latest.Digest),signature))throw new InvalidDataException();
            stop.CancelAfter(TimeSpan.FromHours(2));
            using var response=await client.GetAsync(latest.Url(Setup),HttpCompletionOption.ResponseHeadersRead,token);
            response.EnsureSuccessStatusCode();
            using var input=await response.Content.ReadAsStreamAsync(token);
            long received=0;
            byte[] buffer=new byte[262144];
            using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,buffer.Length,true)){
                int n;
                var clock=Stopwatch.StartNew();
                while((n=await input.ReadAsync(buffer,token))>0){
                    if((received+=n)>latest.Size)throw new InvalidDataException();
                    await output.WriteAsync(buffer.AsMemory(0,n),token);
                    if(clock.ElapsedMilliseconds>=100){
                        progress.Value=100.0*received/latest.Size;
                        label.Text=$"{latest.Version}   ·   {progress.Value:F1}%   ·   {received/1e6:F1} / {latest.Size/1e6:F1} MB";
                        clock.Restart();
                    }
                }
            }
            if(received!=latest.Size)throw new InvalidDataException();
            label.Text=Pick("正在驗證 SHA-256 與發行簽章…","Verifying SHA-256 and signature…","SHA-256 と署名を検証中…");
            progress.Value=100;
            string installer=System.IO.Path.ChangeExtension(temp,"exe");
            File.Move(temp,installer);
            temp=installer;
            using var held=File.OpenRead(installer);
            byte[] actual=await SHA256.HashDataAsync(held,token);
            if(!Verify(latest,actual,signature))throw new InvalidDataException();
            label.Text=Pick("工作完成後將自動更新並重啟…","Updating and restarting when idle…","処理終了後に更新して再起動します…");
            await Task.Delay(3000,token);
            if(TranslationAssets.Busy || WorkManager.IsBusy || Extractor.MoveCount>0 || !owner.IsEnabled || App.IsAlreadyRunningOtherProcess(false)!=0){
                MessageBox.Show(owner,Pick("目前有其他工作，已延後更新。請稍後再試。","Busy. Update deferred. Try again later.","処理中のため更新を延期しました。後で再試行してください。"),title);
                return;
            }
            token.ThrowIfCancellationRequested();
            cancel.IsEnabled=false;
            using var process=Process.Start(InstallerStart(installer,Environment.ProcessId)) ?? throw new IOException();
            temp=null;
            owner.Close();
        }catch(OperationCanceledException)when(stop.IsCancellationRequested){}
        catch(Exception){
            if((reportError||layer!=null)&&!closed.IsCancellationRequested)MessageBox.Show(owner,Pick("更新失敗，請檢查網路、空間與版本簽章。已保留現有版本。","Update failed. Check connection, disk space and signature. Current version retained.","更新失敗。接続、空き容量、署名を確認してください。現行版を保持しました。"),"Safe Diva Mod Manager");
        }finally{
            if(layer!=null)root.Children.Remove(layer);
            if(temp!=null)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
