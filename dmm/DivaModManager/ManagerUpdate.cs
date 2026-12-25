using System;
using System.Diagnostics;
using DivaModManager.Features.Extract;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static DivaModManager.Locale;

namespace DivaModManager;

internal sealed class ManagerUpdate
{
    const string Repo="rray1003/Safe-Diva-Mod-Manager";
    internal const string Setup="Safe-Diva-Mod-Manager-Setup.exe";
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
        foreach(var arg in new[]{"/SILENT","/NORESTART","/SP-","/LANG="+(Code=="TW"?"chinesetraditional":Code=="JP"?"japanese":"english"),"/SDMMUPDATE="+parent,"/DIR="+Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory)})
            start.ArgumentList.Add(arg);
        return start;
    }
    static string Disabled=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SafeDivaModManager","updates-disabled");
    internal static bool Automatic{
        get=>!File.Exists(Disabled);
        set{
            if(value){if(File.Exists(Disabled))File.Delete(Disabled);}
            else{Directory.CreateDirectory(Path.GetDirectoryName(Disabled));File.WriteAllText(Disabled,"1");}
        }
    }
    bool running;
    readonly Window owner;
    readonly Grid root;
    readonly CancellationTokenSource closed=new();
    internal ManagerUpdate(Window main,Grid parent){owner=main;root=parent;owner.Closed+=(_,_)=>closed.Cancel();}
    internal async Task Check(bool manual)
    {
        if(running||closed.IsCancellationRequested)return;
        running=true;
        string temp=null;
        Grid layer=null;
        using var stop=CancellationTokenSource.CreateLinkedTokenSource(closed.Token);
        try{
            using var client=new HttpClient{Timeout=TimeSpan.FromSeconds(45),MaxResponseContentBufferSize=1048576};
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Safe-Diva-Mod-Manager/1.7");
            var token=stop.Token;
            var current=Version.Parse(System.Diagnostics.FileVersionInfo.GetVersionInfo(typeof(ManagerUpdate).Assembly.Location).FileVersion);
            var latest=Parse(await client.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest",token),current);
            if(latest==null){
                if(manual)MessageBox.Show(owner,Pick("目前已是最新版。","You are up to date.","最新版です。"),"Safe Diva Mod Manager");
                return;
            }
            if(token.IsCancellationRequested||!owner.IsEnabled||(!manual&&!Automatic))return;
            string title=$"Safe Diva Mod Manager {latest.Version} ({latest.Size/1e6:F0} MB)";
            if(manual && MessageBox.Show(owner,Pick("要立即更新並重新啟動管理器嗎？","Update and restart the manager now?","更新して管理ツールを再起動しますか？"),title,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            var label=new TextBlock{Text=title,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,16,0,0),FontSize=16};
            var progress=new ProgressBar{Height=14,VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.Turquoise};
            var cancel=new Button{Content=Pick("取消下載","Cancel download","ダウンロードを中止"),Style=null,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Padding=new Thickness(18,6,18,6),Margin=new Thickness(0,0,0,8)};
            cancel.Click+=(_,_)=>stop.Cancel();
            layer=Overlay(progress,label,cancel);
            root.Children.Add(layer);cancel.Focus();
            string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SafeDivaModManager","Updates");
            Directory.CreateDirectory(folder);
            foreach(var old in Directory.EnumerateFiles(folder,"update-*.exe")){
                if(Guid.TryParseExact(Path.GetFileNameWithoutExtension(old)[7..],"N",out _))
                    try{File.Delete(old);}catch(IOException){}catch(UnauthorizedAccessException){}
            }
            temp=Path.Combine(folder,"update-"+Guid.NewGuid().ToString("N")+".partial");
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
                var clock=System.Diagnostics.Stopwatch.StartNew();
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
            string installer=Path.ChangeExtension(temp,"exe");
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
            if((manual||layer!=null)&&!closed.IsCancellationRequested)MessageBox.Show(owner,Pick("更新失敗，請檢查網路、空間與版本簽章。已保留現有版本。","Update failed. Check connection, disk space and signature. Current version retained.","更新失敗。接続、空き容量、署名を確認してください。現行版を保持しました。"),"Safe Diva Mod Manager");
        }finally{
            if(layer!=null)root.Children.Remove(layer);
            if(temp!=null)try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
            running=false;
        }
    }
}
