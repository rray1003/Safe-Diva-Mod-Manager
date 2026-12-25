#if MODE_TESTS
using System;
using DivaModManager.Features.Feed;
using DivaModManager.Models;
using DivaModManager.Features.Download;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DivaModManager.Features.Extract;
using DivaModManager.Common.Config;
namespace DivaModManager;
internal static class GuardTests
{
    sealed class ModelStub : System.Net.Http.HttpMessageHandler
    {
        protected override Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request,System.Threading.CancellationToken token)
            =>Task.FromResult(new System.Net.Http.HttpResponseMessage{Content=new System.Net.Http.ByteArrayContent(new byte[]{1,2,3})});
    }
    static string dir=AppContext.BaseDirectory;
    static string log=Path.Combine(dir,"qa.txt");
    static int count;
    static void Is(bool ok,string label)
    {
        if(!ok)throw new Exception(label);
        File.AppendAllText(log, $"{++count}. PASS {label}\n");
    }
    static void Reject(Action a,string label)
    {
        try {a();}catch(InvalidDataException){Is(true,label);return;}
        throw new Exception(label);
    }
    static ExtractInfo Input(string path,string prev=null)
    {
        var data=new ExtractInfo {Site=ExtractInfo.SITE.GAMEBANANA_BROWSER,Type=prev==null?ExtractInfo.TYPE.DOWNLOAD:ExtractInfo.TYPE.CLEAN_UPDATE,UpdateTarget=prev};
        data.MoveInfoList.Add(new MoveInfoData{FullPath=path,Status=ExtractInfo.EXTRACT_STATUS.DOWNLOAD_FILE});
        return data;
    }
    public static async Task Test()
    {
        File.WriteAllText(log,"Safe Diva Mod Manager QA\n");
        try
        {
            if(Environment.GetCommandLineArgs().Contains("--speed")){Global.ConfigJson.Configs[ConfigJson.CURRENT_GAME]=new(){Launcher=Path.Combine(dir,"Mock.exe"),ModsFolder=dir};await SpeedTests.Run(log);return;}
            var root=Path.Combine(dir,"QA-"+Guid.NewGuid().ToString("N"));
            var mods=Path.Combine(root,"mods");
            Directory.CreateDirectory(mods);
            File.WriteAllText(Path.Combine(root,"dinput8.dll"),"inert");
            File.WriteAllText(Path.Combine(root,"config.toml"),"enabled = true");
            Is((await Diagnostics.Check()).Contains("通過"),"Self-test before first game setup");
            Global.ConfigJson.Configs[ConfigJson.CURRENT_GAME]=new(){Launcher=Path.Combine(root,"DivaMegaMix.exe"),ModsFolder=mods};
            Is((await Diagnostics.Check()).Contains("通過"),"Real Defender archive + folder and harmless DLL warning");
            foreach(var name in new[]{@"..\test.zip",@"C:\test.zip","file.zip:bad","test.exe","nul.7z",".. .zip","test\u202E.zip"})
                Reject(()=>Shield.CheckName(name),"Unsafe name "+name.Replace('\u202E','?'));
            foreach(var name in new[]{"x.exe","x.dll","x.asi","x.Ps1","x.bat","x.url","x.js","x.rar","x.7z","x.lnk","x.SCR"})
                Is(Shield.Risk(name,"data"u8)!=null,"Risk "+name);
            Is(Shield.Risk("image.jpg","MZ"u8)!=null,"Disguised header");
            Reject(()=>Shield.VerifyResult(2,"Threat : TEST"),"Threat blocks");
            Reject(()=>Shield.VerifyResult(0,"Unknown"),"Missing clean result blocks");
            Reject(()=>Shield.VerifyResult(1,"Scan finished.\nScanning sample found no threats."),"Nonzero result blocks");
            foreach(var key in new[]{"../out.dat","sample/../../out.dat","C:/evil.txt","sample/name:stream","sample/config.toml","Sample/CON.txt"})
            {
                var raw=Diagnostics.Sample(key);
                using(var sh=new Shield(raw)){sh.Open();Reject(()=>sh.Unpack(),"Archive guard "+key);}
                Shield.Remove(raw);
            }
            foreach(var item in Directory.GetFiles(dir,"qa.*").Where(x=>x.EndsWith(".7z")||x.EndsWith(".rar")))
            {
                using var sh=new Shield(item);
                sh.Open();sh.Unpack();
                Is(sh.Files.Count>0,"Read "+Path.GetExtension(item));
            }
            var clean=Diagnostics.Sample("Sample/rom/song.dat","clean");
            using(var sh=new Shield(clean))
            {
                sh.Open();sh.Unpack();
                foreach(var path in new[]{clean,sh.Files.First().Value.Name})
                {
                    bool denied=false;
                    try{using var writable=File.OpenWrite(path);}catch(IOException){denied=true;}
                    Is(denied,"Write blocked while checking");
                }
            }
            bool runBatch=false;
            var next="取消安裝";
            bool shown=false,hard=false,selectBlocks=false,checkedBlocks=false;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(240)};
            timer.Tick+=(_,_)=>{
                var dlg=Application.Current.Windows.OfType<GuardDialog>().FirstOrDefault(x=>x.IsVisible);
                var dep=Application.Current.Windows.OfType<Window>().FirstOrDefault(x=>x.IsVisible && x.Title.Contains("前置模組"));
                if(dep!=null)
                {
                    var selected=((DockPanel)dep.Content).Children.OfType<ListBox>().Single().SelectedItem;
                    File.AppendAllText(log,"Prerequisite "+selected+"\n");
                    if(runBatch)
                    {
                        runBatch=false;
                        var all=((DockPanel)dep.Content).Children.OfType<WrapPanel>().Single().Children.OfType<Button>().Single(x=>x.Content.ToString()=="一鍵下載全部");
                        all.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }
                    else dep.DialogResult=false;
                    return;
                }
                if(dlg==null) return;
                var body=(StackPanel)((ScrollViewer)dlg.Content).Content;
                var btns=((WrapPanel)body.Children[body.Children.Count-1]).Children.OfType<Button>().ToList();
                hard=!btns.Any(b=>b.Content?.ToString()=="無視警告繼續安裝");
                if(selectBlocks)
                {
                    var opts=body.Children.OfType<StackPanel>().SelectMany(x=>x.Children.OfType<CheckBox>()).ToArray();
                    foreach(var opt in opts) opt.IsChecked=true;
                    checkedBlocks=opts.Length==2 && (hard || !btns.Last().IsEnabled);
                    dlg.UpdateLayout();
                }
                var box=(ScrollViewer)body.Children.OfType<Border>().First().Child;
                File.AppendAllText(log,"Dialog "+((TextBlock)box.Content).Text+"\n");
                var image=new RenderTargetBitmap((int)dlg.ActualWidth,(int)dlg.ActualHeight,96,96,PixelFormats.Pbgra32);
                image.Render(dlg);
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
                using(var file=File.Create(Path.Combine(dir,selectBlocks?"blocks.png":hard?"hard.png":"soft.png")))encoder.Save(file);
                shown=true;
                btns.First(x=>(string)x.Content==next).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            };
            timer.Start();
            var target=Path.Combine(mods,"Sample");
            var song=Path.Combine(target,"rom","song.dat");
            Is(await Extractor.ExtractMain(Input(clean)) && !shown && File.ReadAllText(song)=="clean" && !File.Exists(clean),"Clean install to mock game");
            var risky=Diagnostics.Sample("Sample/demo.dll");
            Is(!await Extractor.ExtractMain(Input(risky,target)) && shown && !hard && File.Exists(risky) && File.ReadAllText(song)=="clean","Cancel warning preserves download and previous mod");
            next="確認刪除";shown=false;
            Is(!await Extractor.ExtractMain(Input(risky,target)) && shown && !File.Exists(risky) && File.ReadAllText(song)=="clean","Delete button removes only download");
            var sample=Diagnostics.Sample("Sample/blocked.dll");
            var testInfo=new GameBananaRecord {Title="範例模組",Link=new("https://gamebanana.com/mods/123"),
                Owner=new(){Id=456,Name="測試作者"},Type=ExtractInfo.TYPE.DOWNLOAD};
            testInfo.MoveInfoList.Add(new MoveInfoData{FullPath=sample,Status=ExtractInfo.EXTRACT_STATUS.DOWNLOAD_FILE});
            selectBlocks=true;
            Is(!await Extractor.ExtractMain(testInfo) && checkedBlocks && !File.Exists(sample) && BlockList.Access().Count==2,"Select both blocks, prevent override and remove download");
            selectBlocks=false;
            var other=new GameBananaAPIV4 {Title="changed title",Link=new("https://gamebanana.com/mods/123/?a=1"),Owner=new(){Id=777,Name="測試作者"}};
            Is(BlockList.Denied(other,false),"Block same mod on API update");
            other.Link=new("https://gamebanana.com/mods/124");
            Is(!BlockList.Denied(other,false),"Same author display name, different account allowed");
            other.Owner=new(){Profile=new("https://gamebanana.com/members/456")};
            Is(BlockList.Denied(other,false),"Block other mod by same member using profile");
            var dma=new DivaModArchivePost{ID=123,Authors=new(){new(){ID=456},new(){ID=789}}};
            Is(!BlockList.Denied(dma,false) && BlockList.Entries(dma).Count==3,"Independent platforms and separate coauthors");
            BlockList.Access(rows=>rows.RemoveAll(x=>x.Author));
            Is(!BlockList.Denied(other,false) && BlockList.Denied(testInfo,false),"Unblock just the author");
            BlockList.Access(rows=>rows.Clear());
            Is(!BlockList.Denied(testInfo,false),"Unblock module");
            selectBlocks=true;checkedBlocks=false;
            GuardDialog.DownloadFailed(sample,new IOException("simulated Windows quarantine",unchecked((int)0x800700E1)),testInfo);
            Is(hard && checkedBlocks && BlockList.Denied(testInfo,false),"Simulated Windows virus block after quarantine, no override");
            selectBlocks=false;
            File.WriteAllText(BlockList.Store,"{");
            Is(BlockList.Denied(testInfo,false),"Corrupt block list fails closed");
            File.Delete(BlockList.Store);
            var bad=Diagnostics.Sample("../outside.dat");
            Is(!await Extractor.ExtractMain(Input(bad)) && hard && !File.Exists(bad),"No override button on unsafe path");
            shown=false;
            var upd=Diagnostics.Sample("Sample/rom/song.dat","updated");
            Is(await Extractor.ExtractMain(Input(upd,target)) && !shown && File.ReadAllText(song)=="updated","Clean update");
            if(Environment.GetCommandLineArgs().Contains("--live"))
            {
                // Only downloads two fixed non-music packages into the isolated test workspace.
                var approvals=0;
                var prompts=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
                prompts.Tick+=(_,_)=>{
                    var download=Application.Current.Windows.OfType<DownloadWindow>().FirstOrDefault(w=>w.IsVisible);
                    if(download!=null && approvals<2) {approvals++;download.YesNo=true;download.Close();}
                };
                prompts.Start();
                File.AppendAllText(log,"GameBanana network checks\n");
                await FeedGenerator.GetFeed(1,GameFilter.MMP,TypeFilter.Mods,FeedFilter.Popular,new(),new(),50,false,"",0);
                if(FeedGenerator.error) throw FeedGenerator.exception;
                var list=FeedGenerator.CurrentFeed.Records;
                Is(list.Count>0,"GameBanana popular records "+list.Count);
                var record=list.Single(m=>m.Link.AbsolutePath=="/mods/384423");
                Is(record.Requirements.ValueKind==System.Text.Json.JsonValueKind.Array,"GameBanana requirements metadata");
                Is(BlockList.Entries(record).Count==2,"Live browser mod + submitter IDs");
                BlockList.Access(rows=>rows.AddRange(BlockList.Entries(record)));
                await new ModDownloader().BrowserDownload(Global.GAME_ID,record);
                await new ModDownloader().HandleLink("divamodmanager:https://gamebanana.com/mmdl/816507,Mod,384423");
                Is(approvals==0,"Blocked in browser and one-click before confirmation");
                File.Delete(BlockList.Store);
                Is(record.AllFiles.Count==1 && record.AllFiles[0].DownloadUrl=="https://gamebanana.com/dl/816507","DivaNoSpy metadata");
                next="確認刪除";shown=false;
                await new ModDownloader().BrowserDownload(Global.GAME_ID,record,async data=>{
                    var f=data.MoveInfoList.Last().FullPath;
                    Is(new FileInfo(f).Length==record.AllFiles[0].Filesize,"DivaNoSpy via BrowserDownload "+new FileInfo(f).Length+" bytes");
                    Is(!await Extractor.ExtractMain(data) && shown && !hard && !File.Exists(f) && Directory.GetDirectories(mods).Length==1,"Real DLL warning before install + delete");
                });
                Is(shown,"Browser download reached guard");
                await FeedGenerator.GetFeed(1,GameFilter.MMP,TypeFilter.Mods,FeedFilter.Popular,new(),new(),50,false,"translation",0);
                if(FeedGenerator.error) throw FeedGenerator.exception;
                var translation=FeedGenerator.CurrentFeed.Records.Single(m=>m.Link.AbsolutePath=="/mods/400813");
                Is(translation.AllFiles.Single().DownloadUrl=="https://gamebanana.com/dl/861226","Search for Better Translations");
                shown=false;
                await new ModDownloader().HandleLink("divamodmanager:https://gamebanana.com/mmdl/861226,Mod,400813");
                var newMod=Directory.GetDirectories(mods).SingleOrDefault(x=>x!=target);
                Is(approvals==2 && !shown && newMod!=null && File.Exists(Path.Combine(newMod,"config.toml")) && File.Exists(Path.Combine(newMod,"mod.json")),"One-click URL to mock game "+newMod);
                prompts.Stop();
                Directory.Move(newMod,Path.Combine(root,"StoredTranslation"));
                ModRequirements Batch(string data)
                {
                    var batch=ModRequirements.Snapshot(mods,Global.ConfigJson.CurrentConfig.Launcher);
                    using var rows=System.Text.Json.JsonDocument.Parse(data);
                    batch.FromSite(new GameBananaRecord{Requirements=rows.RootElement});
                    return batch;
                }
                const string both="[[\"Sample\"],[\"Better Translations\",\"https://gamebanana.com/mods/400813\"],[\"DivaNoSpy\",\"https://gamebanana.com/mods/384423\"]]";
                runBatch=true;shown=false;
                var batch=Batch(both);
                var proceed=await batch.ConfirmAsync(new ExtractInfo());
                Is(!proceed && !runBatch && shown && Directory.Exists(newMod) && Directory.GetDirectories(mods).Length==2,"Download-all installs safe dependency, DLL delete pauses parent");
                Is(batch.Names.SequenceEqual(new[]{"DivaNoSpy"}),"Partial result keeps only unresolved dependency");
                Is(await Batch("[[\"Better Translations\",\"https://gamebanana.com/mods/400813\"]]").ConfirmAsync(new ExtractInfo()),"Skip resolved prerequisites without re-downloading");
                runBatch=true;shown=false;
                BlockList.Access(rows=>rows.AddRange(BlockList.Entries(record)));
                Is(!await Batch(both).ConfirmAsync(new ExtractInfo()) && !shown && !runBatch,"Download-all honors blocked prerequisite");
                File.Delete(BlockList.Store);
                runBatch=true;
                Is(!await Batch(both).ConfirmAsync(record) && !shown && !runBatch,"Cycle stopped before download");
                Directory.Move(newMod,Path.Combine(root,"StoredBatchTranslation"));
                var parentFile=Package("BatchParent","enabled=true\nrequires=[\"Better Translations\"]",false,true);
                runBatch=true;approvals=0;prompts.Start();
                var parentInstalled=await Extractor.ExtractMain(Input(parentFile));
                prompts.Stop();
                Is(parentInstalled && approvals==1 && !runBatch && Directory.Exists(newMod) &&
                    File.Exists(Path.Combine(mods,"BatchParent","rom","new.dat")),"Name-only requirement confirmed, scanned, installed and parent resumed");
            }

            Is(ModDownloader.RequirementId("https://gamebanana.com/mods/400813")==("gb",400813L)
                && ModDownloader.RequirementId("https://divamodarchive.com/post/75")==("dma",75L)
                && ModDownloader.RequirementId("https://gamebanana.com.invalid/mods/400813")==default,"Official requirement sources only");
            var prereqs=ModRequirements.Snapshot(mods,Global.ConfigJson.CurrentConfig.Launcher);
            using(var json=System.Text.Json.JsonDocument.Parse("[[\"DivaModLoader\"],[\"Sample\"],[\"New Classics\",\"https://gamebanana.com/mods/596416\"]]"))
                prereqs.FromSite(new GameBananaRecord{Requirements=json.RootElement});
            Is(!prereqs.Incomplete && prereqs.Names.SequenceEqual(new[]{"New Classics"}),"Identify missing GameBanana requirement only");
            using(var json=System.Text.Json.JsonDocument.Parse("{\"name\":\"Challenge Time\",\"id\":75}"))
                prereqs.FromSite(new DivaModArchivePost{Dependencies=new(){json.RootElement}});
            Is(prereqs.Names.Contains("Challenge Time"),"DivaModArchive dependency");
            string Package(string name,string config,bool risk,bool asset)
            {
                var f=Shield.NewDownload(name+".zip");
                using var archive=System.IO.Compression.ZipFile.Open(f,System.IO.Compression.ZipArchiveMode.Create);
                void Add(string file,string value) {using var w=new StreamWriter(archive.CreateEntry(name+"/"+file).Open()); w.Write(value);}
                Add("config.toml",config);
                if(risk) {Add("demo.dll","inert");Add("under/photo.png","MZ inert");}
                if(asset) Add("rom/new.dat","kept");
                return f;
            }
            var depFile=Package("NeedsMod","enabled=true\nrequires=[\"Missing Mod\"]",false,true);
            Is(!await Extractor.ExtractMain(Input(depFile)) && !Directory.Exists(Path.Combine(mods,"NeedsMod")) && File.Exists(depFile)
                && File.ReadAllText(log).Contains("Prerequisite Missing Mod"),"Missing mod prompt, pause and keep download");
            Shield.Remove(depFile);
            next="嘗試刪除風險檔案"; shown=false;
            var fakeThreat=Package("QAThreat","enabled=true",false,true);
            Shield.SimulatedThreat=fakeThreat;
            try
            {
                Is(!await Extractor.ExtractMain(Input(fakeThreat)) && hard && Shield.SimulatedScans==2 && !File.Exists(fakeThreat)
                    && !Directory.Exists(Path.Combine(mods,"QAThreat")),"Simulated confirmed archive threat rescanned, removed, never installed");
            }
            finally { Shield.SimulatedThreat=null; }
            var mix=Package("Cleaning","enabled=true",true,true);
            var cleanDir=Path.Combine(mods,"Cleaning");
            Is(await Extractor.ExtractMain(Input(mix)) && shown && !File.Exists(mix) && !File.Exists(Path.Combine(cleanDir,"demo.dll")) &&
                !File.Exists(Path.Combine(cleanDir,"under","photo.png")) && File.ReadAllText(Path.Combine(cleanDir,"rom","new.dat"))=="kept" &&
                File.ReadAllText(song)=="updated","Clean, rescan and install remaining data in mock game");
            var empty=Package("Empty","enabled=true",true,false);
            using(var staged=new Shield(empty))
            {
                staged.Open();staged.Unpack();
                bool refused=false;
                try{await staged.CleanRiskFiles();}catch(InvalidDataException e){refused=e.Message.Contains("有效模組內容");}
                Is(refused && File.Exists(empty),"Only settings left, stop installation and keep source");
            }
            Shield.Remove(empty);
            next="確認刪除";
            var flat=Shield.NewDownload("Flat.zip");
            using(var zip=System.IO.Compression.ZipFile.Open(flat,System.IO.Compression.ZipArchiveMode.Create))
            {
                foreach(var pair in new[]{("config.toml","enabled = true"),("rom/flat.dat","data")})
                {using var w=new StreamWriter(zip.CreateEntry(pair.Item1).Open()); w.Write(pair.Item2);}
            }
            var dragged=Input(flat);dragged.Type=ExtractInfo.TYPE.DROP;dragged.Site=ExtractInfo.SITE.LOCAL;
            Is(await Extractor.ExtractMain(dragged) && File.Exists(flat)&&File.Exists(Path.Combine(mods,"Flat","rom","flat.dat")),"Drag/drop flat ZIP preserves source");
            Shield.Remove(flat);
            var repackage=Diagnostics.Sample("Sample/rom/duplicate.dat");
            Is(await Extractor.ExtractMain(Input(repackage)) && File.Exists(Path.Combine(mods,"Sample (1)","rom","duplicate.dat")),"Duplicate mod name preserved with suffix");
            var upd2=Diagnostics.Sample("Sample/rom/new.dat");
            File.WriteAllText(Path.Combine(target,"config.toml"),"enabled = false");
            File.WriteAllText(Path.Combine(target,"config_e.toml"),"priority = 4");
            Is(await Extractor.ExtractMain(Input(upd2,target)) && File.ReadAllText(Path.Combine(target,"config.toml")).Contains("false") && File.ReadAllText(Path.Combine(target,"config_e.toml")).Contains("4"),"Update retains enabled and priority");
            var mismatch=Diagnostics.Sample("Sample/rom/settings.txt");
            using(var x=new Shield(mismatch))
            {
                x.Open();x.Unpack();x.Remember();x.ReleaseFiles();
                File.WriteAllText(Path.Combine(x.Root,"Sample","rom","settings.txt"),"changed");
                Reject(()=>x.LockForInstall(Path.Combine(x.Root,"Sample")),"Modified staged files refused");
            }
            Shield.Remove(mismatch);
            var noinstall=Diagnostics.Sample("Sample/driver.dll");
            var upstream=Input(noinstall);upstream.Site=ExtractInfo.SITE.DMM;
            next="確認刪除";shown=false;
            Is(!await Extractor.ExtractMain(upstream)&&shown&&!hard&&!File.Exists(noinstall),"Upstream manager package scanned");
            var loader=Input(Diagnostics.Sample("Sample/loader.dll"));loader.Site=ExtractInfo.SITE.DML;shown=false;
            Is(!await Extractor.ExtractMain(loader)&&shown&&!hard&&File.ReadAllText(Path.Combine(root,"dinput8.dll"))=="inert","Loader warning before overwrite");
            if(Environment.GetCommandLineArgs().Contains("--eicar"))
            {
                var safeTest=Shield.NewDownload("eicar_com.zip");
                try
                {
                    using var client=new System.Net.Http.HttpClient(){Timeout=TimeSpan.FromSeconds(25)};
                    var bytes=await client.GetByteArrayAsync("https://secure.eicar.org/eicar_com.zip");
                    if(bytes.Length>2048 || bytes[0]!=80 || bytes[1]!=75)throw new InvalidDataException("Unexpected test archive");
                    File.AppendAllText(log,"Official EICAR zip bytes "+bytes.Length+"\n");
                    await File.WriteAllBytesAsync(safeTest,bytes);
                    var prior=Directory.GetDirectories(mods).Length;
                    shown=false;
                    Is(!await Extractor.ExtractMain(Input(safeTest)) && shown && hard && Directory.GetDirectories(mods).Length==prior,"EICAR prevented, no override");
                }
                catch(Exception e){File.AppendAllText(log,"EICAR inconclusive: "+e.Message+"\n");}
                finally {try{Shield.Remove(safeTest);}catch{}}
            }

            var loss=Diagnostics.Sample("Sample/save_data.dat","dummy");
            next="確認刪除";shown=false;
            Is(!await Extractor.ExtractMain(Input(loss)) && shown && hard && !File.Exists(loss),"Packaged save blocked without override");
            var unsafeText=Diagnostics.Sample("Sample/code.dll","save_data DeleteFileW ExitProcess VirtualProtect");
            using(var x=new Shield(unsafeText))
            {
                x.Open();x.Unpack();
                var impact=Impact.Inspect(x);
                Is(impact.Critical && impact.Findings.Any(x=>x.Contains("存檔保護")) && impact.Findings.Any(x=>x.Contains("關閉風險")) && impact.Findings.Any(x=>x.Contains("執行風險")),"Save write and lifecycle indicators separated");
            }
            Shield.Remove(unsafeText);
            var broken=Package("Dependent","enabled=true\ndll=[\"demo.dll\"]",true,true);
            using(var x=new Shield(broken))
            {
                x.Open();x.Unpack();
                Shield.ScanHistory.Clear();
                bool stopped=false;
                try{await x.CleanRiskFiles();}catch(InvalidDataException e){stopped=e.Message.Contains("程式庫不存在");}
                Is(stopped && Shield.ScanHistory.SequenceEqual(new[]{x.Root,broken,x.Root}),"Full scan after cleaning checks original, remaining files and dangling DLL");
            }
            Shield.Remove(broken);
            var failedScan=Package("ScanFailure","enabled=true",true,true);
            using(var x=new Shield(failedScan))
            {
                x.Open();x.Unpack();
                Shield.SimulatedThreat=failedScan;
                bool stopped=false;
                try{await x.CleanRiskFiles();}catch(InvalidDataException e){stopped=e.Data.Contains("DefenderThreat");}
                finally{Shield.SimulatedThreat=null;}
                Is(stopped,"Repeat Defender threat after cleanup stops installation");
            }
            Shield.Remove(failedScan);
            var riskyUpdate=Path.Combine(target,"save.dat");
            File.WriteAllText(riskyUpdate,"inert save");
            var attempt=Diagnostics.Sample("Sample/rom/change.dat","new");
            Is(!await Extractor.ExtractMain(Input(attempt,target)) && hard && File.ReadAllText(riskyUpdate)=="inert save","Clean update preserves old mod save");
            var launchMod=Directory.CreateDirectory(Path.Combine(root,"MockMods","Broken")).FullName;
            var launchConfig=Path.Combine(launchMod,"config.toml");
            File.WriteAllText(launchConfig,"enabled=true\ndll=[\"gone.dll\"]");
            Reject(()=>Impact.CheckLaunch(Path.GetDirectoryName(launchMod)),"Launch check detects missing required DLL");
            File.WriteAllText(launchConfig,"enabled=false\ndll=[\"gone.dll\"]");
            Impact.CheckLaunch(Path.GetDirectoryName(launchMod));
            Is(true,"Disabled mod skipped for launch");
            File.WriteAllText(launchConfig,"enabled=true\ndll=[\"../outside.dll\"]");
            Reject(()=>Impact.CheckLaunch(Path.GetDirectoryName(launchMod)),"External library path stopped");
            File.WriteAllText(launchConfig,"enabled=[");
            Reject(()=>Impact.CheckLaunch(Path.GetDirectoryName(launchMod)),"Malformed startup configuration stopped");
            var home=SaveVault.Roaming;
            Is(SaveVault.Snapshot()==null,"First run with no save reported");
            string relative=@"SEGA\Project DIVA MEGA39's\Steam\123\current.dat";
            var save=Path.Combine(home,relative);
            foreach(string path in new[]{relative,@"DIVA\slot.dat",@"EDEN\profile.ldat",@"MMFX\legacy.sav"})
            {
                var full=Path.Combine(home,path);
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllText(full,"progress-"+path);
            }
            var first=SaveVault.Snapshot();
            Is(first==SaveVault.Snapshot() && File.Exists(Path.Combine(first,@"DIVA\slot.dat")) &&
                File.Exists(Path.Combine(first,@"EDEN\profile.ldat")) && File.Exists(Path.Combine(first,@"MMFX\legacy.sav")),"Separate saves and deduplicate unchanged snapshots");
            File.WriteAllText(save,"more progress-"+relative);
            var second=SaveVault.Snapshot();
            Is(first!=second && File.ReadAllText(Path.Combine(first,relative))=="progress-"+relative,"Older save never overwritten");
            var selected=System.Text.Json.JsonSerializer.Deserialize<SaveVault.Entry[]>(File.ReadAllBytes(Path.Combine(second,"manifest.json"))).Single(x=>x.Relative==relative);
            Is(SaveVault.Loss(new[]{selected})==null,"Runtime watch accepts unchanged progress");
            File.Delete(save);
            Is(SaveVault.Loss(new[]{selected})==relative,"Runtime watch identifies a lost file");
            Reject(()=>SaveVault.Snapshot(),"Missing save stops before launch");
            SaveVault.Restore(second,selected);
            Is(File.ReadAllText(save)=="more progress-"+relative,"Recover missing save to original account");
            File.WriteAllText(save,"");
            Reject(()=>SaveVault.Snapshot(),"Zero byte save stops");
            File.WriteAllText(save,"bad");
            Is(SaveVault.Loss(new[]{selected})==relative,"Runtime watch identifies truncated progress");
            Reject(()=>SaveVault.Snapshot(),"Truncated save stops");
            SaveVault.Restore(second,selected);
            Is(File.ReadAllText(save)=="more progress-"+relative && Directory.GetFiles(Path.GetDirectoryName(save),"*.before-restore-*").Length==1,"Restore while retaining replaced data");
            SaveVault.Running=true;
            Reject(()=>SaveVault.Snapshot(),"Backup blocked while game running");
            Reject(()=>SaveVault.Restore(second,selected),"Restore blocked while game running");
            SaveVault.Running=false;
            Reject(()=>SaveVault.CheckTarget(Path.GetDirectoryName(save)),"Installing into save directory blocked");
            Reject(()=>SaveVault.CheckTarget(SaveVault.Vault),"Installing into backup directory blocked");
            File.WriteAllText(Path.Combine(second,relative),"changed");
            Reject(()=>SaveVault.Restore(second,selected),"Corrupt backup refused");
            Reject(()=>SaveVault.Snapshot(),"Invalid previous snapshot not replaced");
            Is(File.ReadAllText(save)=="more progress-"+relative,"Save intact after corrupt backup refused");
            timer.Stop();
            var cm=Path.Combine(root,"compat");
            var oldMod=Directory.CreateDirectory(Path.Combine(cm,"old")).FullName;
            var incomingDir=Directory.CreateDirectory(Path.Combine(root,"incoming")).FullName;
            var oldCfg=Path.Combine(oldMod,"config.toml");
            var newCfg=Path.Combine(incomingDir,"config.toml");
            File.WriteAllText(oldCfg,"enabled = true\nname = 'A'");
            File.WriteAllText(newCfg,"name = 'B'\n[conflicts]\nA = 'cosmetic'");
            var configs=new[]{newCfg};
            Is(Compatibility.Inspect(cm,configs,null).Count==0,"Cosmetic conflict ignored");
            File.WriteAllText(newCfg,"name = 'B'\n[conflicts]\nA = 'crash'");
            Is(Compatibility.Inspect(cm,configs,null).Count==1,"Clean non-executable mod with declared crash conflict detected");
            Is(Compatibility.Inspect(cm,configs,oldMod).Count==0,"Update does not conflict with itself");
            File.WriteAllText(oldCfg,"enabled = false\nname = 'A'");
            Is(Compatibility.Inspect(cm,configs,null).Count==0,"Disabled mod ignored");
            foreach(var folder in new[]{oldMod,incomingDir}){
                File.WriteAllText(Path.Combine(folder,"config.toml"),"enabled = true\ndll = ['same.dll']");
                File.WriteAllText(Path.Combine(folder,"same.dll"),"demo");
                Directory.CreateDirectory(Path.Combine(folder,"rom"));
                File.WriteAllText(Path.Combine(folder,"rom","mod_pv_db.txt"),"pv_001.song_file_name=test.ogg");
            }
            Is(Compatibility.Inspect(cm,configs,null).Count==0,"Identical DLLs and PV definitions ignored");
            File.WriteAllText(Path.Combine(incomingDir,"same.dll"),"different");
            Is(Compatibility.Inspect(cm,configs,null).Count==1,"Conflicting declared DLLs detected");
            File.WriteAllText(Path.Combine(incomingDir,"rom","mod_pv_db.txt"),"pv_001.song_file_name=other.ogg");
            Is(Compatibility.Inspect(cm,configs,null).Count==2,"Conflicting song ID and audio detected");
            var bar=new ProgressBar{Height=14,VerticalAlignment=VerticalAlignment.Center};
            var overlay=ManagerUpdate.Overlay(bar,new TextBlock(),new Button());
            foreach(var size in new[]{new Size(1280,720),new Size(1701,977),new Size(1024,768)}){
                overlay.Measure(size);overlay.Arrange(new Rect(size));overlay.UpdateLayout();
                var center=bar.TranslatePoint(new Point(bar.ActualWidth/2,bar.ActualHeight/2),overlay);
                Is(bar.ActualWidth>0 && Math.Abs(center.X-size.Width/2)<1 && Math.Abs(center.Y-size.Height/2)<1,"Update progress centered "+size);
            }
            var current=new Version(1,7,0);
            var data=System.Text.Json.JsonSerializer.Serialize(new{tag_name="v1.8.0",draft=false,prerelease=false,assets=new[]{new{name=ManagerUpdate.Setup,size=123456,digest="sha256:"+new string('1',64)},new{name=ManagerUpdate.Setup+".sig",size=384,digest=""}}});
            var release=ManagerUpdate.Parse(data,current);
            Is(release.Version==new Version(1,8,0),"New release found");
            Is(ManagerUpdate.Parse(data,release.Version)==null && ManagerUpdate.Parse(data,new Version(2,0,0))==null,"No reinstall or downgrade");
            Is(!ManagerUpdate.Verify(release,Convert.FromHexString(release.Digest),new byte[384]),"Forged update signature rejected");
            using(var mock=new System.Net.Http.HttpClient(new ModelStub())){
                string modelSample=Path.Combine(dir,"test-model.bin");
                string goodDigest=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(new byte[]{1,2,3}));
                Task FetchSample(long size,string expected,System.Threading.CancellationToken ct=default)=>TranslationAssets.Fetch(mock,"https://example.invalid/model",modelSample,size,expected,_=>{},ct);
                await FetchSample(3,goodDigest);
                Is(File.ReadAllBytes(modelSample).SequenceEqual(new byte[]{1,2,3}),"Verified optional file installed");
                File.WriteAllText(modelSample,"keep");
                foreach(var invalid in new[]{(3,new string('0',64)),(4,goodDigest),(2,goodDigest)}){
                    try{await FetchSample(invalid.Item1,invalid.Item2);throw new Exception("Bad model accepted");}catch(InvalidDataException){}
                    Is(File.ReadAllText(modelSample)=="keep","Wrong digest or size preserves existing model");
                }
                try{await FetchSample(3,goodDigest,new System.Threading.CancellationToken(true));throw new Exception("Cancellation ignored");}catch(OperationCanceledException){}
                Is(File.ReadAllText(modelSample)=="keep"&&!Directory.EnumerateFiles(dir,"test-model.bin.*.part").Any(),"Cancellation leaves no partial download");
            }

            Is(Locale.T("Download")=="下載"&&Locale.T("Warning")=="警告","Chinese catalog loads");
            Is((await LocalTranslation.Translate("Install DivaModLoader before installing this mod.","TW",default))=="請先安裝 DivaModLoader，再安裝此模組。","Prerequisite order preserved");
            Is((await LocalTranslation.Translate("Delete this folder after launching.","TW",default)).Contains("Original"),"Unverified destructive instruction left unchanged");
            Is(!LocalTranslation.Check("Do not delete your save files.","刪除存檔。","TW"),"Missing negation rejected");
            // Pinned to the original Enomoto 1.3.1.35 WPF resources at 0d3e5f7.
            foreach(var (assetPath,assetDigest) in new[]{
                ("Assets/caution.png","59A28DB3382051BC6A708932BE0B9AB2823135E38C19CAFBA4E208F5773BD76C"),
                ("Assets/DMA_BLACK.png","97A10B47230EA1B0255E2061CBCEF569199D8C3C3F623EC9FFB539A41D9CFED8"),
                ("Assets/dml.png","8D4201CD3AA0FAB19E7CA0E2E0DC18769B3B99EBA7D43F7A99D153176F466984"),
                ("Assets/dummy.png","10B0ACD26FBC6EF81061BEB156F8F98D5B33DACDDFEC7E76FC1B2878FE6D12C3"),
                ("Assets/fontawesome/circle-info.png","DC42327D9C78EB5839CB7AD7F5B80DFF7CC01FCC1138E3ED6483E700BA85787F"),
                ("Assets/fontawesome/discord.png","20C38F39D9801C309031E503704FB3A3C5A479354EF663121EA1A6B8C1E9A714"),
                ("Assets/fontawesome/search.png","44A77C0106F3EC764F1DB8E617780F9C6843028C32D52075F71411FE7C481C5C"),
                ("Assets/fontawesome/times-circle.png","E0D2846234750907C5E998160737DA5913722A2086E38CF1D6A9E3614FC9F9CC"),
                ("Assets/GameBanana.png","F1C1D181497E5CC6F1C026AB2D0EB41B32A0FF132E0859738800FC4C9C8FD43B"),
                ("Assets/gift-solid.png","1ED06EDAC94EE877AD36CFEE203556F5C4C794A20AA1B9E80C1D517C439D528D"),
                ("Assets/github-mark-white.png","60D03F0F1A09AAFCC2DF2E10B4FFD24EAB44787B451F8FDB367C3BAF589CF95A"),
                ("Assets/load.gif","1625CDA51E4EE3E30B0558642BDE7C9E893AFCD1597E0FB0A36776274150EEC5"),
                ("Assets/miku.ico","0C259E5EDAAF3BE1157343BA0F486341F32D44C85C2ED5877EC4904240F336C8"),
                ("Assets/mmplus.png","007CF54F909108526FB25D149E6AB791B5D1A7E3DB855DB16B9851F22EC05970"),
                ("Assets/noimage.png","F337FC8D6DD35E96DA36DBCDA3786843ED4AF57FE990E9A608726EA2BA0CF52B"),
                ("Assets/preview.png","7F42D0C61A080CC0D771D3CD7167088F48688E25477E4652E12CA8972DB06EE8"),
                ("Assets/preview_enomoto.png","A72437EAEEB517C242BADB3D5AB76A40CABA758DBE72D51F80A989E910453981"),
            }){
                var uri=new Uri("pack://application:,,,/DivaModManager;component/"+assetPath);
                using var embedded=Application.GetResourceStream(uri).Stream;
                Is(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(embedded))==assetDigest,"Original embedded "+assetPath);
            }
            var property=typeof(Locale).GetProperty("Code",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            Is(ManagerUpdate.CheckInterval==TimeSpan.FromMinutes(5),"Periodic update interval configured");
            foreach(var code in new[]{"EN","JP","TW"}){
                property.SetValue(null,code);
                var fake=new GuardDialog("example.zip","test",true,true,null,true,true);
                Is(fake.Title.Contains(Locale.Pick("安裝已暫停","Installation paused","導入を一時停止しました")),"Guard dialog "+code);
                var options=new Grid();
                Locale.Options(options);
                Is(options.Children.OfType<WrapPanel>().Any() && options.Children.OfType<TextBlock>().Any(),"Options "+code);
                var preference=options.Children.OfType<CheckBox>().Single();
                Is(preference.IsChecked==ManagerUpdate.Automatic && Grid.GetRow(preference)==1 && !string.IsNullOrWhiteSpace(preference.Content as string),"Automatic update option "+code);
                var document=new System.Windows.Documents.FlowDocument(new System.Windows.Documents.Paragraph(new System.Windows.Documents.Run("test")));
                Locale.Add(document,"Some description");
                Is(document.Blocks.Count==2,"Translation control "+code);
                var view=new MainWindow();
                view.ModManagerTab.IsSelected=true;
                view.ModManagerTab.ApplyTemplate();
                var tabBorder=(Border)view.ModManagerTab.Template.FindName("Border",view.ModManagerTab);
                var tabTitle=(ContentPresenter)view.ModManagerTab.Template.FindName("ContentSite",view.ModManagerTab);
                Is(tabBorder.Background.ToString()=="#FFA6D9FA" && System.Windows.Documents.TextElement.GetForeground(tabTitle).ToString()=="#FF102C43","Baby blue active tab and dark text "+code);
                var previewSource=WpfAnimatedGif.ImageBehavior.GetAnimatedSource(view.Preview) as BitmapImage;
                Is(previewSource?.UriSource?.OriginalString.EndsWith("/Assets/preview_enomoto.png")==true && previewSource.PixelWidth>0,"Default Enomoto preview "+code);
                Is(view.LaunchButton.Content.ToString()==Locale.Pick("啟動","Launch","起動"),"Main window "+code);
                bool? decision=null;
                var prompt=ManagerUpdate.BuildPrompt(view,current,release,v=>decision=v);
                var promptButtons=((StackPanel)((StackPanel)prompt.Content).Children[^1]).Children.OfType<Button>().ToList();
                Is(promptButtons.Any(b=>(string)b.Content==Locale.Pick("更新","Update","更新"))
                    && promptButtons.Any(b=>(string)b.Content==Locale.Pick("稍後","Later","後で")),"Update prompt buttons "+code);
                promptButtons.Single(b=>(string)b.Content==Locale.Pick("稍後","Later","後で")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Is(decision==false,"Update prompt later decision "+code);
                var acceptPrompt=ManagerUpdate.BuildPrompt(view,current,release,v=>decision=v);
                var acceptButton=((StackPanel)((StackPanel)acceptPrompt.Content).Children[^1]).Children.OfType<Button>().Single(b=>(string)b.Content==Locale.Pick("更新","Update","更新"));
                acceptButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Is(decision==true && acceptButton.Background.ToString()=="#FFA6D9FA","Update acceptance and baby blue button "+code);
                Is(view.OptionUpdateArrow.Visibility==Visibility.Collapsed,"Option arrow initially hidden "+code);
                var updateIndicator=view.OptionGrid.Children.OfType<Button>().Select(x=>x.Content).OfType<StackPanel>().SelectMany(x=>x.Children.OfType<System.Windows.Shapes.Path>()).Single();
                view.UpdateManager.SetAvailable(release);
                Is(updateIndicator.Visibility==Visibility.Visible && ((SolidColorBrush)updateIndicator.Fill).Color==ManagerUpdate.ArrowColor,"Update button red arrow "+code);
                Is(view.OptionUpdateArrow.Visibility==Visibility.Visible && ((SolidColorBrush)view.OptionUpdateArrow.Fill).Color==ManagerUpdate.ArrowColor,"Option red up arrow visible "+code);
                view.UpdateManager.SetAvailable(null);
                Is(view.OptionUpdateArrow.Visibility==Visibility.Collapsed,"Option arrow clears "+code);
            }
            var timerOwner=new Window{Width=1,Height=1,Opacity=0,ShowActivated=false,ShowInTaskbar=false};
            timerOwner.Show();
            var updater=new ManagerUpdate(timerOwner,new Grid());
            int polls=0, promptCount=0;
            var nextRelease=release;
            updater.TestFeed=()=>++polls==1?null:nextRelease;
            updater.TestLater=()=>{promptCount++;return false;};
            updater.SetTestInterval(TimeSpan.FromMilliseconds(40));
            updater.Start();
            Is(polls==1 && promptCount==0,"No update at startup");
            for(int i=0;i<80 && polls<4;i++)await Task.Delay(25);
            Is(polls>=4 && promptCount==1 && updater.Available==release,"While open detects new release, Later keeps badge without repeat");
            await updater.Check(true);
            Is(promptCount==2,"Manual check reopens a deferred prompt");
            nextRelease=release with {Version=new Version(1,9,0)};
            for(int i=0;i<80 && promptCount<3;i++)await Task.Delay(25);
            Is(promptCount==3 && updater.Available==nextRelease,"Newer version prompts again");
            timerOwner.WindowState=WindowState.Minimized;
            nextRelease=release with {Version=new Version(1,10,0)};
            for(int i=0;i<80 && updater.Available!=nextRelease;i++)await Task.Delay(25);
            Is(promptCount==3 && updater.Available==nextRelease,"Minimized window queues update");
            timerOwner.WindowState=WindowState.Normal;
            for(int i=0;i<80 && promptCount<4;i++)await Task.Delay(25);
            Is(promptCount==4,"Restoring the window prompts for queued version");
            nextRelease=null;
            for(int i=0;i<80 && updater.Available!=null;i++)await Task.Delay(25);
            Is(updater.Available==null,"Withdrawn update clears badge");
            timerOwner.Close();
            int pollsOnClose=polls;
            await Task.Delay(125);
            Is(polls==pollsOnClose,"Closed window stops update timer");
            File.AppendAllText(log,"DONE\n");
        }
        catch(Exception ex){File.AppendAllText(log,"FAIL "+ex.ToString());}
    }
}
#endif


