using System;using System.IO;using System.Linq;using System.Text;using System.Text.RegularExpressions;using System.Collections.Generic;using System.Diagnostics;using System.Threading;using System.Threading.Tasks;using System.Drawing;using System.Windows.Forms;

// Owns downloads independently of the browsing window. Only original video files are imported.
public sealed class WorkshopDownloads : IDisposable {
 public static readonly WorkshopDownloads Shared=new WorkshopDownloads(new CatalogStore());
 sealed class Job {public WorkshopItem Item;public bool Login;}
 readonly CatalogStore store;readonly string executable,workRoot;readonly object sync=new object();
 readonly Queue<Job> queue=new Queue<Job>();readonly HashSet<string> active=new HashSet<string>();readonly List<string> lines=new List<string>();
 readonly CancellationTokenSource lifetime=new CancellationTokenSource();CancellationTokenSource current;readonly WorkshopQrParser qr=new WorkshopQrParser();
 bool running;string status="尚无创意工坊下载任务";Task completion=Task.FromResult(0);
 public WorkshopDownloads(CatalogStore catalog,string backend=null){store=catalog;executable=backend??Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","depot","DepotDownloader.exe");workRoot=Path.Combine(store.Root,"steam-downloads");}
 public string Status {get{lock(sync)return status;}}
 public string Transcript {get{lock(sync)return string.Join(Environment.NewLine,lines);}}
 public int PendingCount {get{lock(sync)return active.Count;}}
 public Task Completion {get{lock(sync)return completion;}}
 public int QrVersion {get{lock(sync)return qr.Version;}}
 public Bitmap QrImage(){lock(sync)return qr.Image();}
 public static string Quote(string value){if(value.IndexOfAny(new[]{'"','\r','\n'})>=0)throw new ArgumentException("无效的下载参数");return "\""+value.TrimEnd('\\')+"\"";}
 public static string Arguments(string id,string destination,bool login){if(!Regex.IsMatch(id??"",@"^\d{1,20}$"))throw new ArgumentException("无效的作品编号");return "-app 431960 -pubfile "+id+" -dir "+Quote(destination)+" -validate -max-downloads 4"+(login?" -qr":"");}
 void Report(string value){lock(sync)status=value;}
 void Output(string value){if(value==null)return;lock(sync){if(qr.Feed(value))return;lines.Add(value);if(lines.Count>250)lines.RemoveRange(0,lines.Count-250);}}
 public bool Enqueue(WorkshopItem item,bool login){
  if(item==null||!item.Video)throw new IOException("当前只支持视频类作品；场景包不会转换为视频。");
  Arguments(item.publishedfileid,workRoot,login);
  if(!item.Direct&&!File.Exists(executable))throw new IOException("缺少创意工坊下载组件，请运行 Setup-Workshop.ps1 后重试。");
  lock(sync){if(lifetime.IsCancellationRequested)throw new ObjectDisposedException("WorkshopDownloads");if(!active.Add(item.publishedfileid))return false;queue.Enqueue(new Job{Item=item,Login=login});status="已加入工坊下载队列 · "+active.Count+" 项";if(!running){running=true;completion=Task.Run(new Func<Task>(ProcessQueue));}return true;}
 }
 public void CancelAll(){lock(sync){foreach(var job in queue)active.Remove(job.Item.publishedfileid);queue.Clear();if(current!=null)current.Cancel();status="正在取消工坊下载……";}}
 async Task ProcessQueue(){
  while(true){Job job;CancellationTokenSource cancel;lock(sync){if(queue.Count==0||lifetime.IsCancellationRequested){running=false;return;}job=queue.Dequeue();current=cancel=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);lines.Clear();}
   string folder=null;try{
    var token=cancel.Token;var item=job.Item;Report("准备下载："+item.title);
    if(store.Read().Entries.Any(e=>e.SourceKey=="steam:"+item.publishedfileid&&store.Cached(e))){Report("已在图库："+item.title);continue;}
    Directory.CreateDirectory(workRoot);folder=Path.Combine(workRoot,"job-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);string video;
    if(item.Direct){video=Path.Combine(folder,"wallpaper"+Path.GetExtension(item.filename));await IdleUpdater.DownloadOriginalAsync(item.file_url,video,item.file_size,token,null,p=>Report("下载 "+p+"% · "+item.title));}
    else {
     Report(job.Login?"等待连接 Steam；二维码出现后请用 Steam 手机应用扫码":"正在尝试匿名下载："+item.title);
     await RunBackend(item,folder,job.Login,token);
     video=WorkshopClient.ProjectVideo(folder);
     if(video==null)throw new IOException("下载结果没有可播放的原视频；可能是场景项目或不完整的文件。");
    }
    token.ThrowIfCancellationRequested();if(new FileInfo(video).Length==0)throw new IOException("下载的视频为空");
    Report("正在加入图库："+item.title);store.Execute(new CatalogRequest{Action="import",Path=video,Move=true,Title=item.title,SourceKey="steam:"+item.publishedfileid,SourceUrl=item.Page});Report("已加入轮播："+item.title);Output("下载完成，原视频已加入拾景图库。");
   }catch(OperationCanceledException){Report("工坊下载已取消");}
   catch(Exception error){Report("下载失败："+error.Message);Output("失败："+error.Message);}
   finally{if(folder!=null)try{DeleteStaging(folder);}catch(Exception error){Output("临时文件清理失败："+error.Message);}lock(sync){qr.Clear();active.Remove(job.Item.publishedfileid);current=null;}cancel.Dispose();}
  }
 }
 async Task RunBackend(WorkshopItem item,string folder,bool login,CancellationToken token){
  var info=new ProcessStartInfo{FileName=executable,Arguments=Arguments(item.publishedfileid,folder,login),WorkingDirectory=folder,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
  using(var process=new Process{StartInfo=info})using(var job=new RendererLifetime()){
   token.ThrowIfCancellationRequested();process.Start();
   try{job.Attach(process);}catch{if(!process.HasExited)process.Kill();throw;}
   process.StandardInput.Close();
   var stdout=ReadOutput(process.StandardOutput.BaseStream);var stderr=ReadOutput(process.StandardError.BaseStream);
   var started=DateTime.UtcNow;
   while(!process.HasExited){if(token.IsCancellationRequested){job.Dispose();process.WaitForExit();await Task.WhenAll(stdout,stderr);token.ThrowIfCancellationRequested();}if(DateTime.UtcNow-started>TimeSpan.FromHours(6)){job.Dispose();throw new IOException("下载超过六小时，已停止，请重试。");}await Task.Delay(200);}
   await Task.WhenAll(stdout,stderr);token.ThrowIfCancellationRequested();
   if(process.ExitCode!=0)throw new IOException("Steam 未完成下载（退出码 "+process.ExitCode+"）。请查看下载进度中的原始错误；匿名失败可启用扫码，账号仍需拥有作品访问权限。");
  }
 }
 public static string DecodeOutput(byte[] bytes,int codePage){try{return new UTF8Encoding(false,true).GetString(bytes);}catch(DecoderFallbackException){return Encoding.GetEncoding(codePage).GetString(bytes);}}
 async Task ReadOutput(Stream stream){byte[] buffer=new byte[4096];using(var line=new MemoryStream()){int count;while((count=await stream.ReadAsync(buffer,0,buffer.Length))>0){for(int i=0;i<count;i++){if(buffer[i]==10){HandleLine(DecodeOutput(line.ToArray(),Encoding.Default.CodePage).TrimEnd('\r'));line.SetLength(0);}else if(line.Length<65536)line.WriteByte(buffer[i]);}}if(line.Length>0)HandleLine(DecodeOutput(line.ToArray(),Encoding.Default.CodePage).TrimEnd('\r'));}}
 void HandleLine(string line){Output(line);if(Regex.IsMatch(line,@"\d+(\.\d+)?%"))Report("Steam 下载："+line.Trim());if(line.Contains("Use the Steam Mobile App"))Report("请用 Steam 手机应用扫描上方二维码");if(line.Contains("Logged on")||line.Contains("Got AppInfo")){lock(sync)qr.Clear();Report("Steam 已连接，正在获取作品文件……");}}
 void DeleteStaging(string path){string root=Path.GetFullPath(workRoot).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;string full=Path.GetFullPath(path);if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(full).StartsWith("job-",StringComparison.Ordinal))throw new IOException("拒绝清理非下载临时目录");if(Directory.Exists(full))DeleteTree(full);}
 static void DeleteTree(string path){foreach(string child in Directory.GetFileSystemEntries(path)){var attr=File.GetAttributes(child);if((attr&FileAttributes.Directory)!=0){if((attr&FileAttributes.ReparsePoint)!=0)Directory.Delete(child);else DeleteTree(child);}else File.Delete(child);}Directory.Delete(path);}
 public void Dispose(){lifetime.Cancel();CancelAll();}
}

class WorkshopProgressForm : StarForm {
 readonly PictureBox qrImage=new PictureBox{Dock=DockStyle.Top,Height=370,BackColor=Theme.Surface,SizeMode=PictureBoxSizeMode.CenterImage,Visible=false};int qrVersion=-1;
 readonly TextBox log=new TextBox{Multiline=true,ReadOnly=true,WordWrap=false,ScrollBars=ScrollBars.Both,Dock=DockStyle.Fill,BackColor=Theme.Surface,ForeColor=Theme.Text,Font=new Font("Consolas",9),HideSelection=true};
 readonly Label state=new Label{Dock=DockStyle.Top,Height=54,Padding=new Padding(8)};readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=500};
 public WorkshopProgressForm(Icon icon){Text="拾景 · 工坊下载进度 / Steam 扫码";Icon=icon;Size=new Size(850,820);MinimumSize=new Size(700,650);StartPosition=FormStartPosition.CenterScreen;BackColor=Theme.Background;Padding=new Padding(24);var cancel=new SoftButton{Text="取消工坊下载",Dock=DockStyle.Bottom,Height=40};Controls.Add(new ScrollFrame(log));Controls.Add(qrImage);Controls.Add(state);Controls.Add(cancel);cancel.Click+=delegate{WorkshopDownloads.Shared.CancelAll();};timer.Tick+=delegate{RefreshStatus();};Shown+=delegate{RefreshStatus();timer.Start();};FormClosed+=delegate{timer.Dispose();if(qrImage.Image!=null)qrImage.Image.Dispose();};}
 void RefreshStatus(){if(qrVersion!=WorkshopDownloads.Shared.QrVersion){qrVersion=WorkshopDownloads.Shared.QrVersion;var old=qrImage.Image;qrImage.Image=WorkshopDownloads.Shared.QrImage();qrImage.Visible=qrImage.Image!=null;if(old!=null)old.Dispose();}state.Text=WorkshopDownloads.Shared.Status+"\r\n关闭此窗口不停止下载；扫码只在本机处理，不保存密码。";string text=WorkshopDownloads.Shared.Transcript;if(log.Text!=text){log.Text=text;log.SelectionStart=log.TextLength;log.ScrollToCaret();}}
}

