using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text;
using DivaModManager.Features.Download;
using DivaModManager.Features.Extract;

namespace DivaModManager.Common.Helpers;

internal sealed class ArchiveTransfer
{
    const long Block=8388608;
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly object sync=new();
    readonly Uri origin;
    readonly HttpClient metadata;
    readonly long size;
    readonly IProgress<DownloadProgress> progress;
    readonly string name;
    readonly CancellationTokenSource stop;
    readonly Func<HttpClient> factory;
    Uri node;
    EntityTagHeaderValue tag;
    long received,last,lastTime,resumed,nextLookup;
    int changes,retries;
    string folder;

    internal ArchiveTransfer(HttpClient client,Uri origin,long size,string name,IProgress<DownloadProgress> progress,
        CancellationTokenSource stop,Func<HttpClient> factory=null)
    {
        this.origin=origin;this.size=size;this.name=name;this.progress=progress;
        this.stop=stop;metadata=client;this.factory=factory??NewConnection;
    }
    static HttpClient NewConnection()=>new(new SocketsHttpHandler {
        MaxConnectionsPerServer=1,UseCookies=false,AllowAutoRedirect=false,
        ConnectTimeout=TimeSpan.FromSeconds(12)
    }) {Timeout=TimeSpan.FromSeconds(20),DefaultRequestHeaders={UserAgent={new ProductInfoHeaderValue("SafeDivaModManager","1.6")}}};

    internal sealed class NoRanges:Exception {}
    static bool Official(Uri u)=>u!=null && u.Scheme=="https" && u.IsDefaultPort &&
        u.Host.EndsWith(".gamebanana.com",StringComparison.OrdinalIgnoreCase) && u.UserInfo.Length==0;

