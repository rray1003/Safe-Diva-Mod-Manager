using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Documents;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace DivaModManager;

public sealed class LabelConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>value is string s ? Locale.T(s) : value;
    public object ConvertBack(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>throw new NotSupportedException();
}

public sealed class WordExtension : MarkupExtension
{
    public WordExtension(string index){Index=int.Parse(index);}
    public int Index {get;}
    public override object ProvideValue(IServiceProvider provider)=>Locale.Row(Index);
}

internal static class Locale
{
    static readonly string Pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SafeDivaModManager","language.txt");
    static readonly string[][] Rows;
    static readonly Dictionary<string,int> Lookup=new(StringComparer.Ordinal);
    internal static string Code {get;private set;}="TW";
    internal static bool Auto {get;private set;}=true;
    static Locale()
    {
        using var reader=new StreamReader(typeof(Locale).Assembly.GetManifestResourceStream("DivaModManager.Resources.UI.tsv"));
        Rows=reader.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(l=>l.TrimEnd('\r').Split('\t').Select(v=>v.Replace("\\n","\n")).ToArray()).ToArray();
        for(int i=0;i<Rows.Length;i++){
            Lookup.TryAdd(Rows[i][0],i);
            Lookup.TryAdd(Rows[i][1],i);
        }
#if !MODE_TESTS
        try{
            var a=File.ReadAllLines(Pref);
            if(a.Length>=2 && a[0] is "EN" or "TW" or "JP"){Code=a[0];Auto=a[1]!="0";}
        }catch(IOException){}catch(UnauthorizedAccessException){}
#endif
    }
    internal static string Pick(string tw,string en,string jp)=>Code=="TW"?tw:Code=="JP"?jp:en;
    internal static string Row(int id)=>Rows[id][Code=="TW"?1:Code=="JP"?2:0];
    internal static string T(string text)
    {
        if(string.IsNullOrEmpty(text))return text;
        if(Lookup.TryGetValue(text.Replace("\r\n","\n"),out int i))return Row(i);
        return text;
    }
    internal static void Options(Grid grid)
    {
        var row=new WrapPanel{Margin=new Thickness(10,4,0,0)};
        Grid.SetRow(row,2);Grid.SetColumnSpan(row,4);grid.Children.Add(row);
        var label=new TextBlock{Text="語言 / Language / 言語",VerticalAlignment=VerticalAlignment.Center,Foreground=Brushes.White,FontSize=16};
        var combo=new ComboBox{Width=155,Height=32,Margin=new Thickness(16,0,20,0),Style=null,ItemsSource=new[]{"繁體中文","English","日本語"},SelectedIndex=Code=="TW"?0:Code=="EN"?1:2};
        var auto=new CheckBox{Style=null,Content=Pick("自動翻譯模組說明（離線）","Auto-translate mod details offline","MOD 説明の自動翻訳（オフライン）"),Foreground=Brushes.White,IsChecked=Auto,VerticalAlignment=VerticalAlignment.Center,FontSize=16};
        var updates=new CheckBox{Style=null,Content=Pick("自動檢查並提示更新","Auto-check and prompt for updates","更新を自動確認して通知"),Foreground=Brushes.White,IsChecked=ManagerUpdate.Automatic,Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center,FontSize=16};
        updates.Click+=(_,_)=>{
            try{ManagerUpdate.Automatic=updates.IsChecked==true;}
            catch(Exception e){updates.IsChecked=ManagerUpdate.Automatic;MessageBox.Show(e.Message);}
        };
        row.Children.Add(label);row.Children.Add(combo);row.Children.Add(auto);Grid.SetRow(updates,1);Grid.SetColumn(updates,2);Grid.SetColumnSpan(updates,2);grid.Children.Add(updates);
        var note=new TextBlock{Foreground=Brushes.LightGray,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(10,4,10,0),FontSize=15,Text=Pick("切換語言後請重新啟動。機器翻譯可能有誤，安裝與存檔操作請核對原文。","Restart to apply a language change. Check the original before installing or changing saves.","言語の変更は再起動後に反映されます。導入やセーブ操作の前には原文を確認してください。")};
        Grid.SetRow(note,3);Grid.SetColumnSpan(note,4);grid.Children.Add(note);
        void Save(){
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(Pref));
                string next=new[]{"TW","EN","JP"}[combo.SelectedIndex];
                File.WriteAllLines(Pref+".new",new[]{next,auto.IsChecked==true?"1":"0"});
                File.Move(Pref+".new",Pref,true);
                Auto=auto.IsChecked==true;
                note.Text=next!=Code?"已儲存，請重新啟動。 / Saved. Please restart. / 保存しました。再起動してください。":Pick("已儲存，下次開啟說明時生效。","Saved. Reopen the description.","保存しました。説明を開き直してください。");
            }catch(Exception e){note.Text=e.Message;}
        }
        combo.SelectionChanged+=(_,_)=>Save();auto.Click+=(_,_)=>Save();
    }

    internal static void Add(FlowDocument doc,string text)
    {
        if(string.IsNullOrWhiteSpace(text))return;
        var box=new BlockUIContainer(Panel(text)){Margin=new Thickness(0,4,0,8)};
        if(doc.Blocks.FirstBlock is Block first)doc.Blocks.InsertBefore(first,box);
        else doc.Blocks.Add(box);
    }
    internal static StackPanel Panel(string text)
    {
        var panel=new StackPanel{Background=new SolidColorBrush(Color.FromRgb(26,45,63)),Margin=new Thickness(2)};
        var button=new Button{Style=null,Background=new SolidColorBrush(Color.FromRgb(166,217,250)),Foreground=new SolidColorBrush(Color.FromRgb(16,44,67)),BorderThickness=new Thickness(0),Padding=new Thickness(9,6,9,6),HorizontalContentAlignment=HorizontalAlignment.Left,FontSize=14};
        var detail=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Brushes.White,Margin=new Thickness(9),FontSize=15,Visibility=Visibility.Collapsed};
        panel.Children.Add(button);panel.Children.Add(detail);
        var start=Pick("顯示譯文 · 繁中","Show English translation","日本語訳を表示");
        button.Content=start;
        CancellationTokenSource pending=null;
        bool requested=Auto && TranslationAssets.Available;
        bool repair=false;
        async Task<bool> Prepare(CancellationTokenSource job){
            bool consent=repair||!TranslationAssets.Available;
            if(consent && MessageBox.Show(Window.GetWindow(panel),Pick(
                "下載離線翻譯模型和運算元件嗎？首次最多約 1.87 GB，來自 Hugging Face 與 NuGet。取消仍可閱讀原文。",
                "Download offline translation files from Hugging Face and NuGet (up to 1.87 GB)? You can still read the original without them.",
                "Hugging Face と NuGet から翻訳用ファイル（最大約 1.87 GB）を取得しますか？取得しなくても原文を読めます。"),
                "Qwen3-1.7B",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return false;
            var progress=new Progress<string>(v=>{if(pending==job)button.Content=v+Pick(" · 按此取消"," · Cancel"," · キャンセル");});
            try{await Task.Run(()=>TranslationAssets.Prepare(consent,progress,job.Token),job.Token);}
            catch(InvalidDataException){repair=true;throw;}
            repair=false;
            return true;
        }
        async void Run(){
            if(pending!=null||!requested)return;
            var job=pending=new CancellationTokenSource(TimeSpan.FromHours(8));
            button.Content=Pick("離線翻譯中… 按此取消","Translating offline… Cancel","オフライン翻訳中… キャンセル");
            try{
                await Task.Delay(450,job.Token);
                if(!await Prepare(job)){button.Content=start;return;}
                job.Token.ThrowIfCancellationRequested();
                job.CancelAfter(TimeSpan.FromMinutes(3));
                button.Content=Pick("離線翻譯中… 按此取消","Translating offline… Cancel","オフライン翻訳中… キャンセル");
                string result=await Task.Run(()=>LocalTranslation.Translate(text,Code,job.Token),job.Token);
                if(pending!=job)return;
                job.Token.ThrowIfCancellationRequested();
                detail.Text=result;
                detail.Visibility=Visibility.Visible;
                button.Content=Pick("機器翻譯，請核對下方原文 · 收合","Machine translation · Check original below · Hide","機械翻訳・下の原文を確認・閉じる");
            }catch(Exception){
                if(pending==job)button.Content=Pick("無法完成翻譯，保留原文 · 重試","Original shown · Retry translation","原文を表示中・再試行");
            }finally{if(pending==job){pending=null;requested=false;}job.Dispose();}
        }
        panel.Loaded+=(_,_)=>Run();
        panel.Unloaded+=(_,_)=>{pending?.Cancel();pending=null;};
        button.Click+=(_,_)=>{
            if(pending!=null||detail.IsVisible){
                requested=false;pending?.Cancel();pending=null;detail.Visibility=Visibility.Collapsed;button.Content=start;
            }else{requested=true;Run();}
        };
        return panel;
    }
}
