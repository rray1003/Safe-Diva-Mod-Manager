using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Tomlyn;

namespace DivaModManager.Features.Extract;

// Inspect only locked staging files. No mod code is loaded or executed.
internal sealed class Impact
{
    internal readonly HashSet<string> Remove=new(StringComparer.OrdinalIgnoreCase);
    internal readonly List<string> Findings=new();
    internal bool Critical;
    static readonly Regex SaveName=new(@"(^|/)(save[_ -]?(data|game|file)?s?|system_save_data)(/|\.|$)|\.ldat$|\.sav$|steam_autocloud\.vdf$|/steam/[0-9]+/[^/]+\.dat$|(^|/)[a-f0-9]{16,}\.dat$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    internal static void CheckUpdate(string directory)
    {
        foreach(var f in Directory.EnumerateFiles(directory,"*",SearchOption.AllDirectories))
        {
            string relative=Path.GetRelativePath(directory,f).Replace('\\','/');
            if(SaveName.IsMatch(relative))
                throw new InvalidDataException(Locale.Pick("存檔保護：更新會清除舊模組中的疑似存檔，已保留舊模組。\n","Save protection blocked an update that could remove save files in the existing mod.\n","既存 MOD 内のセーブが削除される恐れがあるため更新を中止しました。\n")+relative);
        }
    }
    internal static void CheckLaunch(string mods)
    {
        if(!Directory.Exists(mods))return;
        Shield.NoLinks(mods);
        foreach(var dir in Directory.EnumerateDirectories(mods))
        {
            var config=Path.Combine(dir,"config.toml");
            if(!File.Exists(config))continue;
            Shield.NoLinks(config);
            using var file=File.OpenRead(config);
            var result=new Impact();
            result.Examine("config.toml",file,null,true);
            if(result.Critical)
                throw new InvalidDataException(Locale.Pick("已啟用的模組可能導致啟動或存檔異常。\n","Enabled mods could disrupt startup or saving.\n","有効な MOD が起動や保存に影響する可能性があります。\n")+Path.GetFileName(dir)+"\n"+string.Join("\n",result.Findings.Take(4)));
        }
    }
    static readonly Regex SaveText=new(@"project diva mega39|steamremotestorage|save[_ -]?(game|data|path|dir|file)|\.ldat\b|appdata[/\\]+(eden|diva|mmfx|sega)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex Destructive=new(@"deletefile[aw]?|remove-item|erase\s+|del\s+|file\.delete|file\.writeall|filedelete|delete[_ -]?save|reset[_ -]?save|truncate",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex Hooks=new(@"exitprocess|terminateprocess|atexit|onshutdown|on_game_exit",RegexOptions.IgnoreCase);
    static readonly Regex Inject=new(@"createremotethread|writeprocessmemory|virtualprotect|installhook|detourattach",RegexOptions.IgnoreCase);
    void Flag(string key,string detail,bool critical=false,bool removable=true)
    {
        if(removable)Remove.Add(key);
        if(critical)Critical=true;
        if(Findings.Count<200 || (critical && Findings.Count==200))Findings.Insert(critical?0:Findings.Count,key+"  ·  "+detail);
    }
    internal static Impact Inspect(Shield check,bool mod=true)
    {
        var result=new Impact();
        foreach(var (key,stream) in check.Files)
        {
            stream.Position=0;
            try {result.Examine(key,stream,check,mod);}
            finally {stream.Position=0;}
        }
        return result;
    }
    void Examine(string key,FileStream file,Shield check,bool mod)
    {
        var header=new byte[16];
        int n=file.ReadAtLeast(header,16,false);
        var risk=Shield.Risk(key,header.AsSpan(0,n));
        var path=key.Replace('\\','/').ToLowerInvariant();
        var name=Path.GetFileName(path);
        var ext=Path.GetExtension(path);
        if(risk!=null)Flag(key,risk+Locale.Pick("。程式碼可能影響啟動、執行、退出或存檔，無法靠靜態檢查排除。",". Static checks cannot exclude effects on launch, gameplay, exit or saving.","。静的検査では起動、実行、終了、保存への影響を除外できません。"));
        if(!mod)return;
        if(SaveName.IsMatch(path))
            Flag(key,Locale.Pick("存檔保護：疑似夾帶存檔或雲端同步資料，不允許直接安裝。","Possible save or cloud sync files. Direct installation blocked.","セーブまたはクラウド同期データの可能性があり直接導入をブロックしました。"),true);
        if(name is "divamegamix.exe" or "steam_api64.dll" or "dinput8.dll" or "dxgi.dll" or "winmm.dll" or "version.dll")
            Flag(key,Locale.Pick("啟動風險：可能與遊戲主程式、載入器或其他啟動元件衝突。","Possible conflict with the game, loader or startup components.","ゲーム本体やローダーなどの起動部品と競合する恐れがあります。"));
        if(ext is ".ips" or ".bps" or ".xdelta" or ".asi")
            Flag(key,Locale.Pick("執行風險：修補檔可能與目前遊戲版本不相容。","The patch may be incompatible with this game version.","パッチがゲームのバージョンと合わない可能性があります。"));
        if(ext==".dll" && n>=2 && header[0]=='M' && header[1]=='Z')
        {
            try
            {
                file.Position=0;
                using var pe=new System.Reflection.PortableExecutable.PEReader(file,System.Reflection.PortableExecutable.PEStreamOptions.LeaveOpen);
                if(pe.PEHeaders.CoffHeader.Machine!=System.Reflection.PortableExecutable.Machine.Amd64 &&
                    (!pe.HasMetadata || pe.PEHeaders.CorHeader?.Flags.HasFlag(System.Reflection.PortableExecutable.CorFlags.Requires32Bit)==true))
                    Flag(key,Locale.Pick("啟動風險：程式庫架構與 x64 遊戲不符。","Library architecture does not match the x64 game.","ライブラリが x64 ゲームに対応していません。"));
            }
            catch(BadImageFormatException){Flag(key,Locale.Pick("啟動風險：程式庫格式損毀或無法解析。","Library is corrupt or unreadable.","ライブラリが破損しているか読み取れません。"),true);}
        }
        bool config=name=="config.toml";
        bool settings=ext is ".toml" or ".ini" or ".json" or ".cfg" or ".yaml" or ".yml" or ".xml";
        if(!settings && risk==null)return;
        if(config && file.Length>2*1024*1024)throw new InvalidDataException(Locale.Pick("模組設定過大，無法完成相容性檢查。","Mod configuration too large for compatibility checks.","設定が大きすぎて互換性を確認できません。"));
        file.Position=0;
        if(config)
        {
            using var reader=new StreamReader(file,Encoding.UTF8,true,4096,true);
            var text=reader.ReadToEnd();
            try
            {
                var table=Toml.ToModel(text);
                if(check==null && table.TryGetValue("enabled",out var enabled) && enabled is false)return;
                foreach(var field in new[]{"dll","dlls","include","include_dirs"})
                {
                    if(!table.TryGetValue(field,out var value))continue;
                    var values=value is string str?new[]{str}:(value as IEnumerable)?.OfType<string>()??Array.Empty<string>();
                    foreach(var raw in values)
                    {
                        var relative=raw.Replace('/','\\');
                        if(Path.IsPathRooted(relative)||relative.Split('\\').Contains("..")||relative.Contains(':'))
                            Flag(key,Locale.Pick("啟動與存檔保護：設定引用模組目錄外的路徑。","Configuration references a path outside the mod directory.","設定が MOD フォルダー外を参照しています。"),true,false);
                        else if(field.StartsWith("dll") && !string.IsNullOrWhiteSpace(relative))
                        {
                            var link=Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file.Name),relative));
                            if(check==null)Shield.NoLinks(link);
                            if(check==null?!File.Exists(link):!check.Files.ContainsKey(Path.GetRelativePath(check.Root,link)))
                                Flag(key,Locale.Pick("啟動風險：設定需要的程式庫不存在，可能導致無法啟動。 ","Missing required library may prevent startup. ","必要なライブラリがなく起動に失敗する可能性があります。")+relative,true,false);
                        }
                    }
                }
            }
            catch(Exception ex) when(ex is not InvalidDataException)
            {throw new InvalidDataException(Locale.Pick("啟動檢查未通過，無法解析設定檔 ","Startup check failed. Cannot parse configuration ","起動検査失敗。設定を解析できません：")+key);}
            file.Position=0;
        }
        // Stream all relevant code/configuration bytes, including UTF-16 strings spanning blocks.
        var data=new byte[65536];
        bool save=false,erase=false,exit=false,patch=false;
        string tail="";
        while((n=file.Read(data))>0)
        {
            string text=tail+Encoding.Latin1.GetString(data,0,n).Replace("\0","");
            save|=SaveText.IsMatch(text);
            erase|=Destructive.IsMatch(text);
            exit|=Hooks.IsMatch(text);
            patch|=Inject.IsMatch(text);
            tail=text.Length<=128?text:text[^128..];
        }
        if(save && erase)Flag(key,Locale.Pick("存檔保護：同時發現存檔相關字串和刪除或改寫操作。無法確認用途，禁止直接放行。","Save references and delete or rewrite operations found together. Intent unknown. Override blocked.","セーブ関連の記述と削除・書き換え操作が同時に見つかりました。目的不明のため解除できません。"),true,!config);
        else if(save)Flag(key,Locale.Pick("存檔風險：可能改變儲存位置、格式或同步方式，進度可能無法讀取。","Changes to save location, format or syncing could make progress unreadable.","保存先、形式、同期の変更で進行状況を読み込めなくなる恐れがあります。"),false,!config);
        if(exit)Flag(key,Locale.Pick("關閉風險：含退出或終止程式相關字串，可能影響存檔寫入時機。","Exit or termination references could affect when saves are written.","終了処理の記述がセーブの書き込み時期に影響する可能性があります。"),false,!config);
        if(patch)Flag(key,Locale.Pick("執行風險：含修改程式記憶體或掛鉤相關字串，可能造成當機或衝突。","Memory editing or hook references may cause crashes or conflicts.","メモリ変更やフックの記述があり、クラッシュや競合の恐れがあります。"),false,!config);
    }
}
