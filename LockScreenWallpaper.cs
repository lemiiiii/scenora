using System;using System.IO;using System.Linq;using System.Drawing;using System.Drawing.Imaging;using System.Diagnostics;using System.Text;using System.Threading;using System.Threading.Tasks;using System.Web.Script.Serialization;

public sealed class LockScreenRecord {public string Id="",Title="",File="";}
public sealed class LockScreenWallpaper : IDisposable {
 readonly CatalogStore store;readonly Func<string> desktop;readonly CancellationTokenSource stop=new CancellationTokenSource();readonly Random random=new Random();
 LockScreenRecord record=new LockScreenRecord();bool busy;string checkedDesktop,avoidId="";DateTime nextCheck=DateTime.MinValue;
 public bool Enabled;public string Status="锁屏同步未启用";
 string Folder {get{return Path.Combine(store.Root,"lockscreen");}}
 public LockScreenWallpaper(CatalogStore catalog,Func<string> current){store=catalog;desktop=current;try{record=new JavaScriptSerializer().Deserialize<LockScreenRecord>(File.ReadAllText(Path.Combine(Folder,"state.json")))??new LockScreenRecord();}catch{} }
 public static bool Eligible(CatalogStore store,WallpaperEntry entry,string current){return store.Cached(entry)&&!string.Equals(store.LocalPath(entry),current,StringComparison.OrdinalIgnoreCase)&&(CatalogStore.IsImagePath(entry.FileName)||CatalogStore.IsVideoPath(entry.FileName)||CatalogStore.IsScenePath(entry.FileName)&&File.Exists(ThumbnailStore.CachePath(store,entry)));}
 public static Rectangle CenterCrop(int width,int height,int screenWidth,int screenHeight){double ratio=(double)screenWidth/screenHeight;int w=width,h=height;if((double)width/height>ratio)w=Math.Max(1,(int)Math.Round(height*ratio));else h=Math.Max(1,(int)Math.Round(width/ratio));return new Rectangle((width-w)/2,(height-h)/2,w,h);}
 public void Refresh(){avoidId=record.Id;checkedDesktop=null;nextCheck=DateTime.MinValue;record.Id="";}
 public async void Tick(){
  if(!Enabled){Status="锁屏同步已关闭（保留当前锁屏图片）";return;}if(busy||stop.IsCancellationRequested)return;string current=desktop();if(string.IsNullOrEmpty(current))return;if(current==checkedDesktop&&DateTime.UtcNow<nextCheck)return;
  busy=true;checkedDesktop=current;nextCheck=DateTime.UtcNow.AddMinutes(5);string output=null;
  try{
   var entries=await Task.Run(()=>store.Read().Entries,stop.Token);stop.Token.ThrowIfCancellationRequested();
   var existing=entries.FirstOrDefault(e=>e.Id==record.Id);if(existing!=null&&Eligible(store,existing,current)&&File.Exists(record.File)){Status="锁屏："+record.Title+" · 与桌面不同";return;}
   var choices=entries.Where(e=>!e.Disliked&&Eligible(store,e,current)).ToArray();if(choices.Length==0){Status="锁屏需要另一张本地图片、视频或有预览的场景";return;}var alternatives=choices.Where(e=>e.Id!=avoidId).ToArray();if(alternatives.Length>0)choices=alternatives;var selected=choices[random.Next(choices.Length)];
   Status="正在生成锁屏原画："+selected.Title;var size=System.Windows.Forms.Screen.PrimaryScreen.Bounds.Size;
   output=await Task.Run(()=>CreateImage(store,selected,Folder,size,stop.Token),stop.Token);
   if(!Enabled||stop.IsCancellationRequested||string.Equals(store.LocalPath(selected),desktop(),StringComparison.OrdinalIgnoreCase)){checkedDesktop=null;return;}
   Status="正在设置 Windows 锁屏图片";string result=await Task.Run(()=>ApplyImage(output,stop.Token),stop.Token);
   if(result.Trim()!="OK")throw new IOException(result);
   var updated=new LockScreenRecord{Id=selected.Id,Title=selected.Title,File=output};store.WriteJson(Path.Combine(Folder,"state.json"),updated);record=updated;output=null;
   foreach(string old in Directory.GetFiles(Folder,"lock-*.png"))if(!string.Equals(old,record.File,StringComparison.OrdinalIgnoreCase))try{File.Delete(old);}catch(IOException){}
   Status="锁屏："+selected.Title+" · 与桌面不同";
  }catch(OperationCanceledException){}catch(Exception e){Status="锁屏同步未完成："+e.Message;}
  finally{if(output!=null&&File.Exists(output))try{File.Delete(output);}catch(IOException){}busy=false;}
 }
 public static string CreateImage(CatalogStore store,WallpaperEntry entry,string directory,Size screen,CancellationToken token){
  Directory.CreateDirectory(directory);string staging=Path.Combine(directory,"frame-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(staging);string output=Path.Combine(directory,"lock-"+Guid.NewGuid().ToString("N")+".png");
  try{
   string frame;
   if(CatalogStore.IsScenePath(entry.FileName))frame=ThumbnailStore.CachePath(store,entry);
   else{
    string args="--no-config --no-terminal --really-quiet --keep-open=no --idle=no --force-window=no --no-audio --vo=image --vo-image-format=png --vo-image-outdir=\""+staging+"\" --frames=1 -- \""+store.LocalPath(entry)+"\"";
    using(var process=new Process{StartInfo=new ProcessStartInfo{FileName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","mpv.exe"),Arguments=args,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden}})using(var lifetime=new RendererLifetime()){
     process.Start();lifetime.Attach(process);var watch=Stopwatch.StartNew();while(!process.WaitForExit(100)){token.ThrowIfCancellationRequested();if(watch.ElapsedMilliseconds>30000)throw new IOException("锁屏截图超时");}if(process.ExitCode!=0)throw new IOException("无法解码锁屏原图");
    }frame=Directory.GetFiles(staging,"*.png").FirstOrDefault();
   }
   token.ThrowIfCancellationRequested();if(frame==null||!File.Exists(frame))throw new IOException("没有可用的壁纸画面");
   // Crop at source resolution and save lossless PNG; never use the 320px video thumbnail.
   using(var source=new Bitmap(frame)){var crop=CenterCrop(source.Width,source.Height,screen.Width,screen.Height);using(var image=source.Clone(crop,PixelFormat.Format32bppArgb))image.Save(output,ImageFormat.Png);}return output;
  }catch{if(File.Exists(output))File.Delete(output);throw;}
  finally{foreach(string file in Directory.GetFiles(staging))File.Delete(file);Directory.Delete(staging);}
 }
 public static string ApplyImage(string file,CancellationToken token){
  const string script=@"$ErrorActionPreference='Stop'
[Console]::OutputEncoding=New-Object System.Text.UTF8Encoding($false)
try {
 Add-Type -AssemblyName System.Runtime.WindowsRuntime
 $type=[Windows.System.UserProfile.UserProfilePersonalizationSettings,Windows.System.UserProfile,ContentType=WindowsRuntime]
 $null=[Windows.System.UserProfile.LockScreen,Windows.System.UserProfile,ContentType=WindowsRuntime]
 $null=[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]
 $method=[System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {$_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'} | Select-Object -First 1
 function Await($operation,$resultType){$task=$method.MakeGenericMethod($resultType).Invoke($null,@($operation));$task.GetAwaiter().GetResult()}
 $file=Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($env:SCENORA_LOCK_IMAGE)) ([Windows.Storage.StorageFile])
 $ok=$false
 if($type::IsSupported()){try{$ok=Await ($type::Current.TrySetLockScreenImageAsync($file)) ([bool])}catch{}}
 if(-not $ok){
  $action=[Windows.System.UserProfile.LockScreen]::SetImageFileAsync($file)
  $awaiter=[System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {$_.Name -eq 'AsTask' -and -not $_.IsGenericMethod -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction'} | Select-Object -First 1
  $null=$awaiter.Invoke($null,@($action)).GetAwaiter().GetResult()
  if([Windows.System.UserProfile.LockScreen]::OriginalImageFile.LocalPath -ne $env:SCENORA_LOCK_IMAGE){throw 'Windows 未能确认锁屏图片设置成功'}
 }
 Write-Output 'OK'
} catch {Write-Output $_.Exception.Message;exit 1}";
  using(var process=new Process{StartInfo=new ProcessStartInfo{FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"System32","WindowsPowerShell","v1.0","powershell.exe"),Arguments="-NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(script)),UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8}})using(var lifetime=new RendererLifetime()){
   process.StartInfo.EnvironmentVariables["SCENORA_LOCK_IMAGE"]=Path.GetFullPath(file);process.Start();lifetime.Attach(process);var output=process.StandardOutput.ReadToEndAsync();var errors=process.StandardError.ReadToEndAsync();var watch=Stopwatch.StartNew();while(!process.WaitForExit(100)){token.ThrowIfCancellationRequested();if(watch.ElapsedMilliseconds>30000)throw new IOException("Windows 锁屏设置响应超时");}string result=output.Result.Trim();if(process.ExitCode!=0)throw new IOException(string.IsNullOrEmpty(result)?errors.Result:result);return result;
  }
 }
 public void Dispose(){Enabled=false;stop.Cancel();}
}
