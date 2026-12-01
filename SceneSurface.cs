using System;using System.IO;using System.Drawing;using System.Diagnostics;using System.Threading.Tasks;using System.Windows.Forms;using Microsoft.Web.WebView2.Core;using Microsoft.Web.WebView2.WinForms;
public sealed class SceneSurface:Form {
 public static bool OriginalEffects;
 public readonly bool UsesOriginalEffects=OriginalEffects;
 string lastHealth="",diagnosticTail="";
 internal static string RenderQuery(bool original,string path){return original?"&clean=0&original=1&showui&bgfx&bars":"&clean=1"+PropertyQuery(path);}
 void RecordDiagnostic(string value){diagnosticTail=(diagnosticTail+value);if(diagnosticTail.Length>12000)diagnosticTail=diagnosticTail.Substring(diagnosticTail.Length-12000);}
 void SaveDiagnostic(string outcome){try{string dir=Path.Combine(CatalogStore.DefaultRoot,"diagnostics");Directory.CreateDirectory(dir);string json=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new {time=DateTime.UtcNow,package=Path.GetFileName(package),original=UsesOriginalEffects,outcome=outcome,health=lastHealth,details=diagnosticTail});File.WriteAllText(Path.Combine(dir,"scene-last.json"),json);if(outcome!="ready")File.WriteAllText(Path.Combine(dir,"scene-last-failure.json"),json);}catch(IOException){}catch(UnauthorizedAccessException){}}
 WebView2 web=new WebView2 {Dock=DockStyle.Fill,DefaultBackgroundColor=Color.Black};readonly Timer maintain=new Timer {Interval=1000};public IntPtr Host;public long Draws;string package,staging;bool closing;
 [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]static extern bool CreateHardLink(string name,string existing,IntPtr reserved);
 static bool recoveryCleanupStarted;static Task<CoreWebView2Environment> sharedEnvironment;static int surfaces;static readonly Timer releaseEnvironment=new Timer {Interval=30000};
 static SceneSurface(){releaseEnvironment.Tick+=delegate{releaseEnvironment.Stop();if(surfaces==0)sharedEnvironment=null;};}
 static Task<CoreWebView2Environment> EnvironmentAsync(){releaseEnvironment.Stop();if(sharedEnvironment==null||sharedEnvironment.IsFaulted||sharedEnvironment.IsCanceled)sharedEnvironment=CreateEnvironmentAsync();return sharedEnvironment;}
 static async Task<CoreWebView2Environment> CreateEnvironmentAsync(){if(!recoveryCleanupStarted){recoveryCleanupStarted=true;await Task.Run((Action)PruneRecoveryProfiles);}return await CreateEnvironmentAsync(false);}
 static async Task<CoreWebView2Environment> CreateEnvironmentAsync(bool recovery){
 // Diagnostic executables must not share a live application's browser profile.
 string profileName=string.Equals(Path.GetFileName(Application.ExecutablePath),"Shijing.exe",StringComparison.OrdinalIgnoreCase)?"scene-profile":"scene-test-profile";
 string profile=Path.Combine(CatalogStore.DefaultRoot,recovery?"scene-recovery-"+Guid.NewGuid().ToString("N"):profileName);
 FileStream owner=null;if(recovery){Directory.CreateDirectory(profile);owner=new FileStream(Path.Combine(profile,".scenora-owner"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
 CoreWebView2Environment env;
 try{env=await CoreWebView2Environment.CreateAsync(null,profile,new CoreWebView2EnvironmentOptions {AdditionalBrowserArguments="--disable-backgrounding-occluded-windows --disable-renderer-backgrounding --disable-background-timer-throttling --disable-features=CalculateNativeWinOcclusion"});}catch{if(owner!=null){owner.Dispose();CleanupRecoveryProfile(profile);}throw;}
 env.BrowserProcessExited+=delegate{if(recovery){owner.Dispose();CleanupRecoveryProfile(profile);}if(sharedEnvironment!=null&&sharedEnvironment.Status==TaskStatus.RanToCompletion&&object.ReferenceEquals(sharedEnvironment.Result,env))sharedEnvironment=null;};return env;
 }
 static void PruneRecoveryProfiles(){
 try{string root=Path.GetFullPath(CatalogStore.DefaultRoot);
 foreach(string path in Directory.GetDirectories(root,"scene-recovery-*")){
  if(!string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)),root,StringComparison.OrdinalIgnoreCase))continue;
  string marker=Path.Combine(path,".scenora-owner");if(!File.Exists(marker))continue;
  try{using(var free=new FileStream(marker,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}Directory.Delete(path,true);}catch(IOException){}catch(UnauthorizedAccessException){}
 }}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static async void CleanupRecoveryProfile(string profile){
 string root=Path.GetFullPath(CatalogStore.DefaultRoot).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
 string resolved=Path.GetFullPath(profile);
 if(!resolved.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(resolved).StartsWith("scene-recovery-",StringComparison.Ordinal))return;
 for(int i=0;i<3;i++){await Task.Delay(1000);try{if(Directory.Exists(resolved))Directory.Delete(resolved,true);return;}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
 internal static bool InvalidControllerState(Exception error){for(var e=error;e!=null;e=e.InnerException)if(e.HResult==unchecked((int)0x8007139F))return true;return false;}
 void CheckAlive(){if(closing||IsDisposed)throw new OperationCanceledException("场景加载已取消。");}
 async Task<CoreWebView2Environment> InitializeController(){
 for(int attempt=0;;attempt++){
  CheckAlive();loadStage="创建浏览器环境";var environmentTask=EnvironmentAsync();
  try{var env=await environmentTask;CheckAlive();loadStage="创建场景控制器";await web.EnsureCoreWebView2Async(env);CheckAlive();return env;}
  catch(Exception e){
   if(attempt!=0||closing||IsDisposed||!InvalidControllerState(e))throw;
   // A failed controller cannot be initialized again. Recreate only the incoming
   // surface's browser; the current desktop remains alive throughout recovery.
   Controls.Remove(web);web.Dispose();web=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=Color.Black};Controls.Add(web);
   RecordDiagnostic(" Controller state invalid; retrying with isolated browser profile. ");
   sharedEnvironment=CreateEnvironmentAsync(true);
  }
  await Task.Delay(200);CheckAlive();
 }
 }
 public SceneSurface(){surfaces++;Text="Shijing-Scene";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;BackColor=Color.Black;Bounds=Screen.PrimaryScreen.Bounds;Controls.Add(web);maintain.Tick+=delegate{if(Host!=IntPtr.Zero){DesktopHost.KeepBehindIcons(Handle,Host);DesktopHost.HideTaskbarEntry(Handle);}};}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x080000A0;return p;}}
 protected override bool ShowWithoutActivation {get{return true;}}
 internal static string PropertyQuery(string path) {
 string settings=Path.Combine(CatalogStore.DefaultRoot,"scene-settings",Path.GetFileNameWithoutExtension(path)+".json");
 if(!File.Exists(settings))return "";
 try {
  var values=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,bool>>(File.ReadAllText(settings));
  if(values==null||values.Count>256)return "";
  var pairs=new System.Collections.Generic.List<string>();
  foreach(var pair in values){if(!System.Text.RegularExpressions.Regex.IsMatch(pair.Key,@"^[a-zA-Z0-9_]{1,200}$"))return "";pairs.Add(pair.Key+"="+(pair.Value?"true":"false"));}
  return "&props="+Uri.EscapeDataString(string.Join(",",pairs));
 }catch(IOException){return "";}catch(ArgumentException){return "";}
 }
 public async Task LoadScene(string path,bool desktop=true,Action beforeReveal=null){
 try{await LoadSceneCore(path,desktop,beforeReveal);}catch(Exception e){SaveDiagnostic(e.Message);throw new IOException("场景加载失败（"+loadStage+"）："+e.Message,e);}
 }
 string loadStage="创建窗口";
 async Task LoadSceneCore(string path,bool desktop,Action beforeReveal){package=Path.GetFullPath(path);Opacity=0.01;Show();var env=await InitializeController();CheckAlive();loadStage="配置场景";var core=web.CoreWebView2;
 core.WebResourceResponseReceived+=delegate(object sender,CoreWebView2WebResourceResponseReceivedEventArgs args){if(args.Response.StatusCode>=400)RecordDiagnostic(" HTTP "+args.Response.StatusCode+" "+new Uri(args.Request.Uri).AbsolutePath);};await core.CallDevToolsProtocolMethodAsync("Runtime.enable","{}");core.GetDevToolsProtocolEventReceiver("Runtime.exceptionThrown").DevToolsProtocolEventReceived+=delegate(object sender,CoreWebView2DevToolsProtocolEventReceivedEventArgs args){RecordDiagnostic(args.ParameterObjectAsJson);};
 core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.IsStatusBarEnabled=false;core.Settings.IsWebMessageEnabled=false;core.IsMuted=true;
 core.PermissionRequested+=delegate(object s,CoreWebView2PermissionRequestedEventArgs e){e.State=CoreWebView2PermissionState.Deny;};core.NewWindowRequested+=delegate(object s,CoreWebView2NewWindowRequestedEventArgs e){e.Handled=true;};
 staging=Path.Combine(@"E:\ShijingWallpapers","scene-session-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(staging);string linked=Path.Combine(staging,"current.mpkg");await Task.Run(delegate{if(!CreateHardLink(linked,package,IntPtr.Zero))File.Copy(package,linked);});if(closing||IsDisposed){File.Delete(linked);Directory.Delete(staging);throw new IOException("场景加载已取消。");}core.SetVirtualHostNameToFolderMapping("package.shijing.local",staging,CoreWebView2HostResourceAccessKind.Allow);
 core.SetVirtualHostNameToFolderMapping("scene.shijing.local",Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","scene"),CoreWebView2HostResourceAccessKind.DenyCors);
 core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
 core.WebResourceRequested+=delegate(object s,CoreWebView2WebResourceRequestedEventArgs e){Uri u;if(!Uri.TryCreate(e.Request.Uri,UriKind.Absolute,out u))return;if(u.Scheme=="https"&&(u.Host=="scene.shijing.local"||u.Host=="package.shijing.local")||u.Scheme=="blob"||u.Scheme=="data")return;e.Response=env.CreateWebResourceResponse(new MemoryStream(),403,"Forbidden","Content-Type: text/plain");};
 core.NavigationStarting+=delegate(object s,CoreWebView2NavigationStartingEventArgs e){if(!e.Uri.StartsWith("https://scene.shijing.local/"))e.Cancel=true;};
 await core.AddScriptToExecuteOnDocumentCreatedAsync("window.shijingDraws=0;for(const C of [window.WebGLRenderingContext,window.WebGL2RenderingContext])if(C)for(const n of ['drawArrays','drawElements']){const f=C.prototype[n];C.prototype[n]=function(...a){const r=f.apply(this,a);window.shijingDraws++;return r;};}");
 loadStage="等待场景首帧";core.Navigate("https://scene.shijing.local/demo.html?embed=1&noui=1&audio=0&fps=30&fit=cover&pkgurl="+Uri.EscapeDataString("https://package.shijing.local/current.mpkg")+RenderQuery(UsesOriginalEffects,package));
 long firstDraw=-1;var clock=Stopwatch.StartNew();while(clock.ElapsedMilliseconds<45000){await Task.Delay(200);if(closing||IsDisposed)throw new IOException("场景加载已取消。");string count=await core.ExecuteScriptAsync("String(window.shijingDraws||([...document.querySelectorAll('video')].some(v=>v.readyState>=2&&v.currentTime>0)?2:0))");long n;if(long.TryParse(count.Trim('"'),out n)&&n>1){if(firstDraw<0){firstDraw=clock.ElapsedMilliseconds;continue;}if(clock.ElapsedMilliseconds-firstDraw<600)continue;
 lastHealth=await core.ExecuteScriptAsync("JSON.stringify(window.scenoraReadHealth ? window.scenoraReadHealth() : {ok:[...document.querySelectorAll('video')].some(v=>v.readyState>=2&&v.currentTime>0),reason:'等待场景资源'})");
 var health=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<string>(lastHealth));
 if(health==null||!health.ContainsKey("ok")||!object.Equals(health["ok"],true))continue;
 RecordDiagnostic(await core.ExecuteScriptAsync("JSON.stringify({errors:window.__mpwScriptErrs,log:window.__mpwBootLogTail})"));
 SaveDiagnostic("ready");
 loadStage="挂载桌面与渐变";Draws=n;if(beforeReveal!=null)beforeReveal();Hide();Opacity=1;
 if(desktop){Host=DesktopHost.Attach(Handle,0);var fade=Stopwatch.StartNew();while(fade.ElapsedMilliseconds<450){if(closing||IsDisposed)throw new IOException("场景切换已取消。");double t=Math.Min(1,fade.ElapsedMilliseconds/450.0);DesktopHost.SetOpacity(Handle,(byte)(255*t*t*(3-2*t)));await Task.Delay(16);}DesktopHost.SetOpacity(Handle,255);maintain.Start();}else Show();return;}}
 RecordDiagnostic(await core.ExecuteScriptAsync("JSON.stringify({draws:window.shijingDraws,health:window.scenoraReadHealth?.(),errors:window.__mpwScriptErrs,log:window.__mpwBootLogTail})"));
 throw new IOException("场景在 45 秒内未能显示完整主体或加载纹理，已保留上一张壁纸。可在设置中开启‘MPKG 原始效果模式’后重试；诊断记录位于壁纸目录 diagnostics/scene-last-failure.json。");
 }
 public void SuspendPlacement(){maintain.Stop();}
 public void ResumePlacement(){if(!closing&&Host!=IntPtr.Zero)maintain.Start();}
 public async Task SavePreview(string file){Directory.CreateDirectory(Path.GetDirectoryName(file));using(var output=File.Create(file))await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,output);}
 public async Task<long> CountDraws(){string count=await web.CoreWebView2.ExecuteScriptAsync("String(window.shijingDraws||0)");return long.Parse(count.Trim('"'));}
 protected override void Dispose(bool disposing){if(disposing&&!closing){closing=true;surfaces--;if(surfaces==0)releaseEnvironment.Start();maintain.Dispose();web.Dispose();if(staging!=null){try{File.Delete(Path.Combine(staging,"current.mpkg"));Directory.Delete(staging);}catch(IOException){}}}base.Dispose(disposing);}
}
