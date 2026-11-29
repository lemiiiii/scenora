using System;using System.IO;using System.Linq;using System.Drawing;using System.Threading;using System.Web.Script.Serialization;
class LockScreenTests {
 static void Check(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static void Main(string[] args){
  Check(LockScreenWallpaper.CenterCrop(3840,2160,2560,1440)==new Rectangle(0,0,3840,2160),"matching aspect keeps original resolution");
  Check(LockScreenWallpaper.CenterCrop(1080,1920,2560,1440)==new Rectangle(0,656,1080,608),"portrait is center cropped without distortion or bars");
  Check(LockScreenWallpaper.CenterCrop(3440,1440,2560,1440)==new Rectangle(440,0,2560,1440),"ultrawide keeps largest centered 16:9 area");
  string root=Path.Combine(Path.GetTempPath(),"scenora-lock-test-"+Guid.NewGuid().ToString("N"));
  try{var store=new CatalogStore(root);string file=Path.Combine(root,"source.png");using(var bitmap=new Bitmap(80,60)){using(var g=Graphics.FromImage(bitmap))g.Clear(Color.CornflowerBlue);bitmap.Save(file);}
   store.Execute(new CatalogRequest{Action="import",Path=file});var entry=store.Read().Entries.Single();string path=store.LocalPath(entry);Check(!LockScreenWallpaper.Eligible(store,entry,path.ToUpperInvariant()),"current desktop excluded case-insensitively");Check(LockScreenWallpaper.Eligible(store,entry,"different.mp4"),"alternate local image eligible");
   string generated=LockScreenWallpaper.CreateImage(store,entry,Path.Combine(root,"generated"),new Size(1600,900),CancellationToken.None);using(var image=Image.FromFile(generated)){Check(image.Width==80&&image.Height==45,"original-size lossless frame uses center cover");}File.Delete(path);Check(!LockScreenWallpaper.Eligible(store,entry,"different.mp4"),"missing cached wallpaper excluded");
  }finally{Directory.Delete(root,true);}
  if(args.Contains("--live")){
   var store=new CatalogStore();var active=new JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(File.ReadAllText(Path.Combine(store.Root,"active.json")));string current=Convert.ToString(active["path"]);
   var selected=store.Read().Entries.First(e=>LockScreenWallpaper.Eligible(store,e,current)&&CatalogStore.IsVideoPath(e.FileName));string folder=Path.Combine(store.Root,"lockscreen");string image=LockScreenWallpaper.CreateImage(store,selected,folder,System.Windows.Forms.Screen.PrimaryScreen.Bounds.Size,CancellationToken.None);
   Check(LockScreenWallpaper.ApplyImage(image,CancellationToken.None).Trim()=="OK","Windows accepted alternate wallpaper as lock screen");store.WriteJson(Path.Combine(folder,"state.json"),new LockScreenRecord{Id=selected.Id,Title=selected.Title,File=image});Console.WriteLine("LOCK_SCREEN_TITLE "+selected.Title);
  }
 }
}