    async Task<Uri> Resolve(bool first)
    {
        using var cts=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        cts.CancelAfter(8000);
        try
        {
            using var req=new HttpRequestMessage(HttpMethod.Head,origin);
            using var res=await metadata.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,cts.Token).ConfigureAwait(false);
            if((int)res.StatusCode is 429 or 403)res.EnsureSuccessStatusCode();
            var u=res.RequestMessage.RequestUri;
            var et=res.Headers.ETag;
            if(!Official(u)||res.StatusCode!=HttpStatusCode.OK||res.Content.Headers.ContentLength!=size||
               et==null||et.IsWeak||et.Tag=="*"||res.Content.Headers.ContentEncoding.Any())return null;
            if(first)tag=et;
            return tag.Equals(et) ? u : null;
        }
        catch(OperationCanceledException) when(!stop.IsCancellationRequested){return null;}
        catch(HttpRequestException ex) when(ex.StatusCode is not (HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)){return null;}
    }
    void Report(long bytes,string activity=null,bool final=false)
    {
        lock(sync)
        {
            received+=bytes;
            long time=clock.ElapsedMilliseconds;
            if(time-lastTime<250 && activity==null && !final)return;
            double speed=final?(received-resumed)/1000d/Math.Max(1,time):(received-last)/1000d/Math.Max(1,time-lastTime);
            if(time-lastTime>=250){lastTime=time;last=received;}
            var summary=final?Locale.Pick($"下載完成  {node.Host}  ·  續傳 {resumed/1e6:F1} MB  ·  重連 {retries} 次  ·  切換 {changes} 次  ·  平均 {speed:F2} MB/s",$"Complete  {node.Host} · Resumed {resumed/1e6:F1} MB · Retries {retries} · Switches {changes} · Avg {speed:F2} MB/s",$"完了  {node.Host} · 再開 {resumed/1e6:F1} MB · 再接続 {retries} 回 · 切替 {changes} 回 · 平均 {speed:F2} MB/s"):null;
            progress?.Report(new DownloadProgress(final?1:Math.Min(.9999f,(float)received/size),received,size,name)
                {Speed=speed,Connections=4,Summary=summary,Activity=activity,CanResume=true});
        }
    }
    // Only follow the platform's own download redirect. A different host is tried on one
    // slow lane and promoted only after validated payload has arrived faster there.
    async Task<Uri> Reconnect(Uri old)
    {
        bool probe=false;
        lock(sync)
        {
            retries++;
            if(old.Host!=node.Host)return node;
            if(clock.ElapsedMilliseconds>=nextLookup)
            {
                nextLookup=clock.ElapsedMilliseconds+30000;
                probe=true;
            }
        }
        if(probe)
        {
            var candidate=await Resolve(false).ConfigureAwait(false);
            if(candidate!=null && candidate.Host!=old.Host)
            {
                Report(0,Locale.Pick("測試官方節點 ","Testing official mirror ","公式ミラーを確認中 ")+candidate.Host);
                return candidate;
            }
        }
        lock(sync)return node;
    }

    internal async Task<bool> Run(Stream target)
    {
        if(size>Shield.Limit)throw new IOException(Locale.Pick("下載磁碟空間不足。","Insufficient space for download.","ダウンロード用の空き容量が不足しています。"));
        node=await Resolve(true).ConfigureAwait(false);
        if(node==null)return false;
        var token=stop.Token;
        var key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{origin.AbsoluteUri}|{size}|{tag}")));
        folder=Path.Combine(Global.downloadBaseLocation,"Partial",key);
        Shield.NoLinks(folder);
        Directory.CreateDirectory(folder);
        Shield.NoLinks(folder);
        var guard=Path.Combine(folder,"active");
        Shield.NoLinks(guard);
        using var gate=File.Open(guard,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        int count=checked((int)((size-1)/Block+1));
        var offsets=new long[count];
        string PathFor(int i)=>Path.Combine(folder,i+".part");
        long Length(int i)=>Math.Min(Block,size-i*Block);
        for(int i=0;i<count;i++)
        {
            token.ThrowIfCancellationRequested();
            var part=PathFor(i);
            Shield.NoLinks(part);Shield.NoLinks(part+".sha");
            if(!File.Exists(part))continue;
            using var file=File.OpenRead(part);
            if(file.Length<=Length(i)&&File.Exists(part+".sha")&&new FileInfo(part+".sha").Length==64 &&
                File.ReadAllText(part+".sha")==Convert.ToHexString(await SHA256.HashDataAsync(file,token).ConfigureAwait(false)))
                resumed+=offsets[i]=file.Length;
        }
        if(size-resumed>Shield.Limit-size)throw new IOException(Locale.Pick("續傳與組合檔案需要更多磁碟空間。","More free space needed to resume and merge.","再開と結合のための空き容量が不足しています。"));
        last=received=resumed;
        Report(0,(resumed>0?Locale.Pick("斷點續傳 ","Resuming ","再開中 "):Locale.Pick("四線下載 ","Four connections ","4 接続 "))+node.Host);
        int next=-1;
        async Task Lane()
        {
            HttpClient wire=null;
            Uri endpoint=node;
            double reference=0;
            int failures=0,slowCount=0;
            try
            {
                while(true)
                {
                    int i=Interlocked.Increment(ref next);
                    if(i>=count)break;
                    if(offsets[i]==Length(i))continue;
                    string path=PathFor(i);
                    Shield.NoLinks(path);
                    if(offsets[i]==0 && File.Exists(path))File.Delete(path);
                    using var file=new FileStream(path,offsets[i]>0?FileMode.Open:FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,65536,FileOptions.Asynchronous);
                    file.Position=offsets[i];
                    var buffer=new byte[131072];
                    try
                    {
                        while(file.Position<Length(i))
                        {
                            token.ThrowIfCancellationRequested();
                            wire??=factory();
                            long start=i*Block+file.Position,end=i*Block+Length(i)-1;
                            using var request=new HttpRequestMessage(HttpMethod.Get,endpoint)
                            {Version=HttpVersion.Version11,VersionPolicy=HttpVersionPolicy.RequestVersionExact};
                            request.Headers.Range=new RangeHeaderValue(start,end);
                            request.Headers.IfRange=new RangeConditionHeaderValue(tag);
                            bool sluggish=false;
                            using var idle=CancellationTokenSource.CreateLinkedTokenSource(token);
                            try
                            {
                                using var result=await wire.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);
                                if((int)result.StatusCode is 403 or 429)result.EnsureSuccessStatusCode();
                                var h=result.Content.Headers;
                                var r=h.ContentRange;
                                if(result.StatusCode!=HttpStatusCode.PartialContent || result.RequestMessage.RequestUri!=endpoint ||
                                   !tag.Equals(result.Headers.ETag)||r?.Unit!="bytes"||r.From!=start||r.To!=end||r.Length!=size||
                                   h.ContentLength!=end-start+1||h.ContentEncoding.Any())throw new NoRanges();
                                using var input=await result.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                                long baseline=file.Position;
                                var sample=Stopwatch.StartNew();
                                while(file.Position<Length(i))
                                {
                                    idle.CancelAfter(15000);
                                    int n=await input.ReadAsync(buffer.AsMemory(0,(int)Math.Min(buffer.Length,Length(i)-file.Position)),idle.Token).ConfigureAwait(false);
                                    if(n==0)throw new HttpRequestException(Locale.Pick("下載中斷","Download interrupted","ダウンロード中断"));
                                    await file.WriteAsync(buffer.AsMemory(0,n),token).ConfigureAwait(false);
                                    failures=0;
                                    Report(n);
                                    if(sample.ElapsedMilliseconds<3000 && file.Position!=Length(i))continue;
                                    double rate=(file.Position-baseline)/Math.Max(.001,sample.Elapsed.TotalSeconds);
                                    lock(sync)
                                    {
                                        if(reference>0 && endpoint.Host!=node.Host)
                                        {
                                            if(rate>reference*1.25)
                                            {
                                                node=endpoint;changes++;
                                                Report(0,Locale.Pick("已切換 ","Switched to ","切り替えました ")+node.Host);
                                            }
                                            else { endpoint=node;sluggish=true; }
                                            reference=0;
                                        }
                                        if(endpoint.Host!=node.Host && rate<262144){endpoint=node;sluggish=true;}
                                    }
                                    if(sluggish)break;
                                    if(sample.Elapsed.TotalSeconds>=Math.Min(60,12+slowCount*8) && rate<196608)
                                    {
                                        reference=rate;sluggish=true;slowCount++;break;
                                    }
                                    if(rate>=196608){slowCount=0;baseline=file.Position;sample.Restart();}
                                }
                                if(!sluggish)continue;
                            }
                            catch(Exception ex) when(!token.IsCancellationRequested && (ex is OperationCanceledException ||
                                ex is HttpIOException || ex is HttpRequestException {StatusCode:null}))
                            {
                                reference=1; // No useful throughput on a failed request.
                                if(++failures>4)throw new IOException(Locale.Pick("下載多次中斷，請稍後重新選取同一檔案續傳。","Repeated interruptions. Choose the same file later to resume.","中断が続いています。後で同じファイルを選んで再開してください。"),ex);
                                await Task.Delay(failures*700,token).ConfigureAwait(false);
                            }
                            wire.Dispose();wire=null;
                            var previous=endpoint;
                            endpoint=await Reconnect(previous).ConfigureAwait(false);
                            if(endpoint.Host==previous.Host)reference=0;
                            Report(0,Locale.Pick("重新連線 ","Reconnecting ","再接続中 ")+endpoint.Host);
                        }
                    }
                    finally
                    {
                        await file.FlushAsync().ConfigureAwait(false);
                        file.Position=0;
                        var digest=Convert.ToHexString(await SHA256.HashDataAsync(file).ConfigureAwait(false));
                        Shield.NoLinks(path+".sha");
                        File.Delete(path+".sha");
                        using var marker=File.Open(path+".sha",FileMode.CreateNew,FileAccess.Write,FileShare.None);
                        marker.Write(Encoding.ASCII.GetBytes(digest));
                    }
                }
            }
            catch {stop.Cancel();throw;}
            finally {wire?.Dispose();}
        }
        try {await Task.WhenAll(Enumerable.Range(0,4).Select(_=>Lane())).ConfigureAwait(false);}
        catch(NoRanges){return false;}
        Report(0,Locale.Pick("正在核對並組合檔案","Verifying and merging","検証・結合中"));
        for(int i=0;i<count;i++)
        {
            var path=PathFor(i);
            Shield.NoLinks(path);Shield.NoLinks(path+".sha");
            using var file=File.OpenRead(path);
            if(file.Length!=Length(i)||Convert.ToHexString(await SHA256.HashDataAsync(file,token).ConfigureAwait(false))!=File.ReadAllText(path+".sha"))
                throw new InvalidDataException(Locale.Pick("續傳資料有變動，已停止安裝。","Resume data changed. Installation stopped.","再開データが変化したため導入を中止しました。"));
            file.Position=0;
            await file.CopyToAsync(target,131072,token).ConfigureAwait(false);
        }
        await target.FlushAsync(token).ConfigureAwait(false);
        if(target.Length!=size||received!=size)throw new InvalidDataException(Locale.Pick("下載大小不符。","Download size mismatch.","ダウンロードサイズが一致しません。"));
        for(int i=0;i<count;i++)
        {
            File.Delete(PathFor(i));File.Delete(PathFor(i)+".sha");
        }
        Report(0,final:true);
        return true;
    }
}
