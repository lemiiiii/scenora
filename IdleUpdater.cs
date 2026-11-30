using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

public sealed class IdleUpdater : IDisposable {
    [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO {public uint cbSize,dwTime;}
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO info);
    public static bool IsIdle(){var info=new LASTINPUTINFO {cbSize=8};return GetLastInputInfo(ref info)&&unchecked((uint)Environment.TickCount-info.dwTime)>=600000;}
    readonly CatalogStore store;readonly Action<string> report;readonly CancellationTokenSource stop=new CancellationTokenSource();
    public volatile bool Enabled=true;bool busy;DateTime retry=DateTime.MinValue;
    string Stamp {get{return Path.Combine(store.Root,"daily-update.txt");}}
    public IdleUpdater(CatalogStore catalog,Action<string> status){store=catalog;report=status;}
    public async void Tick() {
        if(busy||!Enabled||!IsIdle()||DateTime.UtcNow<retry)return;
        if(File.Exists(Stamp)&&File.ReadAllText(Stamp)==DateTime.Now.ToString("yyyy-MM-dd"))return;
        busy=true;
        try {await Task.Run(()=>RunAsync(stop.Token));File.WriteAllText(Stamp,DateTime.Now.ToString("yyyy-MM-dd"));report("今日五份原画已更新，旧视频已清理。");}
        catch(OperationCanceledException){if(!stop.IsCancellationRequested){retry=DateTime.UtcNow.AddMinutes(30);report("下载超时，保留原图库，30 分钟后重试。");}}
        catch(Exception e){retry=DateTime.UtcNow.AddMinutes(30);report("闲置更新未完成："+e.Message+"（保留现有壁纸，30 分钟后重试）");}
        finally {busy=false;}
    }
    async Task WaitIdle(CancellationToken token){while(!Enabled||!IsIdle()){token.ThrowIfCancellationRequested();await Task.Delay(2000,token);}}
    public async Task RunAsync(CancellationToken cancel) {
        await Task.Run(()=>store.FinishDailyCleanup(),cancel);
        if(store.Read().CompletedDailyDate==DateTime.Now.ToString("yyyy-MM-dd"))return;
        string staging=Path.Combine(store.Root,"update-staging");Directory.CreateDirectory(staging);
        try { using(var client=new QuarkDirectoryClient()) {
            var catalog=store.Read();var chosen=new List<WallpaperEntry>();var hashes=new HashSet<string>(catalog.Entries.Select(e=>e.Id));
            var queue=new List<QuarkEntry>{new QuarkEntry {fid=QuarkDirectoryClient.DailyId,dir=true,updated_at=long.MaxValue}};
            var visited=new HashSet<string>();int folders=0;
            var candidates=new List<Tuple<QuarkEntry,string>>();
            while(queue.Count>0) {
                await WaitIdle(cancel);
                var folder=queue.OrderByDescending(e=>e.updated_at).First();queue.Remove(folder);if(!visited.Add(folder.fid))continue;
                if(++folders>1500)throw new IOException("目录过多，请稍后重试。");
                if(folders%25==1)report("闲置检查更新：已扫描 "+(folders-1)+" 个目录");
                var entries=await client.ListAsync(folder.fid,cancel);queue.AddRange(entries.Where(e=>e.dir));
                candidates.AddRange(entries.Where(e=>e.IsVideo).Select(e=>Tuple.Create(e,folder.fid)));
            }
            foreach(var candidate in candidates.OrderByDescending(e=>e.Item1.updated_at).ThenBy(e=>e.Item1.fid,StringComparer.Ordinal)) {
                var video=candidate.Item1;string folderId=candidate.Item2;
                    if(catalog.SeenKeys.Contains(video.fid))continue;
                    await WaitIdle(cancel);report("闲置下载 "+(chosen.Count+1)+" / 5："+video.file_name);
                    string part=Path.Combine(staging,video.fid+".part");
                    await client.DownloadFileAsync(video,part,cancel,WaitIdle,null);
                    string hash=await Task.Run(()=>CatalogStore.HashFile(part),cancel);
                    if(!hashes.Add(hash)){File.Delete(part);continue;}
                    string filename=hash+Path.GetExtension(video.file_name).ToLowerInvariant();string ready=Path.Combine(staging,filename);
                    if(File.Exists(ready))File.Delete(ready);File.Move(part,ready);
                    chosen.Add(new WallpaperEntry {Id=hash,Title=Path.GetFileNameWithoutExtension(video.file_name),FileName=filename,SourceName=video.file_name,SourceKey=video.fid,SourceUrl="https://pan.quark.cn/s/e62f6160815c#/list/share/"+folderId,Bytes=video.size,AddedUtc=DateTime.UtcNow.ToString("o"),SourceDate=video.updated_at.ToString()});
                    if(chosen.Count==5)break;
            }
            if(chosen.Count<5)throw new IOException("没有五个未下载过的新视频，本次不替换。");
            await WaitIdle(cancel);
            foreach(var old in store.Read().Entries.Where(e=>store.Cached(e)&&CatalogStore.IsVideoPath(e.FileName)).OrderBy(e=>e.Favorite).ThenBy(e=>e.AddedUtc,StringComparer.Ordinal).Take(5).Where(e=>e.Favorite))await ThumbnailStore.EnsureAsync(store,old,cancel);
            await RandomWallpaperDownloads.BatchGate.WaitAsync(cancel);
            try {await Task.Run(()=>store.ReplaceBatch(chosen,staging),cancel);}finally{RandomWallpaperDownloads.BatchGate.Release();}
        }} finally {foreach(string path in Directory.GetFiles(staging)){if(Path.GetExtension(path)==".part"||CatalogStore.IsVideoPath(path))try{File.Delete(path);}catch(IOException){}}}
    }
    public static async Task DownloadOriginalAsync(string url,string path,long expected,CancellationToken cancel,Func<CancellationToken,Task> wait,Action<int> progress,HttpClient session=null,Action<string> verifiedHash=null,bool sendReferrer=true) {
        // A failed transfer restarts next time; existing library remains intact.
        using(var owned=session==null?new HttpClient {Timeout=Timeout.InfiniteTimeSpan}:null) {
        var http=session??owned;
        using(var request=new HttpRequestMessage(HttpMethod.Get,url)) {
            if(sendReferrer)request.Headers.Referrer=new Uri("https://pan.quark.cn/");
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel)) {
                timeout.CancelAfter(TimeSpan.FromSeconds(45));
                using(var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,timeout.Token)) {
                    timeout.CancelAfter(Timeout.Infinite);response.EnsureSuccessStatusCode();
                    if(response.Content.Headers.ContentLength.HasValue&&response.Content.Headers.ContentLength.Value!=expected)throw new IOException("原文件长度不匹配。");
                    using(var input=await response.Content.ReadAsStreamAsync())using(var output=File.Create(path))using(var digest=System.Security.Cryptography.MD5.Create()) {
                        byte[] buffer=new byte[262144];long total=0;
                        int lastPercent=-1;while(true){if(wait!=null)await wait(cancel);timeout.CancelAfter(45000);int read=await input.ReadAsync(buffer,0,buffer.Length,timeout.Token);timeout.CancelAfter(Timeout.Infinite);if(read==0)break;total+=read;if(total>expected)throw new IOException("下载大小异常。");digest.TransformBlock(buffer,0,read,null,0);await output.WriteAsync(buffer,0,read,cancel);int percent=(int)(total*100/Math.Max(1,expected));if(progress!=null&&percent!=lastPercent){lastPercent=percent;progress(percent);}}
                        if(total!=expected)throw new IOException("下载未完成。");
                        digest.TransformFinalBlock(new byte[0],0,0);string actual=BitConverter.ToString(digest.Hash).Replace("-","");
                        string etag=response.Headers.ETag==null?"":response.Headers.ETag.Tag.Trim('"');
                        bool image=response.Content.Headers.ContentType!=null&&response.Content.Headers.ContentType.MediaType.StartsWith("image/");
                        if(image&&System.Text.RegularExpressions.Regex.IsMatch(etag,@"^[a-fA-F0-9]{32}$")){if(!string.Equals(etag,actual,StringComparison.OrdinalIgnoreCase))throw new IOException("原图传输校验失败。");if(verifiedHash!=null)verifiedHash(actual);}

                    }
                }
            }
        }
    }
    }
    public void Dispose(){stop.Cancel();}
}
