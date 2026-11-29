using System;using System.IO;using System.Linq;using System.Collections.Generic;using System.Threading;using System.Threading.Tasks;
public sealed class WallpaperDownloads : IDisposable {
 public static readonly WallpaperDownloads Shared=new WallpaperDownloads(new CatalogStore());
 sealed class Job {public string Id,Fid,Name,Folder,Share;}
 readonly CatalogStore store;readonly Queue<Job> queue=new Queue<Job>();readonly HashSet<string> active=new HashSet<string>();readonly object sync=new object();readonly CancellationTokenSource lifetime=new CancellationTokenSource();
 bool running;string status="";Task completion=Task.FromResult(0);
 public WallpaperDownloads(CatalogStore catalog){store=catalog;}
 public string Status {get{lock(sync)return status;}}
 public int PendingCount {get{lock(sync)return active.Count;}}
 public Task Completion {get{lock(sync)return completion;}}
 void Report(string text){lock(sync)status=text;}
 public bool Enqueue(QuarkEntry entry,string folder,string shareId=QuarkSources.DefaultShare){
  if(entry==null||(!entry.IsVideo&&!entry.IsImage&&!entry.IsPackage))return false;
  QuarkSources.ValidateShare(shareId);string sourceKey=QuarkSources.SourceKey(shareId,entry.fid);
  lock(sync){if(lifetime.IsCancellationRequested)return false;if(!active.Add(sourceKey))return false;queue.Enqueue(new Job {Id=sourceKey,Fid=entry.fid,Name=entry.file_name,Folder=folder,Share=shareId});status="下载队列："+active.Count+" 项 · 可继续操作或关闭目录窗口";if(!running){running=true;completion=Task.Run(new Func<Task>(ProcessQueue));}return true;}
 }
 async Task ProcessQueue(){
  while(true){Job job;lock(sync){if(queue.Count==0||lifetime.IsCancellationRequested){running=false;return;}job=queue.Dequeue();}
   string temporary=null;
   try{
    var token=lifetime.Token;Report("准备下载："+job.Name);
    if(store.Read().Entries.Any(e=>e.SourceKey==job.Id&&store.Cached(e))){Report("已在图库："+job.Name);continue;}
    // A download owns its HTTP session; closing a browsing/preview window cannot dispose it.
    using(var client=new QuarkDirectoryClient(job.Share)){
     var entries=await client.ListAsync(job.Folder,token);var entry=entries.FirstOrDefault(e=>e.fid==job.Fid);if(entry==null)throw new IOException("文件已移动或分享失效，请刷新目录。");
     temporary=Path.Combine(store.Root,"manual-"+Guid.NewGuid().ToString("N")+Path.GetExtension(entry.file_name));
     await client.DownloadFileAsync(entry,temporary,token,null,p=>Report("下载 "+p+"% · "+entry.file_name+" · 队列 "+PendingCount+" 项"));
     token.ThrowIfCancellationRequested();Report("正在加入图库："+entry.file_name);store.ScanLocal();if(entry.IsPackage)MpkgImporter.Import(temporary,store,job.Id,QuarkSources.Url(job.Share,job.Folder),Path.GetFileNameWithoutExtension(entry.file_name));else store.Execute(new CatalogRequest {Action="import",Path=temporary,Move=true,Title=Path.GetFileNameWithoutExtension(entry.file_name),SourceKey=job.Id,SourceUrl=QuarkSources.Url(job.Share,job.Folder)});Report("下载完成："+entry.file_name);
    }
   }catch(OperationCanceledException){Report(lifetime.IsCancellationRequested?"下载已停止":"下载超时："+job.Name);}
   catch(Exception e){Report("下载失败："+job.Name+" · "+e.Message);}
   finally{if(temporary!=null&&File.Exists(temporary))try{File.Delete(temporary);}catch(IOException){}lock(sync)active.Remove(job.Id);}
  }
 }
 public void Dispose(){lifetime.Cancel();lock(sync){foreach(var job in queue)active.Remove(job.Id);queue.Clear();}}
}
