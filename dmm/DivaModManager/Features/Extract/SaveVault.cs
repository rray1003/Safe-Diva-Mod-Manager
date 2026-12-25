using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DivaModManager.Features.Extract;

internal static class SaveVault
{
#if MODE_TESTS
    internal static string Roaming=Path.Combine(AppContext.BaseDirectory,"TestSaves",Guid.NewGuid().ToString("N"));
    internal static string Vault=>Path.Combine(Roaming,"Snapshots");
    internal static bool Running;
#else
    static string Roaming=>Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    internal static string Vault=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SafeDivaModManager","SaveBackups");
    internal static bool Running { get {using var game=Game();return game!=null;} }
#endif
    static readonly string[] Roots={@"SEGA\Project DIVA MEGA39's\Steam","DIVA","EDEN","MMFX"};
    static readonly object Sync=new();
    internal record Entry(string Relative,long Size,string Hash);
    static bool Save(string p)=>Path.GetExtension(p).ToLowerInvariant() is ".dat" or ".ldat" or ".sav" or ".bin";
    static string Safe(string root,string relative)
    {
        if(!Roots.Any(r=>relative.StartsWith(r+"\\",StringComparison.OrdinalIgnoreCase))||!Save(relative))
            throw new InvalidDataException(Locale.Pick("無效的存檔位置。","Invalid save location.","セーブ先が無効です。"));
        foreach(var component in relative.Split('\\'))Shield.Component(component);
        var full=Path.GetFullPath(Path.Combine(root,relative));
        if(!full.StartsWith(Path.GetFullPath(root).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(Locale.Pick("存檔位置超出保護範圍。","Save location outside the protected area.","セーブ先が保護範囲外です。"));
        Shield.NoLinks(full);
        return full;
    }
    internal static void CheckTarget(string path)
    {
        var target=Path.GetFullPath(path).TrimEnd('\\')+"\\";
        foreach(var dir in Roots.Select(x=>Path.Combine(Roaming,x)).Append(Vault))
        {
            string root=Path.GetFullPath(dir).TrimEnd('\\')+"\\";
            if(root.StartsWith(target,StringComparison.OrdinalIgnoreCase)||target.StartsWith(root,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(Locale.Pick("存檔保護：模組安裝位置與存檔或備份位置重疊。請重新設定模組資料夾。","The mod folder overlaps saves or backups. Choose a different folder.","MOD の場所がセーブまたはバックアップと重複しています。別の場所を選択してください。"));
        }
    }
    static IEnumerable<string> Walk(string folder)
    {
        Shield.NoLinks(folder);
        foreach(string f in Directory.EnumerateFiles(folder))
            if(Save(f))yield return Path.GetRelativePath(Roaming,f);
        foreach(string dir in Directory.EnumerateDirectories(folder))
            foreach(var path in Walk(dir))yield return path;
    }
    static Entry Read(string root,string key)
    {
        using var file=File.OpenRead(Safe(root,key));
        return new Entry(key,file.Length,Convert.ToHexString(SHA256.HashData(file)));
    }
    static string[] Versions()
    {
        Shield.NoLinks(Vault);
        Directory.CreateDirectory(Vault);
        return Directory.GetDirectories(Vault,"v-*").OrderByDescending(x=>x,StringComparer.Ordinal).ToArray();
    }
    static Entry[] Verify(string folder)
    {
        string manifest=Path.Combine(folder,"manifest.json");
        Shield.NoLinks(manifest);
        var files=JsonSerializer.Deserialize<Entry[]>(File.ReadAllBytes(manifest));
        if(files==null||files.Length==0||files.Any(x=>x==null||x.Size<=0||Read(folder,x.Relative)!=x))
            throw new InvalidDataException(Locale.Pick("備份內容驗證失敗。","Backup contents failed verification.","バックアップの内容を検証できませんでした。"));
        return files;
    }
    static Process Game()
    {
        foreach(var p in Process.GetProcessesByName("DivaMegaMix"))
        {
            try{if(!p.HasExited)return p;}catch(InvalidOperationException){}
            p.Dispose();
        }
        return null;
    }
    static void Idle()
    {
        if(Running)throw new InvalidDataException(Locale.Pick("請先關閉遊戲再安裝、備份或還原，避免在存檔寫入期間操作。","Close the game before installing, backing up or restoring to avoid interrupting writes.","書き込み中の操作を防ぐため、導入、バックアップ、復元の前にゲームを閉じてください。"));
    }
    internal static string Snapshot()
    {
        lock(Sync)
        {
            Idle();
            string last=Versions().FirstOrDefault();
            var prior=last==null?Array.Empty<Entry>():Verify(last);
            var keys=Roots.Select(x=>Path.Combine(Roaming,x)).Where(Directory.Exists).SelectMany(Walk)
                .OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
            var current=keys.Select(k=>Read(Roaming,k)).ToArray();
            var index=current.ToDictionary(x=>x.Relative,StringComparer.OrdinalIgnoreCase);
            foreach(var old in prior)
                if(!index.TryGetValue(old.Relative,out var item)||item.Size<old.Size*0.75)
                    throw new InvalidDataException(Locale.Pick("存檔消失或縮小超過 25%，已暫停操作。\n","Save missing or more than 25% smaller. Operation paused.\n","セーブが消失または 25% を超えて縮小したため一時停止しました。\n")+old.Relative+Locale.Pick("\n請在 Option → 存檔備份 核對歷史版本。","\nReview versions under Options → Save backups.","\nオプションのセーブバックアップで履歴を確認してください。"));
            if(current.Any(x=>x.Size==0))throw new InvalidDataException(Locale.Pick("發現空白存檔，請先檢查備份。","Empty save detected. Check your backups first.","空のセーブを検出しました。先にバックアップを確認してください。"));
            if(current.Length==0)return null;
            if(current.SequenceEqual(prior))return last;
            string id=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+"-"+Guid.NewGuid().ToString("N")[..8];
            var temp=Path.Combine(Vault,"pending-"+id);
            var final=Path.Combine(Vault,"v-"+id);
            Directory.CreateDirectory(temp);
            foreach(var file in current)
            {
                string dest=Safe(temp,file.Relative);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                File.Copy(Safe(Roaming,file.Relative),dest,false);
            }
            File.WriteAllBytes(Path.Combine(temp,"manifest.json"),JsonSerializer.SerializeToUtf8Bytes(current));
            Verify(temp);
            Idle();
            Directory.Move(temp,final);
            return final;
        }
    }
    internal static void Restore(string folder,Entry selected)
    {
        lock(Sync)
        {
            Idle();
            if(!Versions().Contains(folder)||!Verify(folder).Contains(selected))
                throw new InvalidDataException(Locale.Pick("備份驗證失敗，已取消還原。","Backup verification failed. Restore cancelled.","バックアップ検証失敗。復元を中止しました。"));
            string dest=Safe(Roaming,selected.Relative);
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            var temp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                File.Copy(Safe(folder,selected.Relative),temp,false);
                using(var file=File.OpenRead(temp))
                    if(Convert.ToHexString(SHA256.HashData(file))!=selected.Hash)
                        throw new InvalidDataException(Locale.Pick("備份內容已改變，取消還原。","Backup contents changed. Restore cancelled.","バックアップが変更されたため復元を中止しました。"));
                Idle();
                Shield.NoLinks(dest);
                if(File.Exists(dest))File.Replace(temp,dest,dest+".before-restore-"+Guid.NewGuid().ToString("N"));
                else File.Move(temp,dest);
                if(Read(Roaming,selected.Relative)!=selected)throw new InvalidDataException(Locale.Pick("還原後驗證失敗。","Verification failed after restore.","復元後の検証に失敗しました。"));
            }
            finally{File.Delete(temp);}
        }
    }

    internal static string Loss(IEnumerable<Entry> baseline)
    {
        foreach(var file in baseline)
        {
            var path=new FileInfo(Safe(Roaming,file.Relative));
            if(!path.Exists || path.Length<file.Size*0.75)return file.Relative;
        }
        return null;
    }
    internal static async Task Observe(string backup)
    {
        try
        {
            Process game=null;
            for(int i=0;i<120 && game==null;i++){await Task.Delay(1000);game=Game();}
            if(game==null){GuardDialog.Tell(Locale.Pick("兩分鐘內未偵測到遊戲程序，請確認遊戲是否成功啟動。","Game not detected within two minutes. Check that it started.","2 分以内にゲームを検出できませんでした。起動状態を確認してください。"));return;}
            using(game)
            {
                var t=Stopwatch.StartNew();
                var exit=game.WaitForExitAsync();
                var baseline=backup==null?Array.Empty<Entry>():await Task.Run(()=>Verify(backup));
                string previous=null;
                while(baseline.Length!=0 && await Task.WhenAny(exit,Task.Delay(5000))!=exit)
                {
                    var suspect=await Task.Run(()=>Loss(baseline));
                    if(suspect!=null && suspect==previous && !exit.IsCompleted)
                    {
                        GuardDialog.Tell(Locale.Pick("遊戲執行期間連續兩次發現存檔消失或明顯縮小。\n","A save was missing or much smaller in two consecutive checks during play.\n","プレイ中に 2 回連続してセーブの消失または大幅な縮小を検出しました。\n")+suspect+
                            Locale.Pick("\n請先停止遊玩，等遊戲正常結束後核對備份。程式不會強制關閉遊戲或自動覆蓋存檔。","\nStop playing and check backups after a normal exit. No forced exit or automatic restore will occur.","\nプレイを中断し、正常終了後にバックアップを確認してください。強制終了や自動復元はしません。"));
                        break;
                    }
                    previous=suspect;
                }
                await exit;
                await Task.Delay(4000);
                if(Running)return;
                var after=await Task.Run(Snapshot);
                if(after==null)GuardDialog.Tell(Locale.Pick("結束後仍找不到支援的存檔，無法確認是否成功儲存。","No supported saves after exit. Saving could not be confirmed.","終了後も対応セーブがなく、保存を確認できません。"));
                if(game.ExitCode!=0 || t.Elapsed.TotalSeconds<15)
                    GuardDialog.Tell(Locale.Pick("遊戲很快結束或回報異常退出。請檢查最近安裝的模組，並核對存檔。","Game exited early or abnormally. Check recent mods and saves.","早期終了または異常終了を検出しました。最近の MOD とセーブを確認してください。"));
            }
        }
        catch(Exception e){GuardDialog.Tell(Locale.Pick("遊戲執行或結束時的存檔檢查未通過，未覆寫舊備份。\n","Save check failed during play or exit. Previous backups were kept.\n","実行中または終了時の検査に失敗しました。既存のバックアップは保持しました。\n")+e.Message);}
    }

    internal static void Manage(Window owner)
    {
        try
        {
            var versions=Versions();
            var dialog=new Window{Owner=owner,Title="Safe Diva Mod Manager  ·  "+Locale.T("存檔備份"),Width=740,Height=425,MinWidth=490,MinHeight=320,
                Background=Brushes.White,FontSize=15,FontFamily=new FontFamily("Microsoft JhengHei UI"),WindowStartupLocation=WindowStartupLocation.CenterOwner};
            var body=new DockPanel{Margin=new Thickness(20)};
            dialog.Content=body;
            var note=new TextBlock{Text=Locale.T("選擇備份時間與檔案。還原前請關閉遊戲與 Steam，確認帳號和模組版本。還原只寫回原位置。"),TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DarkSlateGray,Margin=new Thickness(0,0,0,12)};
            DockPanel.SetDock(note,Dock.Top);body.Children.Add(note);
            var dates=new ComboBox{Style=null,Margin=new Thickness(0,0,0,12),ItemsSource=versions.Select(d=>Directory.GetCreationTime(d).ToString("yyyy-MM-dd HH:mm:ss")).ToList()};
            DockPanel.SetDock(dates,Dock.Top);body.Children.Add(dates);
            var buttons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
            DockPanel.SetDock(buttons,Dock.Bottom);body.Children.Add(buttons);
            var list=new ListBox{Style=null,DisplayMemberPath=nameof(Entry.Relative),Foreground=Brushes.Black,Background=Brushes.White};
            body.Children.Add(list);
            Button Add(string label,Action action)
            {
                var b=new Button{Content=label,Style=null,Padding=new Thickness(12,6,12,6),Margin=new Thickness(6,0,0,0)};
                b.Click+=(_,_)=>{try{action();}catch(Exception e){GuardDialog.Tell(Locale.Pick("操作未完成。\n","Operation incomplete.\n","操作が完了しませんでした。\n")+e.Message);}};
                buttons.Children.Add(b);return b;
            }
            Add(Locale.T("開啟備份資料夾"),()=>Process.Start(new ProcessStartInfo(Vault){UseShellExecute=true}));
            Add(Locale.T("立即備份"),()=>{
                var result=Snapshot();
                if(result==null){GuardDialog.Tell(Locale.Pick("找不到支援的存檔，沒有建立備份。","No supported saves found. No backup created.","対応セーブがないためバックアップは作成されませんでした。"));return;}
                GuardDialog.Tell(Locale.Pick("備份已核對完成。\n","Backup verified.\n","バックアップの検証が完了しました。\n")+result);dialog.Close();
            });
            var restore=Add(Locale.T("還原所選檔案"),()=>{
                if(list.SelectedItem is not Entry entry)return;
                if(MessageBox.Show(dialog,Locale.Pick("將還原以下檔案，現有內容會另存於原目錄。\n","Restore this file? Existing contents will be copied to the original folder.\n","次のファイルを復元します。既存の内容は元のフォルダーに別名で保存します。\n")+entry.Relative+
                    Locale.Pick("\n備份時間 ","\nBackup time "," \nバックアップ日時 ")+dates.SelectedItem+Locale.Pick("\n\n已確認遊戲與 Steam 都已關閉，並確定還原？","\n\nAre the game and Steam closed? Confirm restore?","\n\nゲームと Steam を閉じましたか？復元しますか？"),Locale.Pick("確認還原","Confirm restore","復元の確認"),MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                Restore(versions[dates.SelectedIndex],entry);
                GuardDialog.Tell(Locale.Pick("已還原並驗證所選檔案。","Selected file restored and verified.","選択したファイルを復元し検証しました。"));
            });
            restore.IsEnabled=false;
            list.SelectionChanged+=(_,_)=>restore.IsEnabled=list.SelectedItem!=null;
            dates.SelectionChanged+=(_,_)=>{
                list.ItemsSource=null;
                try{if(dates.SelectedIndex>=0)list.ItemsSource=Verify(versions[dates.SelectedIndex]);}
                catch(Exception e){GuardDialog.Tell(Locale.Pick("此版本無法驗證。\n","Cannot verify this version.\n","この世代を検証できません。\n")+e.Message);}
            };
            if(versions.Length>0)dates.SelectedIndex=0;
            else note.Text=Locale.T("尚未建立備份。可按「立即備份」檢查現有存檔。");
            dialog.ShowDialog();
        }
        catch(Exception e){GuardDialog.Tell(Locale.Pick("無法開啟備份。\n","Cannot open backup.\n","バックアップを開けません。\n")+e.Message);}
    }
}
