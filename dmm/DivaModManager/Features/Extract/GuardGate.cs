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
            Logger.WriteLine(Locale.Pick("Safe Diva Mod Manager · 正在掃描下載檔  ","Safe Diva Mod Manager · Scanning download  ","Safe Diva Mod Manager · ダウンロードを検査中  ")+Path.GetFileName(source),LoggerType.Info);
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
                            GuardDialog.Tell(Locale.Pick("兩次掃描結果不一致，仍停止安裝。請檢查 Windows 安全性的保護歷程記錄。","Inconsistent scans. Installation blocked. Check Windows Security protection history.","検査結果が一致しないためブロックしました。保護の履歴を確認してください。"));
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
            Logger.WriteLine(Locale.Pick($"Safe Diva Mod Manager · 正在檢查 {check.Files.Count} 個檔案",$"Safe Diva Mod Manager · Checking {check.Files.Count} files",$"Safe Diva Mod Manager · {check.Files.Count} 件を確認中"),LoggerType.Info);
            if (!await ScanForInstall(check.Root)) return false;
            var isMod=info.Site is not (ExtractInfo.SITE.DML or ExtractInfo.SITE.DMM);
            var impact=Impact.Inspect(check,isMod);
            check.Warnings.Clear();
            check.Warnings.AddRange(impact.Findings);
            if(check.Warnings.Count>0)
            {
                var msg=string.Join("\n\n",check.Warnings.Take(24));
                if(check.Warnings.Count>24) msg+=Locale.Pick($"\n另有 {check.Warnings.Count-24} 個高風險項目。",$"\n{check.Warnings.Count-24} more high-risk items.",$"\nほかに危険性の高い項目が {check.Warnings.Count-24} 件あります。");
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
                throw new InvalidDataException(Locale.Pick("找不到 DivaModLoader，請先完成載入器設定。","DivaModLoader not found. Set it up first.","DivaModLoader が見つかりません。先に設定してください。"));
            using var gate=File.Open(Path.Combine(Global.assemblyLocation,"SafeDiva.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            if(isMod && !Compatibility.Confirm(check,info,Global.ConfigJson.CurrentConfig.ModsFolder))return false;
            try
            {
                var backup=SaveVault.Snapshot();
                Logger.WriteLine(backup==null?Locale.Pick("沒有找到支援的既有存檔。","No supported saves found.","対応するセーブがありません。"):Locale.Pick("安裝前已核對存檔備份。","Save backups verified before installation.","導入前にセーブのバックアップを確認しました。"),LoggerType.Info);
            }
            catch(Exception e){throw new InvalidDataException(Locale.Pick("安裝前存檔保護檢查失敗，未寫入遊戲。\n","Save check failed before installation. No game files were written.\n","導入前のセーブ検査に失敗しました。ゲームには書き込んでいません。\n")+e.Message);}
            check.Remember();
            check.ReleaseFiles();
            writing=true;
            installed=await InstallChecked(info,check);
            if(installed)
            {
                if(info.Site==ExtractInfo.SITE.DML){Global.ConfigJson.CurrentConfig.UpdateModLoaderVersion();ConfigJson.UpdateConfig();}
                Logger.WriteLine(Locale.Pick($"Safe Diva Mod Manager · 已完成安裝  {Path.GetFileName(source)}",$"Safe Diva Mod Manager · Installed {Path.GetFileName(source)}",$"Safe Diva Mod Manager · 導入完了 {Path.GetFileName(source)}"),LoggerType.Info);
            }
            return installed;
        }
        catch(Exception e)
        {
            Logger.WriteLine($"Safe Diva Mod Manager · {e.Message}", LoggerType.Error);
            var reason=e is InvalidDataException?e.Message:
                ((e.HResult & 65535) is 225 or 226)?Locale.Pick("Windows 已因病毒或潛在有害軟體封鎖檔案。請查看 Windows 安全性的保護歷程記錄。","Windows blocked a potentially harmful file. Check protection history.","Windows が危険な可能性のあるファイルをブロックしました。保護の履歴を確認してください。"):
                (writing?Locale.Pick("安裝或清理作業未完成，請檢查目標資料夾與寫入權限。","Installation or cleanup incomplete. Check the destination and write permissions.","導入または除去が未完了です。対象フォルダーと書き込み権限を確認してください。"):Locale.Pick("無法完成檔案檢查，可能是檔案損毀、已遭防毒隔離或暫存空間不足。","File check failed. Check for corruption, quarantine or low temporary space.","検査失敗。破損、隔離、一時領域の空き容量を確認してください。"))+"\n"+e.Message;
            answer=GuardDialog.Ask(source,reason,false,owned,info);
            return false;
        }
        finally
        {
            Interlocked.Decrement(ref MoveCount);
            if(owned && (installed || answer==Decision.Delete))
            {
                try {Shield.Remove(source); if(!installed) GuardDialog.Tell(Locale.Pick("已移除本次下載。","This download was removed.","今回のダウンロードを削除しました。"));}
                catch(Exception ex) { GuardDialog.Tell(Locale.Pick("無法完整清除下載，請檢查以下路徑。\n","Could not fully remove the download. Check this path.\n","削除が未完了です。次のパスを確認してください。\n")+source+"\n"+ex.Message); }
            }
        }
    }
}
