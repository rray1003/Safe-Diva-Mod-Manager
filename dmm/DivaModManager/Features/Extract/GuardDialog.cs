using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Windows.Security.Credentials.UI;

namespace DivaModManager.Features.Extract;

internal enum Decision { Stop, Delete, Verified, Clean }
internal sealed class GuardDialog : Window
{
    internal Decision Answer {get; private set;}
    static SolidColorBrush Ink(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    static TextBlock Line(string text,double size,string color,bool bold=false) => new(){
        Text=text, FontSize=size, Foreground=Ink(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,8)};
    static Button ActionButton(string text,string color) => new(){
        Content=text,Style=null,Background=Ink(color),Foreground=Brushes.White,BorderThickness=new Thickness(0),
        FontSize=14,FontWeight=FontWeights.SemiBold,Padding=new Thickness(15,10,15,10),Margin=new Thickness(0,6,9,2)};
    internal GuardDialog(string path,string detail,bool allow,bool owned,ExtractInfo info=null,bool clean=false,bool staged=false)
    {
        Title="Safe Diva Mod Manager  •  "+Locale.T("安裝已暫停");
        Background=Brushes.White;
        FontFamily=new FontFamily("Microsoft JhengHei UI");
        Width=Math.Min(624,SystemParameters.WorkArea.Width-12);
        MaxHeight=SystemParameters.WorkArea.Height-24;
        SizeToContent=SizeToContent.Height;
        ResizeMode=ResizeMode.NoResize;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var body=new StackPanel{Margin=new Thickness(28,20,28,22)};
        Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        body.Children.Add(Line("Safe Diva Mod Manager     /     "+Locale.T("安裝前檢查"),14,"#146C67",true));
        body.Children.Add(Line(allow?Locale.T("模組含高風險檔案"):Locale.T("已停止安裝"),25,"#182C3E",true));
        body.Children.Add(Line(System.IO.Path.GetFileName(path),16,"#273E54",true));
        var evidence=Line(detail,14,"#7E3517");
        evidence.LineHeight=23;
        body.Children.Add(new Border {Background=Ink("#FFF4E9"),CornerRadius=new CornerRadius(8),Padding=new Thickness(14,8,14,5),Margin=new Thickness(0,5,0,12),
            Child=new ScrollViewer{MaxHeight=172,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=evidence}});
        if(allow) body.Children.Add(Line(Locale.T("這些檔案可能是模組的正常元件。Defender 未回報威脅，但無法保證安全。只有在信任來源時，才使用 Windows Hello 驗證並放行這一次。"),14,"#41576B"));
        body.Children.Add(Line(owned?Locale.T("「確認刪除」會移除本次下載。取消會保留壓縮檔，不會安裝。"):Locale.T("這是手動匯入的檔案，原檔會保留。"),13,"#526477"));
        body.Children.Add(Line(path,12,"#526477"));
        if(clean) body.Children.Add(Line(staged ?
            Locale.T("只會從暫存副本移除可清理項目。清理後完整複掃原壓縮檔與剩餘內容，並檢查存檔及遊戲相容性。若仍有風險就停止。") :
            Locale.T("若重掃仍確認威脅，將刪除本次下載的整個壓縮檔，不會安裝或刪除已裝模組。"),13,"#883C19",true));
        var choices = new StackPanel();
        var entries = BlockList.Entries(info);
        foreach (var entry in entries)
        {
            var label = (entry.Author ? Locale.T("封鎖此作者") : Locale.T("封鎖此模組")) + "　" + entry.Name;
            var option = new CheckBox { Tag=entry, Style=null, ToolTip=entry.Key,
                Content=Line(label,14,"#223F50",true), VerticalContentAlignment=VerticalAlignment.Center,
                Padding=new Thickness(8,0,0,0), Margin=new Thickness(0,2,0,2) };
            choices.Children.Add(option);
        }
        if (entries.Count > 0)
        {
            body.Children.Add(choices);
            if (!entries.Any(e=>e.Author)) body.Children.Add(Line(Locale.T("來源未提供作者 ID，無法封鎖作者。"),13,"#526477"));
            body.Children.Add(Line(Locale.T("勾選後按「確認刪除」或「取消安裝」就會儲存。可到 Option → 封鎖清單解除。"),13,"#526477"));
        }
        var status=Line("",14,"#A02A27",true);
        status.Visibility=Visibility.Collapsed;
        body.Children.Add(status);
        var options = choices.Children.OfType<CheckBox>().ToList();
        void Finish(Decision result)
        {
            var selected = options.Where(c=>c.IsChecked==true).Select(c=>(BlockEntry)c.Tag).ToList();
            if (selected.Count>0)
            {
                try
                {
                    BlockList.Access(saved=>{
                        foreach (var item in selected)
                            if (!saved.Any(e=>e.Key==item.Key)) saved.Add(item);
                    });
                }
                catch(Exception e)
                {
                    status.Text=Locale.Pick("封鎖清單儲存失敗，請重試或取消勾選。\n","Cannot save the blocklist. Retry or clear the selection.\n","ブロック一覧を保存できません。再試行するかチェックを外してください。\n")+e.Message;
                    status.Visibility=Visibility.Visible;
                    return;
                }
            }
            Answer=result;
            Close();
        }
        var row=new WrapPanel();
        body.Children.Add(row);
        if(owned)
        {
            var delete=ActionButton(Locale.T("確認刪除"),"#A83727");
            delete.Click+=(_,_)=>Finish(Decision.Delete);
            row.Children.Add(delete);
        }
        var cancel=ActionButton(Locale.T("取消安裝"),"#31485B");
        cancel.Click+=(_,_)=>Finish(Decision.Stop);
        PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true; Close();}};
        row.Children.Add(cancel);
        if(clean)
        {
            var cleanup=ActionButton(Locale.T("嘗試刪除風險檔案"),"#835113");
            cleanup.Click+=(_,_)=>{if(options.All(c=>c.IsChecked!=true)) Finish(Decision.Clean);};
            foreach(var option in options)
            {
                option.Checked+=(_,_)=>cleanup.IsEnabled=false;
                option.Unchecked+=(_,_)=>cleanup.IsEnabled=options.All(c=>c.IsChecked!=true);
            }
            row.Children.Add(cleanup);
        }
        if(allow)
        {
            var proceed=ActionButton(Locale.T("無視警告繼續安裝"),"#205C63");
            row.Children.Add(proceed);
            foreach (var option in options)
            {
                option.Checked+=(_,_)=>proceed.IsEnabled=false;
                option.Unchecked+=(_,_)=>proceed.IsEnabled=options.All(c=>c.IsChecked!=true);
            }
            proceed.Click+=async (_,_)=>{
                if (options.Any(c=>c.IsChecked==true)) return;
                choices.IsEnabled=row.IsEnabled=false;
                status.Visibility=Visibility.Visible;
                status.Text=Locale.T("請在 Windows 安全性視窗完成驗證。");
                try
                {
                    if(await UserConsentVerifier.CheckAvailabilityAsync()!=UserConsentVerifierAvailability.Available)
                    {status.Text=Locale.T("目前無法使用 Windows Hello。請先在 Windows 登入選項中設定 PIN。");return;}
                    if(!IsVisible) return;
                    var result=await UserConsentVerifierInterop.RequestVerificationForWindowAsync(
                        new WindowInteropHelper(this).Handle,Locale.Pick("Safe Diva Mod Manager 僅放行本次安裝  ·  ","Safe Diva Mod Manager · Allow this installation once · ","Safe Diva Mod Manager · 今回だけ許可 · ")+System.IO.Path.GetFileName(path));
                    if(!IsVisible) return;
                    if(result==UserConsentVerificationResult.Verified)
                    {Answer=Decision.Verified;Close();return;}
                    status.Text=Locale.T("驗證取消或未通過，仍然攔截。");
                }
                catch(Exception){status.Text=Locale.T("Windows Hello 驗證未完成，仍然攔截。");}
                finally{choices.IsEnabled=row.IsEnabled=true;}
            };
        }
        Loaded+=(_,_)=>{Activate();cancel.Focus();};
    }
    internal static bool ConfirmCleaned(string[] removed) => Application.Current.Dispatcher.Invoke(()=>{
        var message=Locale.Pick($"已從暫存副本刪除 {removed.Length} 個風險檔案，壓縮檔與剩餘內容已通過完整複掃。\n\n",$"Removed {removed.Length} risky files from the temporary copy. The archive and remaining files passed the full rescan.\n\n",$"一時コピーから {removed.Length} 件を除去しました。アーカイブと残りのファイルは再検査に合格しました。\n\n")+
            string.Join("\n",removed.Take(10))+(removed.Length>10?"\n…":"")+
            Locale.Pick("\n\n模組可能失去部分功能。要安裝清理後的版本嗎？選「否」會取消安裝並保留原始壓縮檔。","\n\nThe mod may lose features. Install the cleaned version? No cancels and keeps the original archive.","\n\n機能が失われる場合があります。除去後の版を導入しますか？「いいえ」で中止し元のファイルを残します。");
#if MODE_TESTS
        Tell(message);
        return true;
#else
        return MessageBox.Show(message,Locale.Pick("Safe Diva Mod Manager  ·  清理結果","Safe Diva Mod Manager · Cleanup results","Safe Diva Mod Manager · 除去結果"),MessageBoxButton.YesNo,
            MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
#endif
    });
    internal static void DownloadFailed(string path,Exception ex,ExtractInfo info=null)
    {
        var reason=(ex.HResult & 65535) is 225 or 226 ?
            Locale.Pick("Windows 已因病毒或潛在有害軟體封鎖下載。請查看 Windows 安全性的保護歷程記錄。","Windows blocked a potentially harmful download. Check Protection history in Windows Security.","Windows が危険な可能性のあるダウンロードをブロックしました。保護の履歴を確認してください。") :
            Locale.Pick("下載未完成，已停止安裝。\n","Download incomplete. Installation stopped.\n","ダウンロードが未完了のため導入を中止しました。\n")+ex.Message;
        if(!string.IsNullOrEmpty(path)&&Shield.Owned(path)&&System.IO.File.Exists(path))
        {
            if(Ask(path,reason,false,true,info)==Decision.Delete)
            {
                try { Shield.Remove(path); }
                catch(Exception e){Tell(Locale.Pick("無法清除下載。\n","Could not remove the download.\n","ダウンロードを削除できません。\n")+e.Message);}
            }
        }
        else if ((ex.HResult & 65535) is 225 or 226 && info != null)
            Ask(path,reason+Locale.Pick("\n檔案已無法存取，可在下方設定封鎖。","\nFile inaccessible. Blocking options are below.","\nファイルにアクセスできません。下でブロックを設定できます。"),false,true,info);
        else Tell(reason);
    }
    internal static Decision Ask(string path,string detail,bool allow,bool owned,ExtractInfo info=null,bool clean=false,bool staged=false) =>
        Application.Current.Dispatcher.Invoke(()=>{
            var w=new GuardDialog(path,detail,allow,owned,info,clean,staged);
            var owner=Application.Current.Windows.OfType<Window>().FirstOrDefault(x=>x.IsVisible&&x.IsActive);
            if(owner!=null){w.Owner=owner;w.WindowStartupLocation=WindowStartupLocation.CenterOwner;}
            w.ShowDialog();
            return w.Answer;
        });
#if MODE_TESTS
    internal static void Tell(string msg)=>System.IO.File.AppendAllText(System.IO.Path.Combine(AppContext.BaseDirectory,"qa.txt"),"Message "+msg+"\n"); 
#else
    internal static void Tell(string msg)=>Application.Current.Dispatcher.Invoke(()=>MessageBox.Show(msg,"Safe Diva Mod Manager",MessageBoxButton.OK,MessageBoxImage.Information));
#endif
}



