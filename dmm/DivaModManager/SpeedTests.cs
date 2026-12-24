#if MODE_TESTS
using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using DivaModManager.Common.Helpers;
using DivaModManager.Features.Extract;
using DivaModManager.Features.Download;
namespace DivaModManager;

internal static class SpeedTests
{
    internal sealed class Body(byte[] data,int start,int size,int delay,int chunk=65536):MemoryStream(data,start,size,false)
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> b,CancellationToken ct=default)
        {
            if(delay>0) await Task.Delay(delay,ct).ConfigureAwait(false);
            return Read(b.Span[..Math.Min(delay>0?chunk:16384,b.Length)]);
        }
        public override Task<int> ReadAsync(byte[] b,int i,int n,CancellationToken ct)=>ReadAsync(b.AsMemory(i,n),ct).AsTask();
    }
    internal sealed class Origin(int delay=0,string mode="ok"):HttpMessageHandler
    {
        internal byte[] data=new byte[16*1024*1024+7];
        internal int Requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct)
        {
            Interlocked.Increment(ref Requests);
            var range=req.Headers.Range?.Ranges.SingleOrDefault();
            if(mode=="ignore")range=null;
            if(mode=="slow" && range!=null && req.Headers.IfRange?.EntityTag?.Tag!="\"one\"") throw new Exception("If-Range missing");
            int a=(int)(range?.From??0),b=(int)(range?.To??data.Length-1);
            b=Math.Min(data.Length-1,b);
            var body=new Body(data,a,b-a+1-(mode=="short" || (mode=="shortParts" && a>0)?1:0),a==0 && (mode is "slow" or "changed" or "ignore" or "wrong" or "cancelParts" or "shortParts") && Requests==1 ? 40 : delay,mode=="paced"?65536:16384);
            var res=new HttpResponseMessage(range!=null?HttpStatusCode.PartialContent:HttpStatusCode.OK){RequestMessage=req,Content=new StreamContent(body)};
            if(mode!="notag")res.Headers.ETag=new EntityTagHeaderValue(mode=="changed"&&a>0?"\"two\"":"\"one\"");
            res.Headers.AcceptRanges.Add("bytes");
            res.Content.Headers.ContentLength=b-a+1;
            if(range!=null)res.Content.Headers.ContentRange=new ContentRangeHeaderValue(mode=="wrong"&&a>0?a-1:a,b,data.Length);
            return Task.FromResult(res);
        }
    }
    internal static async Task Run(string log)
    {
        void Line(string s)=>File.AppendAllText(log,s+"\n");
        foreach(var mode in new[]{"fast","paced","slow","ignore","changed","wrong","notag","cancel","cancelParts","short","shortParts","live"})
        {
            if(mode!="live" && Environment.GetCommandLineArgs().Contains("--only"))continue;
            if(mode=="live" && !Environment.GetCommandLineArgs().Contains("--lighting"))continue;
            var server=new Origin(mode is "paced" or "cancel" or "cancelParts"?4:0,mode);
            new Random(73).NextBytes(server.data);
            var live=mode=="live";
            using var mock=new HttpClient(server);var c=live?DivaModManager.Common.Helpers.HttpClientExtensions.Archives:mock;
            string url=live?"https://gamebanana.com/dl/883177":"https://controlled.invalid/test";
            if(live && Environment.GetCommandLineArgs().Contains("--fixed"))url="https://filecache47.gamebanana.com/mods/cubeslightingmod.rar";
            var p=Shield.NewDownload("lighting.rar");
            try
            {
                int count=0,parts=0;
                var t=Stopwatch.StartNew();
                var progress=new Progress<DownloadProgress>(v=>{count++;parts=v.Connections;if(live && (count%15==1||v.Percentage==1)) Line($"time {t.Elapsed.TotalSeconds:F2} {v.Display}");});
                using var cancel=new CancellationTokenSource();
                if(mode=="cancel") cancel.CancelAfter(45);
                if(mode=="cancelParts") cancel.CancelAfter(1700);
                try
                {
                using(var f=new FileStream(p,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,FileOptions.Asynchronous))
                    await c.DownloadAsync(url,f,"lighting.rar",progress,cancel.Token,live?9827796:0);
                }
                catch(OperationCanceledException) when ((mode is "cancel" or "cancelParts") && cancel.IsCancellationRequested) {Line("PASS "+mode);continue;}
                catch(EndOfStreamException) when (mode is "short" or "shortParts") {Line("PASS "+mode);continue;}
                if(mode is "short" or "cancel" or "cancelParts" or "shortParts") throw new Exception("Failed to stop "+mode);
                await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
                var secs=t.Elapsed.TotalSeconds;
                var size=new FileInfo(p).Length;
                using var file=File.OpenRead(p);
                var hash=Convert.ToHexString(SHA256.HashData(file));
                if((mode is "fast" or "paced") && server.Requests!=1)throw new Exception("Fast stream was split");
                if(mode=="slow" && server.Requests<=4) throw new Exception("No work shared");
                if((mode is "wrong" or "changed" or "ignore") && server.Requests<3) throw new Exception("Range not exercised");
                if((mode is "wrong" or "changed" or "ignore" or "notag") && parts!=1) throw new Exception("Unsafe range fallback");
                if(!live && hash!=Convert.ToHexString(SHA256.HashData(server.data)))throw new Exception("bytes differ");
                Line($"{mode} size={size} seconds={secs:F3} MB/s={size/1e6/secs:F2} updates={count} parts={parts} sim_requests={server.Requests} sha256={hash}");
                if(live)
                {
                    foreach(var row in DivaModManager.Common.Helpers.HttpClientExtensions.Metrics)Line(row);
                    if(hash!="E41A729DD4F5EB66CC5E420E87A5CBE0B6C3B5FF089294ED4B88402B26AC6284")throw new Exception("hash differs");
                    if(size!=9827796)throw new Exception("Unexpected size");
                    using var x=new Shield(p);x.Open(); t.Restart();
                    await Shield.Scan(p);Line("archive scan ms="+t.ElapsedMilliseconds);
                    t.Restart();await Task.Run(()=>x.Unpack());Line("extract ms="+t.ElapsedMilliseconds+" files="+x.Files.Count);
                    t.Restart();await Shield.Scan(x.Root);Line("file scan ms="+t.ElapsedMilliseconds);
                    t.Restart();x.Remember();x.ReleaseFiles();x.LockForInstall(x.Root);Line("verify ms="+t.ElapsedMilliseconds);
                }
            }
            finally{Shield.Remove(p);}
        }
        if(!Environment.GetCommandLineArgs().Contains("--only"))await new ArchiveTests().Run(log);
        Line("DONE");
    }
}
#endif


