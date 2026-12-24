using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Windows.Security.Credentials.UI;

namespace DivaModManager.Features.Extract;

internal static class Diagnostics
{
    internal static string Sample(string file,string contents="Safe Diva Mod Manager test data")
    {
        var path=Shield.NewDownload("Safe Diva Mod Manager-test.zip");
        using var zip=ZipFile.Open(path,ZipArchiveMode.Create);
        foreach(var pair in new[]{("Sample/config.toml","enabled = true"),(file,contents)})
        {
            using var w=new StreamWriter(zip.CreateEntry(pair.Item1).Open());
            w.Write(pair.Item2);
        }
        return path;
    }
    internal static async Task<string> Test()
    {
        var path=Sample("Sample/demo.dll");
        try
        {
            using var shield=new Shield(path);
            shield.Open();
            await Shield.Scan(path);
            shield.Unpack();
            await Shield.Scan(shield.Root);
            if(shield.Files.Count!=2||shield.Warnings.Count!=1) throw new InvalidDataException("模擬檔案未按預期攔截。");
            return shield.Warnings[0];
        }
        finally {Shield.Remove(path);}
    }
    internal static async Task<string> Check()
    {
        var report=await Task.Run(Test);
        string hello="無法使用";
        try
        {
            if(await UserConsentVerifier.CheckAvailabilityAsync()==UserConsentVerifierAvailability.Available) hello="可用（尚未驗證身分）";
        }
        catch {}
        return $"防護自我檢查通過\n\nMicrosoft Defender 已掃描測試壓縮檔與解壓內容。\n風險規則成功攔截無害測試檔。\n{report}\n\nWindows Hello　{hello}\n\n已清除測試資料，沒有安裝任何模組。此測試不能推算惡意程式偵測率。";
    }
}

