using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows;
using Tomlyn;
using Tomlyn.Model;

namespace DivaModManager.Features.Extract;

// Pairwise checks of declared launch components and song definitions. Never load a DLL.
internal static class Compatibility
{
    static readonly StringComparer CI=StringComparer.OrdinalIgnoreCase;
    sealed class Mod
    {
        internal string Name;
        internal HashSet<string> Names=new(CI);
        internal Dictionary<string,string> Plugins=new(CI), Songs=new(CI), Incompat=new(CI);
    }
    static IEnumerable<string> Values(object value)=>value is string s?new[]{s}:(value as IEnumerable)?.OfType<string>()??Array.Empty<string>();
    static Mod Read(string config,bool incoming)
    {
        Shield.NoLinks(config);
        if(new FileInfo(config).Length>2097152)throw new InvalidDataException();
        var t=Toml.ToModel(File.ReadAllText(config));
        if(!incoming && t.TryGetValue("enabled",out var enabled)&&enabled is false)return null;
        string root=Path.GetDirectoryName(config);
        var mod=new Mod{Name=Path.GetFileName(root)};
        mod.Names.Add(mod.Name);
        foreach(var field in new[]{"name","id","mod_id"})
            if(t.TryGetValue(field,out var name)&&name is string id&&!string.IsNullOrWhiteSpace(id)){
                mod.Names.Add(id.Trim());
                if(field=="name")mod.Name=id.Trim();
            }
        if(t.TryGetValue("conflicts",out var raw)&&raw is TomlTable table)
            foreach(var item in table)
                if(item.Value is string risk && risk.ToLowerInvariant() is "crash" or "save_loss" or "startup_failure" or "softlock")
                    mod.Incompat[item.Key]=risk.ToLowerInvariant();
        string Safe(string path){
            if(string.IsNullOrWhiteSpace(path)||Path.IsPathRooted(path)||path.Contains(':')||path.Split('/','\\').Contains(".."))throw new InvalidDataException();
            var p=Path.GetFullPath(path,root);
            Shield.NoLinks(p);
            return p;
        }
        foreach(string key in new[]{"dll","dlls"})
            if(t.TryGetValue(key,out var dlls))
                foreach(string dll in Values(dlls).Take(64)){
                    string p=Safe(dll);
                    if(File.Exists(p)&&p.EndsWith(".dll",StringComparison.OrdinalIgnoreCase))mod.Plugins[Path.GetFileName(p)]=p;
                }
        var roots=new HashSet<string>(CI){root};
        foreach(var key in new[]{"include","include_dirs"})
            if(t.TryGetValue(key,out var dirs))
                foreach(var dir in Values(dirs).Take(64))roots.Add(Safe(dir));
        foreach(var dir in roots)
        foreach(var db in new[]{"mod_pv_db.txt","pv_db.txt"}){
            var file=Path.Combine(dir,"rom",db);
            if(!File.Exists(file))continue;
            Shield.NoLinks(file);
            if(new FileInfo(file).Length>16777216)throw new InvalidDataException();
            foreach(var line in File.ReadLines(file)){
                if(line.Length>4096)continue;
                var m=Regex.Match(line,@"^\s*pv_0*(\d+)\.song_file_name\s*=\s*(\S+)",RegexOptions.IgnoreCase);
                if(m.Success)mod.Songs[m.Groups[1].Value]=m.Groups[2].Value.Replace('\\','/');
            }
        }
        return mod;
    }
    static string Digest(string path)
    {
        Shield.NoLinks(path);
        using var f=File.OpenRead(path);
        if(f.Length>268435456)throw new InvalidDataException();
        return Convert.ToHexString(SHA256.HashData(f));
    }
    internal static List<string> Inspect(string mods,IEnumerable<string> configs,string replacing)
    {
        var issues=new List<string>();
        var known=new List<Mod>();
        int unread=0;
        if(Directory.Exists(mods)){
            Shield.NoLinks(mods);
            foreach(var dir in Directory.EnumerateDirectories(mods)){
                if(!string.IsNullOrEmpty(replacing)&&CI.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(replacing)),Path.GetFullPath(dir)))continue;
                var file=Path.Combine(dir,"config.toml");
                if(!File.Exists(file))continue;
                try{var mod=Read(file,false);if(mod!=null)known.Add(mod);}
                catch(Exception){unread++;}
            }
        }
        foreach(var config in configs){
            Mod a;
            try{a=Read(config,true);}catch(Exception){unread++;continue;}
            foreach(var b in known){
                string prefix=$"{a.Name} ↔ {b.Name}\n";
                foreach(var pair in new[]{(a,b),(b,a)})
                foreach(var entry in pair.Item1.Incompat)
                    if(pair.Item2.Names.Contains(entry.Key))issues.Add(prefix+"config.toml · "+Locale.Pick("作者標示的衝突","Declared conflict","作者が明記した競合")+" · "+entry.Value);
                foreach(var dll in a.Plugins.Keys.Intersect(b.Plugins.Keys,CI)){
                    try{
                        if(Digest(a.Plugins[dll])!=Digest(b.Plugins[dll]))
                            issues.Add(prefix+dll+" · "+Locale.Pick("兩個模組載入同名但內容不同的程式庫，可能載入錯誤版本，造成啟動失敗或當機。","Different builds of the same DLL may cause load failure or crashes.","同名 DLL の内容が異なり、読み込み失敗やクラッシュの恐れがあります。"));
                    }catch(Exception){unread++;}
                }
                foreach(var id in a.Songs.Keys.Intersect(b.Songs.Keys,CI))
                    if(!CI.Equals(a.Songs[id],b.Songs[id]))issues.Add(prefix+$"PV {id} · {a.Songs[id]} ↔ {b.Songs[id]}\n"+Locale.Pick("同一歌曲 ID 指向不同音訊，可能播放錯誤歌曲或與譜面不同步。","Same song ID points to different audio. Playback or chart timing may be wrong.","同一楽曲 ID の音源が異なり、誤再生や譜面ずれの恐れがあります。"));
                if(issues.Count>=40)break;
            }
            known.Add(a);
            if(issues.Count>=40)break;
        }
        if(unread>0)issues.Add(Locale.Pick($"有 {unread} 項設定或檔案無法比對，無法排除衝突。",$"{unread} items could not be checked for conflicts.",$"{unread} 件の競合を確認できませんでした。"));
        return issues.Distinct().ToList();
    }
    internal static bool Confirm(Shield check,ExtractInfo info,string mods)
    {
        var list=Inspect(mods,check.Files.Values.Select(f=>f.Name).Where(f=>CI.Equals(Path.GetFileName(f),"config.toml")),info.UpdateTarget);
        if(list.Count==0)return true;
        string prompt=string.Join("\n\n",list.Take(6));
        if(list.Count>6)prompt+=$"\n… (+{list.Count-6})";
        prompt+="\n\n"+Locale.Pick("建議選「否」暫停，先檢查或停用衝突模組。仍要安裝嗎？","Choose No to review or disable conflicting mods first. Install anyway?","「いいえ」で中止し、競合 MOD を確認または無効化してください。導入を続けますか？");
        return Application.Current.Dispatcher.Invoke(()=>MessageBox.Show(prompt,Locale.Pick("模組相容性檢查","Mod compatibility","MOD 互換性の確認"),MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes);
    }
}
