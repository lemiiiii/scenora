using System;using System.IO;using System.Threading.Tasks;using System.Windows.Forms;using Microsoft.Web.WebView2.Core;using Microsoft.Web.WebView2.WinForms;
class SceneRecoveryTests {
 [STAThread]static void Main(string[] args){if(args.Length!=1){Console.WriteLine("Usage: SceneRecoveryTests <local.mpkg>");Environment.ExitCode=2;return;}Application.EnableVisualStyles();var root=new Form{Opacity=0,ShowInTaskbar=false};root.Shown+=async delegate{try{
 // Force the documented shared-profile/options conflict while retaining a live controller.
 using(var occupying=new WebView2()){root.Controls.Add(occupying);var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(CatalogStore.DefaultRoot,"scene-test-profile"),new CoreWebView2EnvironmentOptions {AdditionalBrowserArguments="--disable-background-timer-throttling"});await occupying.EnsureCoreWebView2Async(env);
 using(var scene=new SceneSurface()){await scene.LoadScene(args[0],false);string diagnostics=File.ReadAllText(Path.Combine(CatalogStore.DefaultRoot,"diagnostics","scene-last.json"));if(!diagnostics.Contains("isolated browser profile"))throw new Exception("Recovery was not exercised");long before=await scene.CountDraws();await Task.Delay(500);if(await scene.CountDraws()<=before)throw new Exception("Recovered scene stalled");Console.WriteLine("PASS invalid controller state recovers with isolated profile while existing controller remains alive");}}
 using(var player=new Player(Console.WriteLine,delegate{})){
 SceneSurface.OriginalEffects=true;player.Play(args[0]);await Task.Delay(50);
 SceneSurface.OriginalEffects=false;player.Play(args[0]);await player.WaitForReadyAsync(args[0]);
 var active=(SceneSurface)typeof(Player).GetField("scene",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(player);
 if(active.UsesOriginalEffects)throw new Exception("Rapid mode toggle retained stale incoming renderer");
 Console.WriteLine("PASS rapid original-mode toggle replaces pending renderer");}
 }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}finally{root.Close();}};Application.Run(root);}
}
