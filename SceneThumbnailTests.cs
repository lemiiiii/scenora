using System;using System.IO;using System.Threading;
class SceneThumbnailTests {
 static void Main(){string root=Path.Combine(Path.GetTempPath(),"ScenoraSceneThumb-"+Guid.NewGuid().ToString("N"));try{
 var store=new CatalogStore(root);var entry=new WallpaperEntry{Id=new string('a',64),FileName="test.mpkg"};
 string path=ThumbnailStore.CachePath(store,entry);if(!path.Contains("-scene-clean-v1-"))throw new Exception("scene cache not versioned");
 Directory.CreateDirectory(Path.Combine(root,"thumbnails"));
 string legacy=Path.Combine(root,"thumbnails",entry.Id+".jpg");File.WriteAllText(legacy,"old scene screenshot");
 string old=Path.Combine(root,"thumbnails",entry.Id+"-cover-v2-"+((int)(WallpaperFraming.ScreenAspect*1000))+".jpg");File.WriteAllText(old,"old cropped screenshot");
 if(ThumbnailStore.EnsureAsync(store,entry,CancellationToken.None).GetAwaiter().GetResult()!=null)throw new Exception("old scene thumbnail reused");
 Console.WriteLine("PASS rejects legacy and pre-clean scene thumbnails");
 File.WriteAllText(path,"new cache");
 if(ThumbnailStore.EnsureAsync(store,entry,CancellationToken.None).GetAwaiter().GetResult()!=path)throw new Exception("clean cache unavailable");
 Console.WriteLine("PASS uses clean scene cache");
 entry.FileName="test.mp4";if(ThumbnailStore.CachePath(store,entry)!=old)throw new Exception("video cache changed");
 Console.WriteLine("PASS video thumbnail cache unchanged");
 }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}finally{if(Directory.Exists(root))Directory.Delete(root,true);}}
}
