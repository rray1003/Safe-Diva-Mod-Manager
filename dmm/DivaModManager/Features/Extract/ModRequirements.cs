using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using DivaModManager.Features.Download;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DivaModManager.Models;
using Tomlyn;
using Tomlyn.Model;

namespace DivaModManager.Features.Extract;

internal sealed class ModRequirements
{
    readonly HashSet<string> installed = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,string> missing = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,string> sources = new(StringComparer.OrdinalIgnoreCase);
    internal bool Incomplete { get; private set; }
    internal string[] Names => missing.Values.ToArray();
    static string Key(string text) => new string((text??"").Where(char.IsLetterOrDigit).ToArray());
    static string Link(string url)
    {
        if (!Uri.TryCreate(url,UriKind.Absolute,out var uri)) return "";
        var host=uri.Host.ToLowerInvariant().Replace("www.","");
        return host+uri.AbsolutePath.TrimEnd('/').Replace("/post/","/posts/");
    }
    static string Text(JsonElement node,string key)
        => node.ValueKind==JsonValueKind.Object && node.TryGetProperty(key,out var v) && v.ValueKind==JsonValueKind.String ? v.GetString() : null;
    static string Read(string path)
    {
        Shield.NoLinks(path);
        using var stream=File.OpenRead(path);
        if(stream.Length>1048576) throw new InvalidDataException();
        using var reader=new StreamReader(stream);
        return reader.ReadToEnd();
    }
    internal static ModRequirements Snapshot(string mods,string launcher)
    {
        var result=new ModRequirements();
        try
        {
            string game=Path.GetDirectoryName(launcher);
            if (!string.IsNullOrEmpty(game) && File.Exists(Path.Combine(game,"dinput8.dll")) && File.Exists(Path.Combine(game,"config.toml")))
                result.installed.UnionWith(new[]{"DivaModLoader","DML","github.com/blueskythlikesclouds/DivaModLoader/releases"});
            Shield.NoLinks(mods);
            foreach (var dir in Directory.EnumerateDirectories(mods))
            {
                try
                {
                    Shield.NoLinks(dir);
                    var config=Path.Combine(dir,"config.toml");
                    if (!File.Exists(config)) continue;
                    result.installed.Add(Key(Path.GetFileName(dir)));
                    var meta=Path.Combine(dir,"mod.json");
                    if (File.Exists(meta))
                    {
                        using var doc=JsonDocument.Parse(Read(meta));
                        result.installed.Add(Link(Text(doc.RootElement,"homepage")));
                        result.installed.Add(Key(Text(doc.RootElement,"name")));
                    }
                    var table=Toml.ToModel(Read(config));
                    foreach (string field in new[]{"name","id","title"})
                        if (table.TryGetValue(field,out var value) && value is string text) result.installed.Add(Key(text));
                }
                catch(Exception) { result.Incomplete=true; }
            }
        }
        catch(Exception) { result.Incomplete=true; }
        result.installed.Remove("");
        return result;
    }

    void Need(string name,string url=null)
    {
        if(string.IsNullOrWhiteSpace(name) || name.Length>512) return;
        var label=WebUtility.HtmlDecode(Regex.Replace(name,"<[^>]*>"," "));
        label=Regex.Replace(label,@"[\p{C}\s]+"," ").Trim();
        if(label.Length==0) return;
        var key=Key(Regex.Replace(label,@"(?i)\s+(?:[>=~^]+\s*|v)?\d+\.\d+(?:\.\d+)*\+?$",""));
        if(key.Length==0 || installed.Contains(key) || installed.Contains(Link(url))) return;
        missing.TryAdd(key,label);
        if(!string.IsNullOrWhiteSpace(url))sources.TryAdd(key,url);
    }