// QRCoder's full-size console format has two block characters per square module.
public sealed class WorkshopQrParser {
 readonly List<string> rows=new List<string>();string[] ready;bool collecting;int width;public int Version {get;private set;}
 public void Clear(){rows.Clear();ready=null;collecting=false;width=0;Version++;}
 public bool Feed(string line){if(line.Contains("The QR code has changed")||line.Contains("Use the Steam Mobile App")){Clear();collecting=line.Contains("Use the Steam Mobile App");return false;}if(!collecting)return false;if(line.Length<42||line.Length>370||line.Length%2!=0||line.Any(c=>c!=' '&&c!='█')){Clear();return false;}if(width==0)width=line.Length;if(line.Length!=width){Clear();return false;}for(int x=0;x<width;x+=2)if(line[x]!=line[x+1]){Clear();return false;}rows.Add(line);if(rows.Count==width/2){ready=rows.ToArray();collecting=false;Version++;}return true;}
 public Bitmap Image(){if(ready==null)return null;int side=ready.Length,scale=Math.Max(1,352/side);var image=new Bitmap(side*scale,side*scale);using(var g=Graphics.FromImage(image)){g.Clear(Color.White);for(int y=0;y<side;y++)for(int x=0;x<side;x++)if(ready[y][x*2]=='█')g.FillRectangle(Brushes.Black,x*scale,y*scale,scale,scale);}return image;}
}
