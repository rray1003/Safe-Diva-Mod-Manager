
using DivaModManager.Features.Extract;
using DivaModManager.Features.Download;
using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Buffers;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;

namespace DivaModManager.Common.Helpers
{
    public static class HttpClientExtensions
    {
        public static long GetDirectorySize(this DirectoryInfo directoryInfo, bool recursive = true)
        {
            var startDirectorySize = default(long);
            if (directoryInfo == null || !directoryInfo.Exists)
                return startDirectorySize; //Return 0 while Directory does not exist.

            //Add size of files in the Current Directory to main size.
            foreach (var fileInfo in directoryInfo.GetFiles())
                Interlocked.Add(ref startDirectorySize, fileInfo.Length);

            if (recursive) //Loop on Sub Direcotries in the Current Directory and Calculate it's files size.
                Parallel.ForEach(directoryInfo.GetDirectories(), (subDirectory) =>
            Interlocked.Add(ref startDirectorySize, subDirectory.GetDirectorySize(recursive)));

            return startDirectorySize;  //Return full Size of this Directory.
        }
        internal static readonly HttpClient Archives = new(new SocketsHttpHandler
        {
            MaxConnectionsPerServer = 8, PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            ConnectTimeout = TimeSpan.FromSeconds(20), UseCookies = false
        }) { DefaultRequestVersion=HttpVersion.Version20, DefaultVersionPolicy=HttpVersionPolicy.RequestVersionOrLower,
            DefaultRequestHeaders = { UserAgent = { new ProductInfoHeaderValue("SafeDivaModManager","1.6") } } };

        internal static long ExpectedSize(ExtractInfo origin, string url)
        {
            var files = origin switch { GameBananaRecord r => r.AllFiles, GameBananaAPIV4 a => a.Files, _ => null };
            return files?.FirstOrDefault(x=>x.DownloadUrl==url)?.Filesize ?? 0;
        }

#if MODE_TESTS
        internal static readonly System.Collections.Concurrent.ConcurrentQueue<string> Metrics=new();
#endif
        private sealed class SingleStreamRequired : Exception { }

