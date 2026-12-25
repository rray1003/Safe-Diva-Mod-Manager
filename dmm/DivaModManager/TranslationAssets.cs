using System;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace DivaModManager;

internal static class TranslationAssets
{
    internal const long Size=1834426016;
#if MODE_TESTS
    static readonly string Root=Path.Combine(AppContext.BaseDirectory,"test-assets");
#else
    static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SafeDivaModManager","Translation");
#endif
    static readonly string Engines=Path.Combine(Root,"0.25.0");
    static readonly string Model=Path.Combine(Root,LocalTranslation.FileName);
    static readonly string Legacy=Path.Combine(AppContext.BaseDirectory,LocalTranslation.FileName);
    static readonly SemaphoreSlim Gate=new(1);
    internal static bool Busy=>Gate.CurrentCount==0;
    static string ReadyModel,ReadyEngine;
    static bool Sized(string path)=>File.Exists(path)&&new FileInfo(path).Length==Size;
    static string Native(string root)=>Path.Combine(root,"runtimes","win-x64","native");
    static bool Present(string root)=>File.Exists(Path.Combine(Native(root),"noavx","llama.dll"));
    internal static bool Available=>(Sized(Model)||Sized(Legacy))&&(Present(Engines)||Present(AppContext.BaseDirectory));
    internal static string ModelPath=>ReadyModel??throw new InvalidOperationException();
    internal static string EnginePath=>ReadyEngine??throw new InvalidOperationException();
    static bool ValidEngine(string root)
    {
        if(!Present(root))return false;
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach(string dir in new[]{"avx","avx2","avx512","noavx","vulkan"})
            foreach(string name in new[]{"ggml-base",dir=="vulkan"?"ggml-vulkan":"ggml-cpu","ggml","llama","mtmd"}){
                var file=Path.Combine(Native(root),dir,name+".dll");
                if(!File.Exists(file)||new FileInfo(file).Length>25000000)return false;
                hash.AppendData(File.ReadAllBytes(file));
            }
        return Convert.ToHexString(hash.GetHashAndReset())=="F22DCC5B3B84CA0844988E42CF8394DB0B999A4A403DF50AF4EBBAB7C32A9CAD";
    }
    internal static async Task Fetch(HttpClient client,string url,string path,long size,string digest,Action<long> progress,CancellationToken token)
    {
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".part";
        try{
            using var response=await client.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,token);
            response.EnsureSuccessStatusCode();
            if(response.Content.Headers.ContentLength is long length && length!=size)throw new InvalidDataException();
            await using var stream=await response.Content.ReadAsStreamAsync(token);
            using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer=new byte[262144];
            long total=0;
            var watch=System.Diagnostics.Stopwatch.StartNew();
            await using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None,buffer.Length,true)){
                int n;
                while((n=await stream.ReadAsync(buffer,token))!=0){
                    if((total+=n)>size)throw new InvalidDataException();
                    hash.AppendData(buffer,0,n);
                    await file.WriteAsync(buffer.AsMemory(0,n),token);
                    if(watch.ElapsedMilliseconds>175){progress(total);watch.Restart();}
                }
            }
            if(total!=size||Convert.ToHexString(hash.GetHashAndReset())!=digest)throw new InvalidDataException();
            token.ThrowIfCancellationRequested();
            File.Move(tmp,path,true);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    static async Task Engine(HttpClient client,string name,long size,string digest,Action<long> progress,CancellationToken token)
    {
        string id="llamasharp.backend."+name;
        string file=Path.Combine(Root,id+".nupkg");
        await Fetch(client,$"https://api.nuget.org/v3-flatcontainer/{id}/0.25.0/{id}.0.25.0.nupkg",file,size,digest,progress,token);
        try{
            using var zip=ZipFile.OpenRead(file);
            foreach(var entry in zip.Entries){
                token.ThrowIfCancellationRequested();
                if(!entry.FullName.StartsWith("runtimes/win-x64/native/",StringComparison.Ordinal)||!entry.Name.EndsWith(".dll"))continue;
                string target=Path.GetFullPath(Path.Combine(Engines,entry.FullName));
                if(!target.StartsWith(Native(Engines)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                entry.ExtractToFile(target,true);
            }
        }finally{File.Delete(file);}
    }
    internal static async Task Prepare(bool consent,IProgress<string> progress,CancellationToken token)
    {
        await Gate.WaitAsync(token);
        try{
            if(ReadyModel!=null)return;
            using var client=new HttpClient{Timeout=TimeSpan.FromMinutes(2)};
            void Report(long bytes)=>progress.Report($"{bytes/1e6:F1} MB");
            if(ValidEngine(AppContext.BaseDirectory))ReadyEngine=AppContext.BaseDirectory;
            else if(ValidEngine(Engines))ReadyEngine=Engines;
            else{
                if(!consent)throw new InvalidDataException();
                Directory.CreateDirectory(Root);
                await Engine(client,"cpu",26780554,"79A14E88F79340DD537FE925446BA00775EDF009C671BF9AF36E5784CDAC5159",Report,token);
                await Engine(client,"vulkan.windows",7796819,"A6B456C42614FBD0DB27A53481E7D2242DC057B7D45B72AA13D33E48195AE3CC",Report,token);
                if(!ValidEngine(Engines))throw new InvalidDataException();
                ReadyEngine=Engines;
            }
            foreach(string file in new[]{Model,Legacy}){
                if(!Sized(file))continue;
                using var stream=File.OpenRead(file);
                if(Convert.ToHexString(await SHA256.HashDataAsync(stream,token))==LocalTranslation.Digest){ReadyModel=file;return;}
            }
            if(!consent)throw new InvalidDataException();
            Directory.CreateDirectory(Root);
            await Fetch(client,"https://huggingface.co/Qwen/Qwen3-1.7B-GGUF/resolve/90862c4b9d2787eaed51d12237eafdfe7c5f6077/"+LocalTranslation.FileName,Model,Size,LocalTranslation.Digest,n=>progress.Report($"{100.0*n/Size:F1}%"),token);
            ReadyModel=Model;
        }finally{Gate.Release();}
    }
}
