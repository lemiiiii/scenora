using System;using System.IO;using System.Linq;using System.Reflection;using System.Threading;using System.Collections.Generic;
class WorkshopDownloadTests {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static WorkshopItem Item(string id){return new WorkshopItem{publishedfileid=id,title="Fixture "+id,tags=new List<WorkshopTag>{new WorkshopTag{tag="Video"}}};}
 [STAThread] static int Main(string[] args){
  if(args.Length==1&&args[0]=="--ui"){System.Windows.Forms.Application.EnableVisualStyles();using(var icon=new System.Drawing.Icon(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Shijing.ico")))System.Windows.Forms.Application.Run(new WorkshopForm(icon));WorkshopDownloads.Shared.Dispose();return 0;}
  if(args.Length==2&&args[0]=="--probe") {using(var client=new WorkshopClient()){var items=client.DetailsAsync(new[]{args[1]},CancellationToken.None).GetAwaiter().GetResult();foreach(var item in items)Console.WriteLine(item.publishedfileid+" | "+item.title+" | video="+item.Video+" | direct="+item.Direct);return items.Count==1?0:1;}}
  if(args.Length==3&&args[0]=="--live") {string temp=Path.Combine(Path.GetTempPath(),"Scenora-live-"+Guid.NewGuid().ToString("N"));try{using(var downloads=new WorkshopDownloads(new CatalogStore(temp),args[2])){downloads.Enqueue(Item(args[1]),false);if(!downloads.Completion.Wait(30000)){downloads.CancelAll();downloads.Completion.Wait(5000);}Console.WriteLine(downloads.Status);Console.WriteLine(downloads.Transcript);}}finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}return 0;}

  if(args.Contains("-app")){string id=args[Array.IndexOf(args,"-pubfile")+1],dir=args[Array.IndexOf(args,"-dir")+1];Console.WriteLine("backend started");if(id=="3"){Thread.Sleep(30000);return 0;}Thread.Sleep(300);if(id=="2")return 7;File.WriteAllText(Path.Combine(dir,"project.json"),"{\"file\":\"original.mp4\",\"type\":\"video\"}");File.WriteAllBytes(Path.Combine(dir,"original.mp4"),new byte[]{1,2,3,4});return 0;}
  string root=Path.Combine(Path.GetTempPath(),"Scenora-workshop-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
  try {
   string project=Path.Combine(root,"project");Directory.CreateDirectory(project);File.WriteAllBytes(Path.Combine(root,"outside.mp4"),new byte[]{1});File.WriteAllText(Path.Combine(project,"project.json"),"{\"file\":\"../outside.mp4\"}");Check(WorkshopClient.ProjectVideo(project)==null,"reject project path traversal");
   bool invalid=false;try{WorkshopDownloads.Arguments("1 -app 2",root,false);}catch(ArgumentException){invalid=true;}Check(invalid,"reject injected workshop ID");
   var store=new CatalogStore(Path.Combine(root,"catalog"));using(var downloads=new WorkshopDownloads(store,Assembly.GetExecutingAssembly().Location)){
    Check(downloads.Enqueue(Item("1"),false),"enqueue original video");Check(!downloads.Enqueue(Item("1"),false),"deduplicate active queue");Check(downloads.Completion.Wait(10000),"background queue completes");Check(store.Read().Entries.Count(store.Cached)==1,"import downloaded original");Check(File.ReadAllBytes(store.LocalPath(store.Read().Entries.First())).SequenceEqual(new byte[]{1,2,3,4}),"preserve original bytes");
    downloads.Enqueue(Item("1"),false);downloads.Completion.Wait();Check(store.Read().Entries.Count(store.Cached)==1,"skip already cached item");
    downloads.Enqueue(Item("2"),false);downloads.Completion.Wait();Check(downloads.Status.StartsWith("下载失败")&&store.Read().Entries.Count(store.Cached)==1,"failed backend never imports partial result");
    downloads.Enqueue(Item("3"),false);Thread.Sleep(600);downloads.CancelAll();Check(downloads.Completion.Wait(5000)&&downloads.PendingCount==0,"cancel terminates owned downloader");
    Check(!Directory.GetDirectories(Path.Combine(store.Root,"steam-downloads")).Any(),"clean job staging after success failure cancellation");
   }
   Console.WriteLine("ALL_WORKSHOP_DOWNLOAD_TESTS_PASS");return 0;
  }finally{Directory.Delete(root,true);}
 }
}