        public static async Task DownloadAsync(this HttpClient client, string requestUri, Stream destination, string fileName,
            IProgress<DownloadProgress> progress = null, CancellationToken cancellationToken = default, long expectedSize = 0)
        {
            if (!Uri.TryCreate(requestUri, UriKind.Absolute, out var address) || address.Scheme != "https")
                throw new IOException(Locale.Pick("僅接受 HTTPS 下載。","Only HTTPS downloads are allowed.","HTTPS のみ使用できます。"));
            try
            {
                if (client==Archives && expectedSize>=33554432 && address.Host=="gamebanana.com" &&
                    address.IsDefaultPort && address.AbsolutePath.StartsWith("/dl/") && destination is FileStream)
                {
                    using var controller=CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    var transfer=new ArchiveTransfer(client,address,expectedSize,fileName,progress,controller);
                    if (await transfer.Run(destination).ConfigureAwait(false)) return;
                    cancellationToken.ThrowIfCancellationRequested();
                    await Transfer(false).ConfigureAwait(false);
                    return;
                }
                try { await Transfer(true).ConfigureAwait(false); }
                catch (SingleStreamRequired)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    destination.Position = 0;
                    destination.SetLength(0);
                    await Transfer(false).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new IOException(Locale.Pick("下載連線逾時，請稍後重試。","Download timed out. Retry later.","タイムアウトしました。後で再試行してください。"));
            }

            async Task Transfer(bool split)
            {
                using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                var token = stop.Token;
                var timer = Stopwatch.StartNew();
                using var first = await client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
                first.EnsureSuccessStatusCode();
                var url = first.RequestMessage.RequestUri;
                long connected = timer.ElapsedMilliseconds;
                var length = first.Content.Headers.ContentLength;
                var tag = first.Headers.ETag;
                if (url.Scheme != "https" || first.StatusCode != HttpStatusCode.OK || length == 0)
                    throw new IOException(Locale.Pick("下載站未提供完整的 HTTPS 檔案。","The host did not provide a complete HTTPS download.","HTTPS のファイルを完全に取得できませんでした。"));
                if (expectedSize > 0 && length.HasValue && expectedSize != length)
                    throw new IOException(Locale.Pick("下載大小與 GameBanana 記錄不符。","Download size differs from the GameBanana listing.","GameBanana の記録とサイズが一致しません。"));
                var limit = Features.Extract.Shield.Limit;
                if (length > limit || expectedSize > limit) throw new IOException(Locale.Pick("下載磁碟空間不足。","Insufficient space for download.","ダウンロード用の容量が不足しています。"));
                var file = destination as FileStream;
                int parts = split && file != null && file.Position == 0 && length >= 2097152 &&
                    tag is { IsWeak: false } && tag.Tag != "*" && !first.Content.Headers.ContentEncoding.Any() &&
                    !first.Headers.AcceptRanges.Contains("none") ? 4 : 1;
#if MODE_TESTS
                if(Environment.GetCommandLineArgs().Contains("--one"))parts=1;
                Metrics.Enqueue($"HEAD {timer.Elapsed.TotalSeconds:F3} {url.Host} http={first.Version} capacity={parts}");
#endif
                var handle = parts > 1 ? file.SafeFileHandle : null;
                int active=1;
                long written = 0, lastBytes = 0, lastMs = 0;
                double speed = 0;
                var sync = new object();
                void Report(int count, bool done = false)
                {
                    lock (sync)
                    {
                        written += count;
                        var now = timer.ElapsedMilliseconds;
                        if (count > 0 && now - lastMs < 200) return;
                        if (done) speed = written / 1000d / Math.Max(1, now);
                        else if (now - lastMs >= 200)
                        {
                            speed = (written - lastBytes) / 1000d / Math.Max(1, now - lastMs);
                            lastMs = now;
                            lastBytes = written;
                        }
                        float ratio = done ? 1 : length.HasValue ? Math.Min(0.9999f, (float)written / length.Value) : 0;
                        progress?.Report(new DownloadProgress(ratio, written, length ?? 0, fileName)
                            {
                                Speed = speed, Connections = active,
                                Summary = done ? $"{Locale.Pick("下載完成","Complete","完了")}  {url.Host}  ·  {Locale.Pick("等待回應","Response","応答")} {connected/1000d:F2} s  ·  {Locale.Pick("傳輸與寫入","Transfer","転送")} {(now-connected)/1000d:F2} s  ·  {Locale.Pick("平均","Average","平均")} {speed:F2} MB/s  ·  {(active==1?Locale.Pick("單線","Single","単一"):Locale.Pick("分段","Segmented","分割"))}" : null
                            });
                    }
                }
                Report(0);

                // Keep the original GET streaming. Only divide unread bytes if observed transfer
                // speed is low. Each write claims its range under sync before starting disk I/O.
                var cursor = new long[parts];
                var until = new long[parts];
                until[0] = length.GetValueOrDefault();
                var version = first.Version;
                var started = new long[parts];
                var initialOffset = new long[parts];
                var moved = new bool[parts];
                var readers = new CancellationTokenSource[parts];
                int transfers = 0;

                // Hand the complete unfinished suffix to a free worker on a faster connection.
                // No worker is left waiting for a slow final packet of an already reassigned range.
                bool TakeTail(int worker)
                {
                    lock (sync)
                    {
                        if (active == 1 || moved[worker] || transfers >= 3) return false;
                        long now=timer.ElapsedMilliseconds;
                        double rate = (cursor[worker]-initialOffset[worker]) / (double)Math.Max(1,now-started[worker]);
                        int victim=-1;
                        double worst=1100;
                        for(int i=0;i<active;i++)
                        {
                            long remaining=until[i]-cursor[i];
                            long elapsed=now-started[i];
                            if (i==worker || readers[i]==null || moved[i] || remaining<=0 || elapsed<850) continue;
                            double slow=(cursor[i]-initialOffset[i])/(double)elapsed;
                            double estimate=remaining/Math.Max(1,slow);
                            if (slow<600 && rate>slow*2 && estimate>worst)
                            {
                                victim=i;
                                worst=estimate;
                            }
                        }
                        if(victim<0) return false;
                        transfers++;
                        moved[victim]=true;
                        cursor[worker]=cursor[victim];
                        until[worker]=until[victim];
                        until[victim]=cursor[victim];
                        // Only the waiting network read is cancelled. Reserved writes still finish.
                        readers[victim].Cancel();
                        return true;
                    }
                }

                async Task Copy(HttpResponseMessage result, int index, long offset, long? end)
                {
#if MODE_TESTS
                    var infoStart=timer.Elapsed.TotalSeconds;
                    var initial=offset;
                    var reads=new Stopwatch();var writes=new Stopwatch();
#endif
                    using var idle = CancellationTokenSource.CreateLinkedTokenSource(token);
                    using var source = await result.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                    lock(sync)
                    {
                        readers[index]=idle;
                        started[index]=timer.ElapsedMilliseconds;
                        initialOffset[index]=offset;
                    }
                    byte[] buffer = ArrayPool<byte>.Shared.Rent(262144);
                    try
                    {
                        while (!end.HasValue || offset < end)
                        {
                            int max = (int)Math.Min(buffer.Length, (end ?? long.MaxValue) - offset);
                            idle.CancelAfter(30000);
#if MODE_TESTS
                            reads.Start();
#endif
                            int n;
                            try { n = await source.ReadAsync(buffer.AsMemory(0,max),idle.Token).ConfigureAwait(false); }
                            catch(Exception e) when (e is OperationCanceledException or IOException)
                            {
                                lock(sync) { if(moved[index] && !token.IsCancellationRequested) return; }
                                throw;
                            }
#if MODE_TESTS
                            reads.Stop();
#endif
                            if (n == 0)
                            {
                                lock(sync) { if(moved[index]) return; }
                                if (end.HasValue) throw new EndOfStreamException(Locale.Pick("下載提前中斷。","Download ended early.","ダウンロードが途中で終了しました。"));
                                break;
                            }
                            if (parts > 1)
                            {
                                lock (sync)
                                {
                                    n=(int)Math.Min(n,until[index]-offset);
                                    cursor[index]=offset+n;
                                    end=until[index];
                                }
                                if (n<=0) break;
                            }
                            if (offset > limit - n) throw new IOException(Locale.Pick("下載磁碟空間不足。","Insufficient space for download.","ダウンロード用の容量が不足しています。"));
#if MODE_TESTS
                            writes.Start();
#endif
                            if (parts == 1) await destination.WriteAsync(buffer.AsMemory(0, n), token).ConfigureAwait(false);
                            else await RandomAccess.WriteAsync(handle, buffer.AsMemory(0, n), offset, token).ConfigureAwait(false);
#if MODE_TESTS
                            writes.Stop();
#endif
                            offset += n;
                            Report(n);
                        }
                    }
                    finally {
                        lock(sync) readers[index]=null;
#if MODE_TESTS
                        Metrics.Enqueue($"slot={index} t={infoStart:F3}-{timer.Elapsed.TotalSeconds:F3} offset={initial} bytes={offset-initial} read={reads.Elapsed.TotalSeconds:F3} write={writes.Elapsed.TotalSeconds:F3}");
#endif
                        ArrayPool<byte>.Shared.Return(buffer);
                    }
                }

                // Reuse the first response from the redirect chain. Only request ranges on the final CDN URL.
                async Task Segment(int index)
                {
                    try
                    {
                        do
                        {
                            long start, end;
                            lock (sync) { start=cursor[index]; end=until[index]; }
                            if (index==0 && start==0)
                            {
                                using (first) await Copy(first,0,0,length.HasValue?end:null).ConfigureAwait(false);
                                continue;
                            }
                            using var req = new HttpRequestMessage(HttpMethod.Get,url) { Version=version };
                            req.Headers.Range = new RangeHeaderValue(start,end-1);
                            req.Headers.IfRange = new RangeConditionHeaderValue(tag);
                            using var res = await client.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,token).ConfigureAwait(false);
                            if ((int)res.StatusCode is 403 or 429) res.EnsureSuccessStatusCode();
                            var range=res.Content.Headers.ContentRange;
                            if (res.StatusCode!=HttpStatusCode.PartialContent || res.RequestMessage.RequestUri!=url ||
                                !tag.Equals(res.Headers.ETag) || res.Content.Headers.ContentEncoding.Any() ||
                                range?.Unit!="bytes" || range.From!=start || range.To!=end-1 || range.Length!=length ||
                                res.Content.Headers.ContentLength!=end-start) throw new SingleStreamRequired();
                            await Copy(res,index,start,end).ConfigureAwait(false);
                        } while (parts>1 && TakeTail(index));
                    }
                    catch
                    {
                        stop.Cancel();
                        throw;
                    }
                }

                var primary=Segment(0);
                long sampled=0;
                var window=Stopwatch.StartNew();
                while (parts>1 && !primary.IsCompleted)
                {
                    if (await Task.WhenAny(primary,Task.Delay(1350,token)).ConfigureAwait(false)==primary) break;
                    if (token.IsCancellationRequested) break;
                    lock(sync)
                    {
                        long remaining=until[0]-cursor[0];
                        if (remaining<1048576) break;
                        double rate=(cursor[0]-sampled)/(double)Math.Max(1,window.ElapsedMilliseconds);
                        sampled=cursor[0];
                        window.Restart();
                        // Rates are bytes/ms. Give fast TCP streams time to ramp up and finish.
                        if (rate >= (remaining>33554432 ? 4000 : 1200) || remaining < rate*1500) continue;
                        active=remaining >= 4194304 ? 4 : 2;
                        for(int i=1;i<active;i++)
                        {
                            cursor[i]=cursor[0]+remaining*i/active;
                            until[i]=cursor[0]+remaining*(i+1)/active;
                        }
                        until[0]=cursor[1];
                        break;
                    }
                }
                await Task.WhenAll(Enumerable.Range(1,active-1).Select(Segment).Prepend(primary)).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                await destination.FlushAsync(token).ConfigureAwait(false);
                if (written == 0 || (expectedSize>0 && written!=expectedSize) || (length.HasValue && written != length) || destination.Length != written)
                    throw new IOException(Locale.Pick("下載大小不符。","Download size mismatch.","サイズが一致しません。"));
                if (parts > 1) destination.Position = written;
                Report(0, true);
            }
        }
    }
}
