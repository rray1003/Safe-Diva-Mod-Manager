#if MODE_TESTS
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using DivaModManager.Features.Download;
using DivaModManager.Common.Helpers;

namespace DivaModManager;
internal class ArchiveTests : HttpMessageHandler,IProgress<DownloadProgress>
{
    readonly byte[] data=new byte[34*1024*1024+71];
    readonly Uri origin=new("https://gamebanana.com/dl/12345");
    string mode,tag=Guid.NewGuid().ToString("N");
    int heads,requests,wires;
    long restored,received;
    bool switched;
    CancellationTokenSource stop;
    public void Report(DownloadProgress p)
    {
        if(p.Activity?.StartsWith("斷點續傳")==true) restored=p.DownloadedBytes;
        if(p.Activity?.StartsWith("已切換")==true)switched=true;
        received=p.DownloadedBytes;
        if(mode=="cancel"&&received>524288)stop.Cancel();
    }
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token)
    {
        bool head=req.Method==HttpMethod.Head;
        if(head)req.RequestUri=new Uri($"https://filecache{Interlocked.Increment(ref heads)}.gamebanana.com/test.rar");
        var range=req.Headers.Range?.Ranges.SingleOrDefault();
        int start=(int)(range?.From??0),end=(int)(range?.To??data.Length-1);
        if(!head && (range==null||req.Version!=HttpVersion.Version11||req.VersionPolicy!=HttpVersionPolicy.RequestVersionExact||
            req.Headers.IfRange?.EntityTag?.Tag!="\""+tag+"\""))throw new Exception("Invalid range");
        if(!head && Interlocked.Increment(ref requests)==1 && mode=="retry")throw new HttpRequestException("simulated disconnect");
        var body=new SpeedTests.Body(data,start,end-start+1,mode=="cancel"?8:mode=="retry"&&req.RequestUri.Host.StartsWith("filecache1")?2:0);
        var response=new HttpResponseMessage(head?HttpStatusCode.OK:HttpStatusCode.PartialContent)
            {RequestMessage=req,Content=new StreamContent(body)};
        response.Headers.ETag=new EntityTagHeaderValue("\""+(!head && mode=="changed"?"wrong":tag)+"\"");
        response.Content.Headers.ContentLength=end-start+1;
        if(!head)response.Content.Headers.ContentRange=new ContentRangeHeaderValue(start,end,data.Length);
        return Task.FromResult(response);
    }
    internal async Task Run(string log)
    {
        new Random(413).NextBytes(data);
        using var metadata=new HttpClient(this,false);
        foreach(var scenario in new[]{"cancel","resume","retry","changed"})
        {
            mode=scenario;switched=false;
            heads=requests=wires=0;restored=received=0;
            using var cts=new CancellationTokenSource();
            stop=cts;
            using var sink=new MemoryStream();
            var transfer=new ArchiveTransfer(metadata,origin,data.Length,"test.rar",this,cts,()=>{
                Interlocked.Increment(ref wires);return new HttpClient(this,false);
            });
            bool completed=false;
            try {completed=await transfer.Run(sink);}
            catch(OperationCanceledException) when(mode=="cancel"){}
            if(mode=="cancel")
            {
                if(received<=0||completed||wires!=4)throw new Exception("cancel test");
                var parts=Directory.GetFiles(Path.Combine(Global.downloadBaseLocation,"Partial"),"*.part",SearchOption.AllDirectories);
                var part=parts.First(x=>new FileInfo(x).Length>0);
                using var f=File.OpenWrite(part);f.WriteByte((byte)(data[0]^255));f.SetLength(1);
            }
            else if(mode=="changed")
            {
                if(completed||sink.Length!=0)throw new Exception("version test");
            }
            else if(!completed||!sink.ToArray().SequenceEqual(data)||mode=="resume"&&restored<=0||
                mode=="retry"&&(heads<2||wires<5||!switched))throw new Exception("failed "+mode+" "+heads+" "+wires+" "+switched);
            File.AppendAllText(log,$"PASS archive {mode} restored={restored} wires={wires} lookups={heads} switched={switched}\n");
        }
    }
}
#endif
