using System;using System.IO;using System.Threading.Tasks;using System.Windows.Forms;
class SceneSwitchTests {
 [STAThread]static void Main(string[] args){if(args.Length!=2){Console.WriteLine("Usage: SceneSwitchTests <first.mpkg> <second.mpkg>");Environment.ExitCode=2;return;}Application.EnableVisualStyles();var root=new Form{ShowInTaskbar=false,Opacity=0};root.Shown+=async delegate{try{
 string a=Path.GetFullPath(args[0]),b=Path.GetFullPath(args[1]);
 SceneSurface old=null;try{for(int i=0;i<8;i++){var next=new SceneSurface();try{await next.LoadScene(i%2==0?a:b,true,delegate{if(old!=null)old.SuspendPlacement();});}catch{next.Dispose();throw;}if(old!=null)old.Dispose();old=next;long before=await old.CountDraws();await Task.Delay(500);if(await old.CountDraws()<=before)throw new Exception("Scene stalled");Console.WriteLine("PASS switch "+i);}}finally{if(old!=null)old.Dispose();}
 using(var player=new Player(Console.WriteLine,delegate{})){
 for(int i=0;i<6;i++){string path=i%2==0?a:b;player.Play(path);await player.WaitForReadyAsync(path);await Task.Delay(3200);Console.WriteLine("PASS player switch and thumbnail "+i);}
 player.Play(a);await Task.Delay(50);player.Play(b);await player.WaitForReadyAsync(b);Console.WriteLine("PASS superseded scene initialization");
 }
 if(!SceneSurface.InvalidControllerState(new IOException("wrapped",new System.Runtime.InteropServices.COMException("state",unchecked((int)0x8007139F)))))throw new Exception("state error not recognized");
 if(SceneSurface.InvalidControllerState(new IOException("file missing")))throw new Exception("unrelated error retried");
 Console.WriteLine("PASS recovery error classification");
 }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}finally{root.Close();}};Application.Run(root);}
}
