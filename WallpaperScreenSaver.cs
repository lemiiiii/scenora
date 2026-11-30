using System;using System.IO;using System.Linq;using System.Drawing;using System.Diagnostics;using System.Runtime.InteropServices;using System.Windows.Forms;

// An application screensaver: never changes Windows lock/password policy or desktop parenting.
sealed class WallpaperScreenSaver : Form {
 [StructLayout(LayoutKind.Sequential)]struct InputInfo {public uint Size,Time;}
 [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref InputInfo info);
 public static uint InputStamp(){var info=new InputInfo{Size=8};return GetLastInputInfo(ref info)?info.Time:unchecked((uint)Environment.TickCount);}
 public static uint IdleMilliseconds {get{return unchecked((uint)Environment.TickCount-InputStamp());}}
 public static string[] Candidates(CatalogStore store,string desktop){return store.Read().Entries.Where(e=>!e.Disliked&&store.Cached(e)).Select(store.LocalPath).Where(p=>!string.Equals(p,desktop,StringComparison.OrdinalIgnoreCase)).ToArray();}
 readonly string path;readonly Timer input=new Timer{Interval=150};readonly RendererLifetime lifetime=new RendererLifetime();
 Process video;SceneSurface scene;uint stamp;bool hiddenCursor;readonly Stopwatch grace=Stopwatch.StartNew();
 public WallpaperScreenSaver(string file){path=file;Text="拾景屏保";BackColor=Color.Black;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;Bounds=Screen.PrimaryScreen.Bounds;KeyPreview=true;
  input.Tick+=delegate{if(grace.ElapsedMilliseconds<750){stamp=InputStamp();return;}if(InputStamp()!=stamp)Close();};
  Shown+=async delegate{
   grace.Restart();stamp=InputStamp();Cursor.Hide();hiddenCursor=true;input.Start();
   try{
    if(CatalogStore.IsScenePath(path)){scene=new SceneSurface{TopMost=true};await scene.LoadScene(path,false);if(IsDisposed)return;scene.TopMost=true;}
    else {video=Process.Start(new ProcessStartInfo{FileName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","mpv.exe"),UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,Arguments="--no-config --wid="+Handle.ToInt64()+" --no-audio --loop-file=inf --image-display-duration=inf --no-osc --no-border --input-default-bindings=no --input-vo-keyboard=no --vo=gpu --gpu-api=d3d11 --hwdec=auto-safe --panscan=1 --keepaspect=yes --video-align-x=0 --video-align-y=0 --cache=no --demuxer-max-bytes=32MiB --demuxer-max-back-bytes=0 --show-in-taskbar=no -- \""+path+"\""});lifetime.Attach(video);}
   }catch(Exception ex){if(!IsDisposed){Close();MessageBox.Show("屏保启动失败："+ex.Message,"拾景");}}
  };
 }
 protected override void Dispose(bool disposing){if(disposing){input.Dispose();if(scene!=null)scene.Dispose();lifetime.Dispose();if(video!=null){try{if(!video.HasExited)video.Kill();}catch{}video.Dispose();}if(hiddenCursor){Cursor.Show();hiddenCursor=false;}}base.Dispose(disposing);}
}
