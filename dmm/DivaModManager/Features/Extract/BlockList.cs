using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DivaModManager.Models;

namespace DivaModManager.Features.Extract;

internal sealed record BlockEntry(string Key, string Name, bool Author)
{
    public string Label => $"{(Author ? Locale.T("作者") : Locale.T("模組"))}  ·  {Name}  ({Key})";
}

internal static class BlockList
{
#if MODE_TESTS
    internal static string Store = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid()+".json");
#else
    static readonly string Store = Path.Combine(Global.assemblyLocation, "SafeDiva-blocks.json");
#endif
    static string Name(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return Locale.Pick("未命名","Untitled","名称未設定");
        return new string(value.Where(c => !char.IsControl(c) &&
            char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format).Take(90).ToArray());
    }

    static (string Kind, long Id) Profile(Uri url)
    {
        if (url is not { IsAbsoluteUri:true } || !(url.Host is "gamebanana.com" or "www.gamebanana.com")) return default;
        var segments = url.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length != 2 || !long.TryParse(segments[1], out long id) || id <= 0) return default;
        return (segments[0].ToLowerInvariant(), id);
    }

    internal static List<BlockEntry> Entries(ExtractInfo info)
    {
        var entries = new List<BlockEntry>();
        void Banana(Uri link, string title, GameBananaMember member)
        {
            var (kind,id) = Profile(link);
            if (id > 0 && kind != "members") entries.Add(new($"GameBanana/{kind}/{id}",Name(title),false));
            var profile = Profile(member?.Profile);
            long author = member?.Id ?? 0;
            if (author <= 0 && profile.Kind == "members") author = profile.Id;
            if (author > 0) entries.Add(new($"GameBanana/members/{author}",Name(member.Name),true));
        }
        switch (info)
        {
            case GameBananaRecord r: Banana(r.Link,r.Title,r.Owner); break;
            case GameBananaAPIV4 a: Banana(a.Link,a.Title,a.Owner); break;
            case DivaModArchivePost p:
                if (p.ID > 0) entries.Add(new($"DivaModArchive/posts/{p.ID}",Name(p.Name),false));
                if (p.Authors != null)
                    foreach (var user in p.Authors.Where(x=>x?.ID > 0).DistinctBy(x=>x.ID))
                        entries.Add(new($"DivaModArchive/users/{user.ID}",Name(user.DisplayName ?? user.Name),true));
                break;
        }
        return entries;
    }

    // One-click installs may run in a separate process. Read the latest list inside the same lock as writes.
    internal static List<BlockEntry> Access(Action<List<BlockEntry>> edit = null)
    {
        using var mutex = new Mutex(false, @"Local\SafeDivaModManager.BlockList.v1");
        try { if (!mutex.WaitOne(2500)) throw new IOException(Locale.Pick("封鎖清單忙碌中，請稍後再試。","Blocklist busy. Try again later.","ブロック一覧は使用中です。後で再試行してください。")); }
        catch (AbandonedMutexException) { }
        try
        {
            List<BlockEntry> entries;
            try { entries = JsonSerializer.Deserialize<List<BlockEntry>>(File.ReadAllBytes(Store)); }
            catch (FileNotFoundException) { entries = new(); }
            if (entries == null || entries.Any(x => string.IsNullOrEmpty(x?.Key)))
                throw new InvalidDataException(Locale.Pick("封鎖清單資料不完整。","Incomplete blocklist data.","ブロック一覧のデータが不完全です。"));
            if (edit != null)
            {
                edit(entries);
                string temp = Store + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllBytes(temp,JsonSerializer.SerializeToUtf8Bytes(entries));
                    File.Move(temp,Store,true);
                }
                finally { File.Delete(temp); }
            }
            return entries;
        }
        finally { mutex.ReleaseMutex(); }
    }

    internal static bool Denied(ExtractInfo info, bool notify=true)
    {
        var entries = Entries(info);
        if (entries.Count == 0) return false;
        string message;
        try
        {
            var saved = Access();
            var match = entries.FirstOrDefault(e=>saved.Any(s=>s.Key == e.Key));
            if (match == null) return false;
            message = Locale.Pick("已依封鎖清單停止下載或安裝。\n","Blocklist stopped the download or installation.\n","ブロック一覧によりダウンロードまたは導入を中止しました。\n") + match.Label + Locale.Pick("\n\n可在「Option」的「封鎖清單」中解除。","\n\nUnblock in Options → Blocklist.","\n\nオプションのブロック一覧で解除できます。");
        }
        catch (Exception e) { message = Locale.Pick("無法讀取封鎖清單，已停止下載或安裝。\n","Cannot read blocklist. Download or installation stopped.\n","ブロック一覧を読み取れず、ダウンロードまたは導入を中止しました。\n")+e.Message; }
        if (notify) GuardDialog.Tell(message);
        return true;
    }

    internal static void Show(Window owner)
    {
        var window = new Window { Title="Safe Diva Mod Manager  ·  "+Locale.T("封鎖清單"),Owner=owner,
            Width=630,Height=390,MinWidth=400,MinHeight=250,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Background=Brushes.White,FontFamily=new FontFamily("Microsoft JhengHei UI"),FontSize=15 };
        var body = new DockPanel { Margin=new Thickness(22) };
        var heading = new TextBlock { Foreground=Brushes.DarkSlateGray,FontSize=19,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,16) };
        var list = new ListBox { DisplayMemberPath=nameof(BlockEntry.Label),SelectionMode=SelectionMode.Extended,Style=null,Foreground=Brushes.Black,Background=Brushes.White };
        var remove = new Button { Content=Locale.T("解除所選封鎖"),Style=null,IsEnabled=false,Padding=new Thickness(14,7,14,7),Margin=new Thickness(0,14,0,0),HorizontalAlignment=HorizontalAlignment.Right };
        DockPanel.SetDock(heading,Dock.Top);
        DockPanel.SetDock(remove,Dock.Bottom);
        body.Children.Add(heading); body.Children.Add(remove); body.Children.Add(list);
        window.Content=body;
        void Refresh(List<BlockEntry> rows)
        {
            heading.Text=rows.Count==0 ? Locale.T("尚未封鎖任何模組或作者") : Locale.Pick($"已封鎖 {rows.Count} 項",$"Blocked items ({rows.Count})",$"ブロック済み {rows.Count} 件");
            list.ItemsSource=rows;
        }
        list.SelectionChanged+=(_,_)=>remove.IsEnabled=list.SelectedItems.Count>0;
        remove.Click+=(_,_)=>{
            var keys=list.SelectedItems.Cast<BlockEntry>().Select(x=>x.Key).ToHashSet();
            try { Refresh(Access(rows=>rows.RemoveAll(x=>keys.Contains(x.Key)))); }
            catch(Exception e) { GuardDialog.Tell(Locale.Pick("無法解除封鎖。\n","Cannot unblock.\n","ブロックを解除できません。\n")+e.Message); }
        };
        try { Refresh(Access()); window.ShowDialog(); }
        catch(Exception e) { GuardDialog.Tell(Locale.Pick("無法開啟封鎖清單。\n","Cannot open the blocklist.\n","ブロック一覧を開けません。\n")+e.Message); }
    }
}
