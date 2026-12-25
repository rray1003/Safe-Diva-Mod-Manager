using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DivaModManager.Features.Extract;
using DivaModManager.Features.DML;
using DivaModManager.Models;
using DivaModManager.Misk;

namespace DivaModManager.Features.Download;

public partial class ModDownloader
{
    static string Normal(string name)=>new string((name??"").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
    internal static (string Site,long Id) RequirementId(string source)
    {
        if(!Uri.TryCreate(source,UriKind.Absolute,out var uri)||uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo!="")
            return default;
        var match=Regex.Match(uri.AbsolutePath,@"^/(mods|post|posts)/([1-9]\d*)/?$",RegexOptions.IgnoreCase);
        if(!match.Success||!long.TryParse(match.Groups[2].Value,out var id))return default;
        if(match.Groups[1].Value.Equals("mods",StringComparison.OrdinalIgnoreCase))
            return uri.Host is "gamebanana.com" or "www.gamebanana.com"?("gb",id):default;
        return uri.Host is "divamodarchive.com" or "www.divamodarchive.com"?("dma",id):default;
    }

    // Resolve identifiers through the platform APIs, never download an archive URL supplied by a package.
    internal async Task<bool> DownloadRequirement(string label,string source,HashSet<string> ancestors)
    {
        if(Normal(label) is "divamodloader" or "dml")
        {
            using var cancel=new System.Threading.CancellationTokenSource();
            await DMLUpdater.CheckForDMLUpdate(cancel);
            var cfg=Global.ConfigJson.CurrentConfig;
            var dir=Path.GetDirectoryName(cfg.Launcher);
            return File.Exists(Path.Combine(dir,"dinput8.dll")) && File.Exists(Path.Combine(dir,"config.toml"));
        }
        var (site,id)=RequirementId(source);
        bool search=string.IsNullOrWhiteSpace(source);
        if(search)
        {
            if(label.Length>120||label.Contains("://")||Normal(label).Length<2)
                throw new InvalidDataException(Locale.Pick("缺少可搜尋的名稱","Missing searchable name","検索できる名前がありません"));
            var query=$"https://gamebanana.com/apiv6/Mod/ByName?_sName={Uri.EscapeDataString(label)}&_idGameRow={Global.GAME_ID}&_csvProperties=_sName,_sProfileUrl&_nPerpage=20";
            var candidates=JsonSerializer.Deserialize<List<GameBananaAPIV4>>(await Global.GBclient.GetStringAsync(query));
            var exact=candidates?.Where(x=>x.Link!=null&&string.Equals(x.Title?.Trim(),label.Trim(),StringComparison.OrdinalIgnoreCase)).ToArray();
            if(exact?.Length!=1)throw new InvalidDataException(Locale.Pick("無唯一同名模組","No unique exact match","同名の項目を一つに特定できません"));
            (site,id)=RequirementId(exact[0].Link.AbsoluteUri);
        }
        if(site==null)throw new InvalidDataException(Locale.Pick("此來源需手動確認","Confirm this source manually","配布元を手動で確認してください"));
        string canonical=site=="gb"?$"gamebanana.com/mods/{id}":$"divamodarchive.com/posts/{id}";
        if(ancestors.Contains(canonical)) throw new InvalidDataException(Locale.Pick("循環相依","Circular dependency","循環する依存関係"));
        ExtractInfo item;
        string url,file;
        if(site=="gb")
        {
            var api=$"https://gamebanana.com/apiv6/Mod/{id}?_csvProperties=_sName,_aRequirements,_aGame,_sProfileUrl,_aPreviewMedia,_sDescription,_aSubmitter,_aCategory,_aSuperCategory,_aFiles,_tsDateUpdated,_aAlternateFileSources,_bHasUpdates,_aLatestUpdates";
            var mod=JsonSerializer.Deserialize<GameBananaAPIV4>(await Global.GBclient.GetStringAsync(api));
            if(mod?.Game?.GameId?.ToString()!=Global.GAME_ID||RequirementId(mod.Link?.AbsoluteUri)!=("gb",id)||
                mod.Files==null||mod.Files.Count==0)throw new InvalidDataException(Locale.Pick("找不到對應遊戲的檔案","No file for this game","対象ゲームのファイルがありません"));
            if(BlockList.Denied(mod))return false;
            if(search||Normal(mod.Title)!=Normal(label))
            {
                var confirm=new DownloadWindow(mod);
                confirm.ShowDialog();
                if(!confirm.YesNo)return false;
            }
            var chosen=mod.Files[0];
            if(mod.Files.Count>1)
            {
                var picker=new DownloadFileBox(mod.Files,mod.Title);
                picker.ShowDialog();
                chosen=mod.Files.FirstOrDefault(x=>x.DownloadUrl==picker.chosenFileUrl);
                if(chosen==null)return false;
            }
            url=chosen.DownloadUrl;file=chosen.FileName;
            if(!Regex.IsMatch(url??"",@"^https://gamebanana\.com/dl/[1-9]\d*$"))
                throw new InvalidDataException(Locale.Pick("無法確認官方下載網址","Cannot verify the official download URL","公式ダウンロード URL を確認できません"));
            item=mod;
        }
        else
        {
            var post=JsonSerializer.Deserialize<DivaModArchivePost>(await Global.DMAclient.GetStringAsync(Global.DMA_API_URL_POSTS+id));
            if(post?.ID!=id||post.Files==null||post.Files.Count==0||post.FileNames?.Count!=post.Files.Count)
                throw new InvalidDataException(Locale.Pick("找不到對應檔案","No matching file","一致するファイルがありません"));
            if(BlockList.Denied(post))return false;
            if(post.Explicit)
            {
                var warning=new ExplicitWindow(post.Explicit_Reason);
                warning.ShowDialog();
                if(!warning.YesNo)return false;
            }
            if(Normal(post.Name)!=Normal(label))
            {
                var confirm=new DownloadWindow(post);
                confirm.ShowDialog();
                if(!confirm.YesNo)return false;
            }
            int index=0;
            if(post.Files.Count>1)
            {
                var picker=new DownloadFileBoxDMA(post);
                picker.ShowDialog();
                index=post.Files.IndexOf(picker.chosenFileUrl);
                if(index<0)return false;
            }
            url=post.Files[index].AbsoluteUri;file=post.FileNames[index];
            if(!Regex.IsMatch(url??"",@"^https://divamodarchive\.com/api/v1/posts/"+id+@"/download/\d+$"))
                throw new InvalidDataException(Locale.Pick("無法確認官方下載網址","Cannot verify the official download URL","公式ダウンロード URL を確認できません"));
            item=post;
        }
        var path=await DownloadFile(item,url,file,new Progress<DownloadProgress>(ReportUpdateProgress),cancellationToken);
        if(cancelled||string.IsNullOrEmpty(path))return false;
        item.Type=ExtractInfo.TYPE.DOWNLOAD;
        item.Url=url;
        item.MoveInfoList.Add(new MoveInfoData{FullPath=path,FullPathResult=path,Status=ExtractInfo.EXTRACT_STATUS.DOWNLOAD_FILE});
        return await Extractor.InstallPrerequisite(item,ancestors);
    }
}
