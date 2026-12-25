using Microsoft.Win32;
using System;
using System.Windows;
namespace DivaModManager.Common.Config;

// Use the identical protocol and backup format as the per-user installer.
public static class RegistryConfig
{
    const string Protocol=@"Software\Classes\DivaModManager";
    const string Command=Protocol+@"\shell\open\command";
    const string Backup=@"Software\Safe Diva Mod Manager\Backup";
    static string Handler=>"\""+Environment.ProcessPath+"\" -download \"%1\"";
    public static void CheckGBHandler()
    {
        try
        {
            using var root=Registry.CurrentUser;
            using var command=root.OpenSubKey(Command);
            bool ours=string.Equals(command?.GetValue("") as string,Handler,StringComparison.OrdinalIgnoreCase);
            var question=ours?Locale.Pick("要取消 Safe Diva Mod Manager 的一鍵安裝，並還原先前的關聯嗎？","Disable one-click installation and restore the previous association?","ワンクリック導入を解除して以前の関連付けに戻しますか？"):Locale.Pick("要讓 Safe Diva Mod Manager 處理 GameBanana 和 Diva Mod Archive 的一鍵安裝嗎？","Handle GameBanana and Diva Mod Archive one-click links with Safe Diva Mod Manager?","GameBanana と Diva Mod Archive のワンクリック導入に本ツールを使用しますか？");
            if(MessageBox.Show(question,"Safe Diva Mod Manager",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            SetAssociation(root,!ours);
        }
        catch(Exception e){MessageBox.Show(Locale.Pick("一鍵安裝設定失敗。\n","Could not configure one-click installation.\n","ワンクリック導入の設定に失敗しました。\n")+e.Message,"Safe Diva Mod Manager");}
    }
    internal static void SetAssociation(RegistryKey root,bool enable)
    {
        using var scheme=root.CreateSubKey(Protocol);
        using var cmd=root.CreateSubKey(Command);
        bool ours=string.Equals(cmd.GetValue("") as string,Handler,StringComparison.OrdinalIgnoreCase);
        if(ours==enable)return;
        using var saved=root.CreateSubKey(Backup);
        void Set(RegistryKey where,string name,string id,string value)
        {
            if(enable)
            {
                if(where.GetValue(name) is string old) saved.SetValue(id,old);
                else saved.DeleteValue(id,false);
                where.SetValue(name,value);
            }
            else
            {
                if(saved.GetValue(id) is string old)where.SetValue(name,old);
                else where.DeleteValue(name,false);
                saved.DeleteValue(id,false);
            }
        }
        Set(scheme,"","Name","URL:divamodmanager");
        Set(scheme,"URL Protocol","Protocol","");
        Set(cmd,"","Command",Handler);
        if(enable)saved.SetValue("Saved","1");else saved.DeleteValue("Saved",false);
    }
}
