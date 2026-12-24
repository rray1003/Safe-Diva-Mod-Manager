using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DivaModManager.Common.Config;
using DivaModManager.Common.Helpers;
using DivaModManager.Features.Debug;
using DivaModManager.Features.DML;
namespace DivaModManager.Features.Extract;

public static partial class Extractor
{
    public static Task<bool> ExtractMain(ExtractInfo extract) => Task.Run(()=>Guarded(extract));
    internal static Task<bool> InstallPrerequisite(ExtractInfo extract,System.Collections.Generic.HashSet<string> chain) =>
        Task.Run(()=>Guarded(extract,chain));
    static async Task<bool> Guarded(ExtractInfo info,System.Collections.Generic.HashSet<string> chain=null)
    {
        if(info==null||info.MoveInfoList.Count==0) return false;
        var mv=info.MoveInfoList.Last();
        var source=mv.FullPath;
        bool owned=info.Type!=ExtractInfo.TYPE.DROP && Shield.Owned(source);
        var answer=Decision.Stop;
        bool installed=false, writing=false;
        Interlocked.Increment(ref MoveCount);
        try
        {
            if (BlockList.Denied(info)) return false;
            ModRequirements requirements=null;
            if(info.Site is not (ExtractInfo.SITE.DML or ExtractInfo.SITE.DMM))
            {
                var config=Global.ConfigJson.CurrentConfig;
                requirements=ModRequirements.Snapshot(config.ModsFolder,config.Launcher);
                requirements.FromSite(info);
            }
            using var check=new Shield(source);
            check.Open();
            Logger.WriteLine("Safe Diva Mod Manager · 正在掃描下載檔  "+Path.GetFileName(source),LoggerType.Info);
            async Task<bool> ScanForInstall(string target)
            {
                try { await Shield.Scan(target); return true; }
                catch(InvalidDataException ex) when (owned && ex.Data.Contains("DefenderThreat"))
                {
                    answer=GuardDialog.Ask(source,ex.Message,false,true,info,true);
                    if(answer==Decision.Clean)
                    {
                        try
                        {
                            await Shield.Scan(target);
                            GuardDialog.Tell("兩次掃描結果不一致，仍停止安裝。請檢查 Windows 安全性的保護歷程記錄。");
                        }
                        catch(InvalidDataException again) when (again.Data.Contains("DefenderThreat"))
                        { answer=Decision.Delete; }
                    }
                    return false;
                }
            }
            if (!await ScanForInstall(source)) return false;
            info.MoveInfoList.Clear();info.MoveInfoList.Add(mv);
            info.WindowLoggerViewFileName=Path.GetFileName(source);
            if(!string.IsNullOrEmpty(DMLUpdater.CheckDMLHash256Archive(FileHelper.CalculateSha256(source))))
                info.Site=ExtractInfo.SITE.DML;
            check.Unpack(info);
            Logger.WriteLine($"Safe Diva Mod Manager · 正在檢查 {check.Files.Count} 個檔案",LoggerType.Info);
            if (!await ScanForInstall(check.Root)) return false;
            var isMod=info.Site is not (ExtractInfo.SITE.DML or ExtractInfo.SITE.DMM);
            var impact=Impact.Inspect(check,isMod);
            check.Warnings.Clear();
            check.Warnings.AddRange(impact.Findings);
            if(check.Warnings.Count>0)
            {
                var msg=string.Join("\n\n",check.Warnings.Take(24));
                if(check.Warnings.Count>24) msg+=$"\n另有 {check.Warnings.Count-24} 個高風險項目。";
                answer=GuardDialog.Ask(source,msg,!impact.Critical,owned,info,isMod && impact.Remove.Count>0,true);
                if(answer==Decision.Clean)
                {
                    var removed=await check.CleanRiskFiles();
                    if (!GuardDialog.ConfirmCleaned(removed)) return false;
                }
                else if(answer!=Decision.Verified) return false;
            }
            if (BlockList.Denied(info)) return false;
            if(info.Site==ExtractInfo.SITE.DMM)
            {
                check.ReleaseFiles();
                var dir=Path.Combine(Global.downloadBaseLocation,"DMMe");
                Shield.NoLinks(dir); Directory.CreateDirectory(dir);
                var to=Path.Combine(dir,Path.GetFileNameWithoutExtension(source)+"-"+Guid.NewGuid().ToString("N")[..8]);
                Directory.Move(check.Root,to);
                mv.FullPathResult=to;
                installed=true;
                return true;
            }
            if(info.Site!=ExtractInfo.SITE.DML && requirements!=null)
            {
                requirements.FromPackage(check);
                if(!await requirements.ConfirmAsync(info,chain) || BlockList.Denied(info)) return false;
            }
            if(info.Site!=ExtractInfo.SITE.DML && !Global.ConfigJson.CurrentConfig.FirstOpen)
                throw new InvalidDataException("找不到 DivaModLoader，請先完成載入器設定。");
            using var gate=File.Open(Path.Combine(Global.assemblyLocation,"SafeDiva.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            try
            {
                var backup=SaveVault.Snapshot();
                Logger.WriteLine(backup==null?"沒有找到支援的既有存檔。":"安裝前已核對存檔備份。",LoggerType.Info);
            }
            catch(Exception e){throw new InvalidDataException("安裝前存檔保護檢查失敗，未寫入遊戲。\n"+e.Message);}
            check.Remember();
            check.ReleaseFiles();
            writing=true;
            installed=await InstallChecked(info,check);
            if(installed)
            {
                if(info.Site==ExtractInfo.SITE.DML){Global.ConfigJson.CurrentConfig.UpdateModLoaderVersion();ConfigJson.UpdateConfig();}
                Logger.WriteLine($"Safe Diva Mod Manager · 已完成安裝  {Path.GetFileName(source)}",LoggerType.Info);
            }
            return installed;
        }
        catch(Exception e)
        {
            Logger.WriteLine($"Safe Diva Mod Manager · {e.Message}", LoggerType.Error);
            var reason=e is InvalidDataException?e.Message:
                ((e.HResult & 65535) is 225 or 226)?"Windows 已因病毒或潛在有害軟體封鎖檔案。請查看 Windows 安全性的保護歷程記錄。":
                (writing?"安裝或清理作業未完成，請檢查目標資料夾與寫入權限。":"無法完成檔案檢查，可能是檔案損毀、已遭防毒隔離或暫存空間不足。")+"\n"+e.Message;
            answer=GuardDialog.Ask(source,reason,false,owned,info);
            return false;
        }
        finally
        {
            Interlocked.Decrement(ref MoveCount);
            if(owned && (installed || answer==Decision.Delete))
            {
                try {Shield.Remove(source); if(!installed) GuardDialog.Tell("已移除本次下載。");}
                catch(Exception ex) { GuardDialog.Tell("無法完整清除下載，請檢查以下路徑。\n"+source+"\n"+ex.Message); }
            }
        }
    }
}
