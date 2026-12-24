// Safe Diva Mod Manager 1.2, 2026-12-24. GPL-3.0. Windows 11 x64.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using SharpCompress.Archives;

namespace DivaModManager.Features.Extract;

internal sealed class Shield : IDisposable
{
    internal static long Limit => Math.Max(0,new DriveInfo(Path.GetPathRoot(Global.downloadBaseLocation)).AvailableFreeSpace-67108864);
    internal readonly List<string> Warnings = new();
    internal readonly Dictionary<string,FileStream> Files = new(StringComparer.OrdinalIgnoreCase);
    internal string Root {get; private set;}
    readonly string source;
    FileStream original;
    static readonly string[] Programs = ".dll .exe .acm .ax .efi .mui .tsp .vxd .cpl .msixbundle .appxbundle .xap .asi .com .scr .ocx .sys .drv .msi .msp .msix .appx .pif .jar .xll .so .dylib .node .addon .vst3".Split(' ');
    static readonly string[] Scripts = ".ps1 .ps1xml .psc1 .psm1 .ps2 .ps2xml .msh .vba .mjs .cjs .jsx .vss .vst .vbe .adp .ade .msc .msp .mst .hta .shtm .shtml .xhtml .ws .wsh .jse .pyc .pyd .rb .pl .gadget .library-ms .search-ms .appref-ms .website .diagcab .hlp .xlsb .xlam .dotm .doc .xls .ppt .vhdx .vmdk .img .desktop .command .autorun .url .scf .cer .pfx .crt .psd1 .bat .cmd .js .vbs .vb .wsf .wsc .reg .inf .lnk .chm .sh .py .pyw .lua .ahk .sct .application .settingcontent-ms .html .htm .svg .xaml .iso .vhd .docm .xlsm .pptm".Split(' ');
    static readonly string[] Packed = ".zip .7z .arj .lz4 .lz .gzip .bzip2 .z .zipx .lzh .lzma .xar .cpio .jar .apk .dmg .ace .tarball .z01 .r00 .rar .tar .gz .xz .bz2 .cab .zst .tgz .001 .wim".Split(' ');
    static readonly Regex Reserved = new(@"^(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|COM[0-9¹²³]|LPT[0-9¹²³])\s*(\.|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);

    internal static string Component(string name)
    {
        if(string.IsNullOrWhiteSpace(name) || name.Length>255 || name.TrimEnd(' ','.')!=name ||
           name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || Reserved.IsMatch(name) ||
           name.Any(c=>char.IsControl(c)||char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format))
            throw new InvalidDataException("壓縮檔含不安全的路徑、裝置名稱或隱藏字元，可能寫入指定資料夾以外的位置。");
        return name;
    }
    internal static void NoLinks(string path)
    {
        for(string p=Path.GetFullPath(path);p!=null;p=Path.GetDirectoryName(p))
        {
            try { if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0) throw new InvalidDataException("路徑包含連結，無法確認實際讀寫位置。"); }
            catch(FileNotFoundException){} catch(DirectoryNotFoundException){}
        }
    }
    internal static void CheckName(string name)
    {
        Component(name);
        Component(Path.GetFileNameWithoutExtension(name));
        if (Path.GetExtension(name).ToLowerInvariant() is not (".zip" or ".7z" or ".rar"))
            throw new InvalidDataException("只支援 ZIP、7Z、RAR 模組壓縮檔。");
    }
    internal static string NewDownload(string name)
    {
        CheckName(name);
        NoLinks(Global.downloadBaseLocation);
        var parent=Directory.CreateDirectory(Path.Combine(Global.downloadBaseLocation,"md_"+Guid.NewGuid().ToString("N"))).FullName;
        return Path.Combine(parent,name);
    }
    internal static bool Owned(string path)
    {
        var parent=Directory.GetParent(Path.GetFullPath(path));
        return parent!=null && parent.Parent!=null && parent.Parent.FullName.Equals(Path.GetFullPath(Global.downloadBaseLocation),StringComparison.OrdinalIgnoreCase)
            && Regex.IsMatch(parent.Name,"^md_[a-f0-9]{32}$");
    }
    internal static void Remove(string path)
    {
        if(!Owned(path)) throw new IOException("這不是本次管理器建立的下載，已保留原檔。");
        NoLinks(path);
        File.Delete(path);
        var dir=Path.GetDirectoryName(path);
        if(Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
    }
    internal Shield(string path) { source=path; }
    internal void Open()
    {
        CheckName(Path.GetFileName(source));
        if(source.StartsWith(@"\\") || !Path.IsPathFullyQualified(source)) throw new InvalidDataException("請使用本機磁碟的檔案。");
        NoLinks(source);
        original=File.Open(source,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(original.Length==0) throw new InvalidDataException("下載檔為空。");
    }
#if MODE_TESTS
    internal static string SimulatedThreat;
    internal static int SimulatedScans;
    internal static readonly List<string> ScanHistory=new();
#endif
    internal static async Task Scan(string path)
    {
#if MODE_TESTS
        ScanHistory.Add(path);
        if(path==SimulatedThreat)
        {
            SimulatedScans++;
            VerifyResult(2,"Threat : TEST");
        }
#endif
        var tool=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Windows Defender","MpCmdRun.exe");
        if(!File.Exists(tool)) throw new InvalidDataException("找不到 Microsoft Defender，請在 Windows 安全性中確認防毒功能已安裝並啟用。");
        var info=new ProcessStartInfo(tool){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(tool)};
        foreach(string arg in new[]{"-Scan","-ScanType","3","-File",path,"-DisableRemediation"}) info.ArgumentList.Add(arg);
        using var process=Process.Start(info);
        var output=process.StandardOutput.ReadToEndAsync();
        var error=process.StandardError.ReadToEndAsync();
        using var timeout=new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(15));
        try {await process.WaitForExitAsync(timeout.Token);}
        catch(OperationCanceledException) { try {process.Kill();} catch{} throw new InvalidDataException("Defender 掃描超過 15 分鐘，無法確認檔案安全。"); }
        var log=(await output)+"\n"+(await error);
        VerifyResult(process.ExitCode,log);
    }
    internal static void VerifyResult(int code,string log)
    {
        if(code==0 && !Regex.IsMatch(log,@"(?im)^\s*(Threat|Error|Failed)\b") && Regex.IsMatch(log,@"(?im)^\s*Scanning .+ found no threats\.\s*$") && log.Contains("Scan finished.")) return;
        var threat=Regex.Match(log,@"(?im)^\s*Threat(?:\s+Name)?\s*[:= ]+\s*([a-z0-9!_.:/\-]{3,120})");
        if(threat.Success)
        {
            var detected = new InvalidDataException("Microsoft Defender 偵測到威脅「"+threat.Groups[1].Value+"」。請刪除這次的下載，並查看 Windows 安全性的保護歷程記錄。");
            detected.Data["DefenderThreat"]=true;
            throw detected;
        }
        throw new InvalidDataException($"Microsoft Defender 未回報掃描通過（代碼 {code}）。可能偵測到威脅、掃描失敗或無法辨識結果。請查看 Windows 安全性的保護歷程記錄，確認防毒已啟用。");
    }
    internal static string Risk(string file, ReadOnlySpan<byte> header)
    {
        var ext=Path.GetExtension(file).ToLowerInvariant();
        if(Programs.Contains(ext)) return "含可執行程式或程式庫，載入後可用你的權限執行程式碼";
        if(Scripts.Contains(ext)) return "含指令碼、捷徑或可啟動外部程式的檔案";
        if(header.StartsWith(new byte[]{0x4C,0,0,0,1,0x14,2,0}) || header.StartsWith(new byte[]{0x00,0x61,0x73,0x6d}) || header.StartsWith("MZ"u8) || header.StartsWith("\u007fELF"u8) || header.StartsWith("#!"u8)) return "檔案開頭符合程式或指令碼格式，副檔名可能有誤";
        if(Packed.Contains(ext) || header.StartsWith(new byte[]{31,139}) || header.StartsWith("MSCF"u8) || header.StartsWith("BZh"u8) || header.StartsWith("PK\u0003\u0004"u8) || header.StartsWith("Rar!"u8) || header.StartsWith(new byte[]{55,122,188,175,39,28}))
            return "內含另一層壓縮檔，無法逐項確認裡面的內容";
        return null;
    }
    internal void Unpack(ExtractInfo info=null)
    {
        NoLinks(Global.downloadBaseLocation);
        Root=Path.Combine(Global.downloadBaseLocation,"temp_"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
        NoLinks(Root);
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var manifest=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
        long total=0;
        var available=new DriveInfo(Path.GetPathRoot(Root)).AvailableFreeSpace;
        using(var archive=ArchiveFactory.OpenArchive(source))
        {
            if(archive.Type.ToString() is not ("Zip" or "SevenZip" or "Rar")) throw new InvalidDataException("檔案格式與支援的壓縮格式不符。");
            foreach(var entry in archive.Entries)
            {
                if(entry.IsEncrypted || entry.LinkTarget!=null || entry.Key==null || entry.IsSplitAfter)
                    throw new InvalidDataException("壓縮檔包含密碼保護、分卷或連結，無法完整檢查。");
                var key=entry.Key.Replace('/','\\');
                if(entry.IsDirectory) key=key.TrimEnd('\\');
                var parts=key.Split('\\');
                if(parts.Length>120 || seen.Count>=500000 || !seen.Add(key))
                    throw new InvalidDataException("檔案名稱重複、路徑過深或項目過多。");
                foreach(var part in parts) Component(part);
                var target=Path.GetFullPath(Path.Combine(Root,key));
                if(!target.StartsWith(Root+"\\",StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("模組路徑超出暫存區。");
                if(entry.Size<0 || entry.Size>available-total-67108864) throw new InvalidDataException("解壓縮所需空間不足或檔案大小不明。");
                if(entry.IsDirectory) continue;
                total+=entry.Size;
                manifest.Add(key,entry.Size);
            }
        }
        if(manifest.Count==0||total==0)throw new InvalidDataException("壓縮檔沒有可檢查的內容。");
        if(info==null)
        {
            info=new ExtractInfo{Type=ExtractInfo.TYPE.DROP,Site=ExtractInfo.SITE.LOCAL};
            info.MoveInfoList.Add(new MoveInfoData{FullPath=source});
        }
        var mv=info.MoveInfoList.Last();
        mv.Status=ExtractInfo.EXTRACT_STATUS.ARCHIVE_EXTRACT;
        mv.FullPathResult=Root;
        using var bin=Pin(Extractor.SEVENZIP_CONSOLE_EXE_LOCAL_PATH,"2BFF20BD679D45166B8C2D039044A4CA16189E6D69FF9C82345B4C1306986EC4");
        using var lib=Pin(Path.Combine(Path.GetDirectoryName(bin.Name),"7z.dll"),"9657871FDD714C96A3A21F59ABF04ABB14944516C2A10C8CB606C12A71A75957");
        Global.ConfigJson.SevenZipConsolePath=bin.Name;
        Global.ConfigJson.SevenZipConsoleVersion="26.01";
        if(!Extractor.ExtractCore(info)||mv.Result!=ExtractInfo.EXTRACT_RESULT.EXTRACT_SUCCESS)
            throw new InvalidDataException("解壓縮未完整通過，已停止安裝。原因為 "+mv.Result+"。");
        Inspect(Root);
        if(Files.Count!=manifest.Count || Files.Any(f=>!manifest.TryGetValue(f.Key,out var n)||f.Value.Length!=n))
            throw new InvalidDataException("解壓縮後的檔名或大小與壓縮檔記錄不符。");
    }
    static FileStream Pin(string path,string expected)
    {
        NoLinks(path);
        var file=File.OpenRead(path);
        if(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(file))==expected) return file;
        file.Dispose();throw new InvalidDataException("內建的解壓縮元件已變更，請重新安裝管理器。");
    }
    void Inspect(string root)
    {
        NoLinks(root);
        if(Common.Helpers.FileHelper.TryFindUnsafeFileSystemReference(root,out var reason)) throw new InvalidDataException("解壓內容包含不安全的檔案連結。\n"+reason);
        var buffer=new byte[16];
        foreach(var target in Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories))
        {
            var key=Path.GetRelativePath(root,target);
            var locked=File.OpenRead(target);
            Files.Add(key,locked);
            int got=locked.ReadAtLeast(buffer.AsSpan(0,16),16,false);
            locked.Position=0;
            var warning=Risk(key,buffer.AsSpan(0,got));
            if(warning!=null)Warnings.Add(key+"  ·  "+warning);
        }
    }
    internal async Task<string[]> CleanRiskFiles()
    {
        // Only entries from the validated, locked staging tree may be removed.
        NoLinks(Root);
        await Scan(Root);
        var flagged=Impact.Inspect(this).Remove.ToList();
        if(flagged.Count==0) throw new InvalidDataException("重新檢查未能定位風險檔案，已停止安裝。");
        foreach(var key in flagged)
        {
            var file=Files[key];
            string full=Path.GetFullPath(file.Name);
            if(!full.StartsWith(Root+"\\",StringComparison.OrdinalIgnoreCase) ||
               !Path.GetRelativePath(Root,full).Equals(key,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("檔案不在本次暫存區，已停止清理。");
            file.Dispose();
            Files.Remove(key);
            NoLinks(full);
            File.Delete(full);
        }
        await Scan(source);
        await Scan(Root);
        var after=Impact.Inspect(this);
        if(after.Findings.Count>0)
            throw new InvalidDataException("清理後完整複掃仍有風險，已停止安裝。\n"+string.Join("\n",after.Findings.Take(12)));
        if(Common.Helpers.FileHelper.TryFindUnsafeFileSystemReference(Root,out _) ||
            !Files.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase).SetEquals(
                Directory.EnumerateFiles(Root,"*",SearchOption.AllDirectories).Select(p=>Path.GetRelativePath(Root,p))))
            throw new InvalidDataException("清理後的暫存內容有變動，已停止安裝。");
        Warnings.Clear();
        if(!Files.Keys.Any(k=>Path.GetFileName(k).Equals("config.toml",StringComparison.OrdinalIgnoreCase)) ||
            !Files.Any(f=>f.Value.Length>0 && Path.GetFileName(f.Key).ToLowerInvariant() is not
                ("config.toml" or "config_e.toml" or "mod.json" or "desktop.ini" or "thumbs.db") &&
                Path.GetExtension(f.Key).ToLowerInvariant() is not (".txt" or ".md")))
            throw new InvalidDataException("清理後缺少 config.toml 或有效模組內容，已停止安裝。");
        return flagged.ToArray();
    }

    static string Identity(FileStream f)
    {
        f.Position=0;
        var id=Path.GetFileName(f.Name)+"|"+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(f));
        f.Position=0;return id;
    }
    readonly Dictionary<string,int> previous=new(StringComparer.OrdinalIgnoreCase);
    internal void Remember()
    {
        foreach(var file in Files.Values)
        {
            var id=Identity(file);
            previous[id]=previous.GetValueOrDefault(id)+1;
        }
    }
    internal void ReleaseFiles()
    {
        foreach(var stream in Files.Values)stream.Dispose();
        Files.Clear();
    }
    internal void LockForInstall(string folder)
    {
        if(!Path.GetFullPath(folder).StartsWith(Root+"\\",StringComparison.OrdinalIgnoreCase) && !folder.Equals(Root,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("解壓縮位置已變更。");
        Inspect(folder);
        if(Files.Count==0) throw new InvalidDataException("找不到要安裝的模組檔案。");
        foreach(var f in Files.Values)
        {
            var id=Identity(f);
            if(!previous.TryGetValue(id,out int n)||n<1) throw new InvalidDataException("檢查完成後檔案內容已變更，已取消安裝。");
            previous[id]=n-1;
        }
    }
    internal void CopyChecked(string from,string to)
    {
        NoLinks(to);
        var key=Path.GetRelativePath(installRoot,from);
        if(!Files.TryGetValue(key,out var input) || !input.Name.Equals(from,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("拒絕複製未檢查的檔案。");
        input.Position=0;
        using var dst=File.Open(to,FileMode.Create,FileAccess.Write,FileShare.None);
        input.CopyTo(dst);
    }
    string installRoot;
    internal void MergeSettings(string folder,bool canChange,Action change)
    {
        installRoot=folder;
        var cfg="config.toml";
        if(!Files.Remove(cfg,out var old)){change();return;}
        if(!canChange){Files.Add(cfg,old);change();return;}
        old.Dispose();change();
        var full=Path.Combine(folder,cfg);
        NoLinks(full);
        Files.Add(cfg,File.OpenRead(full));
    }
    public void Dispose()
    {
        original?.Dispose();
        foreach(var stream in Files.Values) stream.Dispose();
        if(Root!=null && Directory.Exists(Root)) {NoLinks(Root);Directory.Delete(Root,true);}
    }
}