    internal void FromSite(ExtractInfo info)
    {
        var rows=info switch {GameBananaRecord r=>r.Requirements,GameBananaAPIV4 a=>a.Requirements,_=>default};
        if (rows.ValueKind==JsonValueKind.Array)
            foreach(var row in rows.EnumerateArray())
            {
                if (row.ValueKind==JsonValueKind.Array && row.GetArrayLength()>0 && row[0].ValueKind==JsonValueKind.String)
                    Need(row[0].GetString(),row.GetArrayLength()>1 && row[1].ValueKind==JsonValueKind.String ? row[1].GetString() : null);
                else if(row.ValueKind==JsonValueKind.String) Need(row.GetString());
                else Need(Text(row,"_sName"),Text(row,"_sProfileUrl"));
            }
        if(info is DivaModArchivePost post && post.Dependencies!=null)
            foreach(var dep in post.Dependencies.OfType<JsonElement>())
            {
                if (dep.ValueKind==JsonValueKind.String) Need(dep.GetString());
                else
                {
                    var id=dep.ValueKind==JsonValueKind.Number ? dep.ToString() :
                        dep.ValueKind==JsonValueKind.Object && dep.TryGetProperty("id",out var property) ? property.ToString() : null;
                    var url=long.TryParse(id,out long number) ? $"https://divamodarchive.com/posts/{number}" : null;
                    Need(Text(dep,"name") ?? Text(dep,"title") ?? url,Text(dep,"url") ?? url);
                }
            }
    }
    internal void FromPackage(Shield check)
    {
        foreach (var file in check.Files.Values.Where(f=>Path.GetFileName(f.Name).Equals("config.toml",StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var config=Toml.ToModel(Read(file.Name));
                foreach(var field in new[]{"dependencies","requires","required_mods"})
                {
                    if(!config.TryGetValue(field,out var dep)) continue;
                    if(dep is string text) Need(text);
                    else if(dep is TomlTable table) foreach(string key in table.Keys) Need(key);
                    else if(dep is IEnumerable values)
                        foreach(var item in values)
                            if(item is string label) Need(label);
                            else if(item is TomlTable t && t.TryGetValue("name",out var n) && n is string name) Need(name);
                }
            }
            catch(Exception) { Incomplete=true; }
        }
    }
    internal void Refresh()
    {
        var config=Global.ConfigJson.CurrentConfig;
        var current=Snapshot(config.ModsFolder,config.Launcher);
        Incomplete |= current.Incomplete;
        foreach(var key in missing.Keys.ToArray())
            if(current.installed.Contains(key) || current.installed.Contains(Link(sources.GetValueOrDefault(key))))
                missing.Remove(key);
    }

    internal async Task<bool> ConfirmAsync(ExtractInfo parent,HashSet<string> chain=null)
    {
        if (missing.Count==0 && !Incomplete) return true;
        var ancestors=new HashSet<string>(chain??new(),StringComparer.OrdinalIgnoreCase);
        var parentUrl=parent switch {GameBananaRecord r=>r.Link,GameBananaAPIV4 a=>a.Link,DivaModArchivePost d=>d.Link,_=>null};
        if(parentUrl!=null) ancestors.Add(Link(parentUrl.AbsoluteUri));
        Refresh();
        string result="";
        while(missing.Count>0 || Incomplete)
        {
            bool batch=false;
            bool proceed=Application.Current.Dispatcher.Invoke(()=>{

                var dialog=new Window { Title="Safe Diva Mod Manager  ·  "+Locale.T("前置模組"), Background=Brushes.White,
                    FontFamily=new FontFamily("Microsoft JhengHei UI"),FontSize=15,Width=Math.Min(685,SystemParameters.WorkArea.Width-24),Height=440,
                    MinHeight=280, MinWidth=420,WindowStartupLocation=WindowStartupLocation.CenterScreen };
                var body=new DockPanel{Margin=new Thickness(22)};
                var title=new TextBlock{Text=missing.Count>0 ? Locale.Pick($"找不到 {missing.Count} 個前置項目",$"Missing dependencies ({missing.Count})",$"不足している前提 MOD（{missing.Count} 件）") : Locale.Pick("前置模組比對未完成","Dependency check incomplete","前提 MOD の確認が未完了です"),
                    Foreground=Brushes.DarkSlateGray,FontWeight=FontWeights.Bold,FontSize=21};
                var note=new TextBlock{Text=result+(Incomplete?Locale.Pick("部分清單無法讀取。","Some lists were unreadable. ","一部の一覧を読み取れません。"):"")+Locale.Pick("一鍵下載會依序掃描並安裝缺少的前置模組，全部完成後繼續原安裝。遇到多個檔案或安全警告會請你確認。請另行確認版本及啟用狀態。","Download all scans and installs missing dependencies in order, then resumes installation. Confirm file choices and security prompts. Check versions and enabled status separately.","一括ダウンロードは不足分を順に検査・導入してから元の導入に戻ります。ファイル選択と警告を確認してください。バージョンと有効状態は別途確認してください。"),
                    TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DarkSlateGray,Margin=new Thickness(0,10,0,12)};
                DockPanel.SetDock(title,Dock.Top);body.Children.Add(title);
                DockPanel.SetDock(note,Dock.Top);body.Children.Add(note);
                var row=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
                DockPanel.SetDock(row,Dock.Bottom);body.Children.Add(row);
                var list=new ListBox{Style=null,Background=Brushes.White,Foreground=Brushes.Black,ItemsSource=Names,SelectedIndex=0};
                body.Children.Add(list);
                Button Add(string label)
                {
                    var btn=new Button{Content=label,Style=null,Padding=new Thickness(12,7,12,7),Margin=new Thickness(6,12,0,0)};
                    row.Children.Add(btn);return btn;
                }
                var all=Add(Locale.T("一鍵下載全部"));
                all.Background=new SolidColorBrush(Color.FromRgb(166,217,250));
                all.Foreground=new SolidColorBrush(Color.FromRgb(16,44,67));
                all.IsEnabled=missing.Count>0;
                all.Click+=(_,_)=>{batch=true;dialog.DialogResult=true;};
                var copy=Add(Locale.T("複製名稱"));
                copy.IsEnabled=missing.Count>0;
                copy.Click+=(_,_)=>{
                    try{Clipboard.SetText((string)list.SelectedItem);copy.Content=Locale.T("已複製");}
                    catch(Exception){note.Text=Locale.Pick("剪貼簿忙碌中，請再試一次。","Clipboard busy. Try again.","クリップボードが使用中です。再試行してください。");}
                };
                list.SelectionChanged+=(_,_)=>copy.Content=Locale.T("複製名稱");
                Add(missing.Count>0?Locale.T("略過缺少項目"):Locale.T("繼續安裝")).Click+=(_,_)=>dialog.DialogResult=true;
                var cancel=Add(Locale.T("暫停安裝")); cancel.IsCancel=true;cancel.IsDefault=true;
                dialog.Content=body;
                dialog.Loaded+=(_,_)=>cancel.Focus();
                return dialog.ShowDialog()==true;
            });
            if(!batch) return proceed;
            var failures=new List<string>();
            foreach(var key in missing.Keys.ToArray())
            {
                Refresh();
                if(!missing.TryGetValue(key,out var label))continue;
                try
                {
                    var source=sources.GetValueOrDefault(key);
                    if(ancestors.Count>=12 || ancestors.Contains(Link(source)))
                        throw new InvalidDataException(Locale.Pick("前置項目循環或層數過深","Circular or overly deep dependency chain","依存関係が循環しているか深すぎます"));
                    var success=await Application.Current.Dispatcher.InvokeAsync(()=>
                        new ModDownloader().DownloadRequirement(label,source,ancestors)).Task.Unwrap();
                    if(!success)
                    {
                        failures.Add(label+Locale.Pick("（已取消或遭攔截）","(cancelled or blocked)","（中止またはブロック）"));
                        break;
                    }
                    missing.Remove(key);
                }
                catch(Exception e)
                {
                    failures.Add(label+"（"+(e is InvalidDataException?e.Message:Locale.Pick("無法確認來源或連線失敗","Unknown source or connection failure","配布元不明または接続失敗"))+"）");
                }
            }
            Refresh();
            if(missing.Count==0)return true;
            result=Locale.Pick("未完成 ","Unfinished ","未完了 ")+string.Join("、",failures.Take(2))+Locale.Pick("。\n可複製名稱手動搜尋。已完成的項目會保留。\n",".\nCopy the name to search manually. Completed items are kept.\n","。\n名前をコピーして検索できます。完了した項目は保持します。\n");
        }
        return true;
    }
}
