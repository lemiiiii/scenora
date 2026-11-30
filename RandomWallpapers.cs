using System;using System.IO;using System.Linq;using System.Drawing;using System.Collections.Generic;using System.Threading;using System.Threading.Tasks;using Forms=System.Windows.Forms;

public sealed class RandomCandidate {public QuarkEntry Entry;public string Share,Folder;public string Key{get{return QuarkSources.SourceKey(Share,Entry.fid);}}}
public static class RandomSelection {
 public static string[] ExcludedSources(WallpaperCatalog catalog){return catalog.SeenKeys.Concat(catalog.Entries.Select(e=>e.SourceKey)).Where(k=>!string.IsNullOrEmpty(k)).Distinct().ToArray();}
 public static bool CanConfirm(RandomCandidate[] choices,int pending){return pending==0&&choices!=null&&choices.Length==5&&choices.All(c=>c!=null&&c.Entry!=null&&Eligible(c.Entry))&&choices.Select(c=>c.Key).Distinct().Count()==5;}
 public static bool Eligible(QuarkEntry e){return !e.dir&&(e.IsImage||e.IsVideo||e.IsPackage);}
 public static async Task<Bitmap> LoadPreviewAsync(QuarkDirectoryClient client,CatalogStore store,RandomCandidate choice,CancellationToken token){
  if(!choice.Entry.IsPackage)return await client.LoadArtworkAsync(choice.Entry,token);
  var known=store.Read().Entries.FirstOrDefault(e=>e.SourceKey==choice.Key);
  if(known!=null){string cached=await ThumbnailStore.EnsureAsync(store,known,token);if(cached!=null)return await Task.Run(()=>{using(var source=Image.FromFile(cached))return new Bitmap(source);},token);}
  var rows=await client.ListAsync(choice.Folder,token);
  var live=rows.FirstOrDefault(e=>e.fid==choice.Entry.fid);if(live==null||!live.IsPackage)throw new IOException("来源 MPKG 已不存在，请重新抽选。");
  // File authorization belongs to the session that listed it, not the sampler session.
  var cover=PackageCover(live,rows);
  if(cover!=null){try{return await client.LoadArtworkAsync(cover,token);}catch(IOException){token.ThrowIfCancellationRequested();}catch(System.Net.Http.HttpRequestException){token.ThrowIfCancellationRequested();}}
  if(!string.IsNullOrEmpty(live.big_thumbnail)||!string.IsNullOrEmpty(live.thumbnail)||!string.IsNullOrEmpty(live.preview_url)){try{return await client.LoadArtworkAsync(live,token);}catch(IOException){token.ThrowIfCancellationRequested();}catch(System.Net.Http.HttpRequestException){token.ThrowIfCancellationRequested();}}
  return await client.LoadPackageCoverAsync(live,token);
 }
 public static QuarkEntry PackageCover(QuarkEntry package,IEnumerable<QuarkEntry> rows){
  var images=rows.Where(e=>e.IsImage).ToList();string name=Path.GetFileNameWithoutExtension(package.file_name);
  return images.FirstOrDefault(e=>Path.GetFileNameWithoutExtension(e.file_name).Equals(name,StringComparison.OrdinalIgnoreCase))
   ??images.FirstOrDefault(e=>new[]{"预览图","预览","封面","preview","cover","thumbnail"}.Contains(Path.GetFileNameWithoutExtension(e.file_name).ToLowerInvariant()))
   ??(images.Count==1?images[0]:null);
 }

 }

// Balance visits among directory branches without enumerating the whole library.
public sealed class RandomBranchRotation {
 readonly object sync=new object();readonly Dictionary<string,long> visits=new Dictionary<string,long>();readonly Random random=new Random(Guid.NewGuid().GetHashCode());
 public int Choose(string folder,IList<QuarkEntry> branches){lock(sync){long least=long.MaxValue;var options=new List<int>();for(int i=0;i<branches.Count;i++){long count;visits.TryGetValue(folder+"/"+branches[i].fid,out count);if(count<least){least=count;options.Clear();}if(count==least)options.Add(i);}int chosen=options[random.Next(options.Count)];visits[folder+"/"+branches[chosen].fid]=least+1;return chosen;}}
}
public sealed class RandomPreviewHistory {
 readonly string file;readonly object sync=new object();readonly List<string> keys;
 public RandomPreviewHistory(string path){file=path;try{keys=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<List<string>>(File.ReadAllText(file))??new List<string>();}catch{keys=new List<string>();}}
 public string[] Read(){lock(sync)return keys.ToArray();}
 public void Clear(){lock(sync){keys.Clear();Directory.CreateDirectory(Path.GetDirectoryName(file));new CatalogStore().WriteJson(file,keys);}}
 public bool Remember(string key){lock(sync){if(keys.Contains(key))return false;keys.Add(key);if(keys.Count>1000)keys.RemoveRange(0,keys.Count-1000);Directory.CreateDirectory(Path.GetDirectoryName(file));new CatalogStore().WriteJson(file,keys);return true;}}
}

// Each draw starts at the root and randomly follows directory/file branches.
// Only directories encountered on these paths are read; there is no pre-scanned candidate pool.
public sealed class RandomPathSampler : IDisposable {
 readonly string share;readonly Random random;readonly QuarkDirectoryClient client;
 readonly Func<string,CancellationToken,Task<List<QuarkEntry>>> read;
 readonly RandomBranchRotation rotation;
 readonly Dictionary<string,List<QuarkEntry>> directories=new Dictionary<string,List<QuarkEntry>>();
 public RandomPathSampler(string source,Random rng=null,Func<string,CancellationToken,Task<List<QuarkEntry>>> reader=null,RandomBranchRotation balance=null){share=source;rotation=balance;QuarkSources.ValidateShare(source);random=rng??new Random(Guid.NewGuid().GetHashCode());if(reader==null){client=new QuarkDirectoryClient(source);read=client.ListAsync;}else read=reader;}
 public async Task<RandomCandidate> DrawAsync(IEnumerable<string> excluded,CancellationToken token,Action<string> report){
  using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(token)){timeout.CancelAfter(120000);var result=await Walk(share==QuarkSources.NewShare?QuarkSources.NewRoot:QuarkDirectoryClient.LibraryId,0,new HashSet<string>(),new HashSet<string>(excluded),timeout.Token,report);if(result==null)throw new IOException("没有找到未抽过的图片、视频或 MPKG，可换库或清空近期抽选记录。");return result;}
 }
 async Task<RandomCandidate> Walk(string folder,int depth,HashSet<string> visited,HashSet<string> excluded,CancellationToken token,Action<string> report){
  token.ThrowIfCancellationRequested();if(depth>64||!visited.Add(folder))return null;
  List<QuarkEntry> rows;if(!directories.TryGetValue(folder,out rows)){report("沿随机路径读取第 "+(depth+1)+" 层目录……");rows=QuarkSources.Visible(share,folder,await read(folder,token));directories[folder]=rows;}
  var branches=rows.Where(e=>e.dir||RandomSelection.Eligible(e)&&!excluded.Contains(QuarkSources.SourceKey(share,e.fid))).ToList();
  while(branches.Count>0){token.ThrowIfCancellationRequested();int i=rotation==null?random.Next(branches.Count):rotation.Choose(folder,branches);var entry=branches[i];branches.RemoveAt(i);
   if(!entry.dir)return new RandomCandidate{Entry=entry,Share=share,Folder=folder};
   var found=await Walk(entry.fid,depth+1,visited,excluded,token,report);if(found!=null)return found;
  }return null;
 }
 public void Dispose(){if(client!=null)client.Dispose();}
}

public sealed class ParallelRandomPaths : IDisposable {
 readonly RandomPathSampler[] samplers;readonly string[] reserved;readonly SemaphoreSlim[] gates;readonly object sync=new object();
 static readonly Dictionary<string,RandomBranchRotation> rotations=new Dictionary<string,RandomBranchRotation>();static readonly Dictionary<string,RandomPreviewHistory> histories=new Dictionary<string,RandomPreviewHistory>();static readonly object sharedSync=new object();
 readonly RandomPreviewHistory history;
 static RandomPathSampler[] Workers(string share){lock(sharedSync){if(!rotations.ContainsKey(share))rotations[share]=new RandomBranchRotation();return Enumerable.Range(0,5).Select(i=>new RandomPathSampler(share,balance:rotations[share])).ToArray();}}
 public ParallelRandomPaths(string share):this(Workers(share)){lock(sharedSync){if(!histories.ContainsKey(share))histories[share]=new RandomPreviewHistory(Path.Combine(CatalogStore.DefaultRoot,"random-history",share+".json"));history=histories[share];}}
 public ParallelRandomPaths(RandomPathSampler[] workers){samplers=workers;reserved=new string[workers.Length];gates=workers.Select(w=>new SemaphoreSlim(1,1)).ToArray();}
 public void ClearHistory(){if(history!=null)history.Clear();}
 public void Reset(){lock(sync)Array.Clear(reserved,0,reserved.Length);}
 public async Task<RandomCandidate> DrawAsync(int slot,IEnumerable<string> excluded,CancellationToken token,Action<string> report){
  await gates[slot].WaitAsync(token);
  try{var avoid=new HashSet<string>(excluded);while(true){token.ThrowIfCancellationRequested();if(history!=null)avoid.UnionWith(history.Read());lock(sync){foreach(string key in reserved)if(key!=null)avoid.Add(key);}
    var candidate=await samplers[slot].DrawAsync(avoid,token,report);
    // Reserve after the asynchronous read. Only this short in-memory operation is serialized.
    lock(sync){token.ThrowIfCancellationRequested();if(reserved.Contains(candidate.Key)||(history!=null&&!history.Remember(candidate.Key))){avoid.Add(candidate.Key);continue;}reserved[slot]=candidate.Key;return candidate;}
   }
  }finally{gates[slot].Release();}
 }
 public void Dispose(){foreach(var sampler in samplers)sampler.Dispose();}
}

// The download belongs to the application, not to the selection dialog.
public static class RandomWallpaperDownloads {
 public static readonly SemaphoreSlim BatchGate=new SemaphoreSlim(1,1);
 public static bool Busy {get;private set;}public static string Status="";
 public static Func<List<WallpaperEntry>,string,Task> Apply;
 static readonly CancellationTokenSource stop=new CancellationTokenSource();
 public static void Stop(){stop.Cancel();}
 public static async void Start(RandomCandidate[] selected){
  if(Busy||Apply==null)return;Busy=true;Status="随机壁纸：准备下载五份原文件";
  string stage=Path.Combine(CatalogStore.DefaultRoot,"random-staging-"+Guid.NewGuid().ToString("N"));
  bool acquired=false;
  try{
   await BatchGate.WaitAsync(stop.Token);acquired=true;
   var incoming=await Task.Run(async delegate{
    if(selected.Length!=5||selected.Select(e=>e.Key).Distinct().Count()!=5)throw new IOException("请选择五个不同的壁纸。");
    Directory.CreateDirectory(stage);var entries=new List<WallpaperEntry>();var hashes=new HashSet<string>();
    for(int i=0;i<selected.Length;i++){
     stop.Token.ThrowIfCancellationRequested();var choice=selected[i];int ordinal=i+1;
     using(var client=new QuarkDirectoryClient(choice.Share)){
      var live=(await client.ListAsync(choice.Folder,stop.Token)).FirstOrDefault(e=>e.fid==choice.Entry.fid);
      if(live==null||!RandomSelection.Eligible(live))throw new IOException("来源文件已改变，请重新选择。");
      string part=Path.Combine(stage,i+".part");Status="下载 "+ordinal+" / 5 · "+live.file_name;
      await client.DownloadFileAsync(live,part,stop.Token,null,p=>Status="下载 "+ordinal+" / 5 · "+p+"% · "+live.file_name);
      if(live.IsPackage){string payload=MpkgImporter.ExtractVideo(part,stage,true);if(payload!=part){File.Delete(part);part=payload;live.file_name=Path.GetFileNameWithoutExtension(live.file_name)+Path.GetExtension(payload);}}
      string hash=CatalogStore.HashFile(part);if(!hashes.Add(hash))throw new IOException("选中的文件内容重复，请重新抽选；旧壁纸未删除。");
      string filename=hash+Path.GetExtension(live.file_name).ToLowerInvariant();File.Move(part,Path.Combine(stage,filename));
      entries.Add(new WallpaperEntry{Id=hash,FileName=filename,Title=Path.GetFileNameWithoutExtension(live.file_name),SourceName=live.file_name,SourceKey=choice.Key,SourceUrl=QuarkSources.Url(choice.Share,choice.Folder),Bytes=new FileInfo(Path.Combine(stage,filename)).Length,AddedUtc=DateTime.UtcNow.ToString("o")});
     }
    }return entries;
   });
   stop.Token.ThrowIfCancellationRequested();Status="五份原文件已下载，正在导入并清理旧壁纸";await Apply(incoming,stage);Status="已导入五张随机壁纸，并清理至多五张旧壁纸（优先未喜欢）";
  }catch(OperationCanceledException){Status="随机下载已取消，旧壁纸未删除";}
  catch(Exception e){Status="随机更新未完成："+e.Message;}
  finally{if(acquired)BatchGate.Release();if(Directory.Exists(stage)){foreach(string file in Directory.GetFiles(stage))try{File.Delete(file);}catch(IOException){}try{Directory.Delete(stage);}catch(IOException){}}Busy=false;}
 }
}

sealed class RandomWallpapersForm : StarForm {
 readonly string share;readonly CatalogStore store=new CatalogStore();readonly CancellationTokenSource cancel=new CancellationTokenSource();ParallelRandomPaths sampler;
 bool scanning;int previews;
 readonly RandomCandidate[] choices=new RandomCandidate[5];readonly Forms.PictureBox[] pictures=new CoverPicture[5];readonly Forms.Label[] names=new Forms.Label[5];readonly SoftButton[] rerolls=new SoftButton[5];readonly bool[] ready=new bool[5];
 readonly Forms.Label status=new Forms.Label{Dock=Forms.DockStyle.Fill,AutoEllipsis=true};readonly SoftButton confirm=new SoftButton{Text="确定 · 下载并替换五张",Width=220,Height=40,Accent=true,Enabled=false};readonly SoftButton rescan=new SoftButton{Text="全部重抽",Width=120,Height=40};
 public RandomWallpapersForm(string source,Icon icon){share=source;sampler=new ParallelRandomPaths(share);Icon=icon;Text="拾景 · 随机五张";Size=new Size(1180,480);MinimumSize=new Size(1060,480);StartPosition=Forms.FormStartPosition.CenterParent;BackColor=Theme.Background;Font=new Font("Microsoft YaHei UI",10);
  var layout=new Forms.TableLayoutPanel{Dock=Forms.DockStyle.Fill,Padding=new Forms.Padding(24),RowCount=4,ColumnCount=1};layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,48));layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Percent,100));layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,44));layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,44));Controls.Add(layout);
  layout.Controls.Add(new Forms.Label{Text="随机五张 · 图片、视频与 MPKG",Dock=Forms.DockStyle.Fill,Font=new Font(Font.FontFamily,16,FontStyle.Bold)},0,0);
  var cards=new Forms.TableLayoutPanel{Dock=Forms.DockStyle.Fill,ColumnCount=5,RowCount=1};layout.Controls.Add(cards,0,1);
  for(int i=0;i<5;i++){int slot=i;cards.ColumnStyles.Add(new Forms.ColumnStyle(Forms.SizeType.Percent,20));var shell=new GlassPanel{Dock=Forms.DockStyle.Fill,Padding=new Forms.Padding(4),Margin=new Forms.Padding(5)};var card=new Forms.TableLayoutPanel{Dock=Forms.DockStyle.Fill,RowCount=3,ColumnCount=1,Padding=new Forms.Padding(12),BackColor=Theme.Surface,Margin=new Forms.Padding(5)};card.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Percent,100));card.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,48));card.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,40));pictures[i]=new CoverPicture{Dock=Forms.DockStyle.Fill,SizeMode=Forms.PictureBoxSizeMode.Zoom,BackColor=Theme.Raised};names[i]=new Forms.Label{Dock=Forms.DockStyle.Fill,AutoEllipsis=true,Text="等待抽选"};rerolls[i]=new SoftButton{Text="换一张",Dock=Forms.DockStyle.Fill,Enabled=false};rerolls[i].Click+=async delegate{await Reroll(slot);};card.Controls.Add(pictures[i],0,0);card.Controls.Add(names[i],0,1);card.Controls.Add(rerolls[i],0,2);shell.Controls.Add(card);cards.Controls.Add(shell,i,0);}
  layout.Controls.Add(status,0,2);var actions=new Forms.FlowLayoutPanel{Dock=Forms.DockStyle.Fill};actions.Controls.Add(confirm);actions.Controls.Add(rescan);var clearHistory=new SoftButton{Text="清空近期抽选记录",Width=170,Height=40};clearHistory.Click+=async delegate{if(previews>0||scanning)return;sampler.ClearHistory();await Scan();};actions.Controls.Add(clearHistory);layout.Controls.Add(actions,0,3);
  confirm.Click+=delegate{if(!RandomSelection.CanConfirm(choices,previews)||scanning)return;if(RandomWallpaperDownloads.Busy){status.Text="已有随机下载正在进行，请等待完成。";return;}RandomWallpaperDownloads.Start(choices.ToArray());Close();};rescan.Click+=async delegate{await Scan();};Shown+=async delegate{await Scan();};FormClosed+=delegate{cancel.Cancel();sampler.Dispose();foreach(var p in pictures)if(p.Image!=null)p.Image.Dispose();};
 }
 async Task Scan(){if(scanning||previews>0)return;scanning=true;confirm.Enabled=false;rescan.Enabled=false;foreach(var button in rerolls)button.Enabled=false;Array.Clear(ready,0,5);Array.Clear(choices,0,5);sampler.Reset();
  try{await Task.WhenAll(Enumerable.Range(0,5).Select(Reroll));}
  catch(Exception e){if(!IsDisposed)status.Text="抽选未完成："+e.Message;}
  finally{scanning=false;if(!IsDisposed){rescan.Enabled=previews==0;UpdateConfirmation();}}
 }
 void UpdateConfirmation(){confirm.Enabled=!scanning&&RandomSelection.CanConfirm(choices,previews);if(previews>0||scanning)return;int missing=ready.Count(x=>!x);status.Text=!RandomSelection.CanConfirm(choices,0)?"抽选不足五张，请在失败的卡片点击换一张。":missing==0?"五张封面已就绪；确认后下载原文件，全部成功再替换五张旧壁纸。":missing+" 张封面暂不可用；可以换一张，也可确认下载原文件。全部下载成功后才替换旧壁纸。";}
 async Task Reroll(int slot){previews++;choices[slot]=null;var previous=pictures[slot].Image;pictures[slot].Image=null;if(previous!=null)previous.Dispose();rescan.Enabled=false;ready[slot]=false;confirm.Enabled=false;rerolls[slot].Enabled=false;
  try{
    names[slot].Text="正在随机抽取……";
    var catalog=store.Read();// Catalog entries survive cache deletion: disliked sources remain excluded even after clearing recent draws.
    var excluded=RandomSelection.ExcludedSources(catalog);
    var selected=await sampler.DrawAsync(slot,excluded,cancel.Token,s=>{if(!IsDisposed)names[slot].Text=s;});if(IsDisposed)return;choices[slot]=selected;
   names[slot].Text=choices[slot].Entry.file_name;
   using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel.Token))using(var client=new QuarkDirectoryClient(share)){timeout.CancelAfter(45000);var art=await RandomSelection.LoadPreviewAsync(client,store,choices[slot],timeout.Token);if(IsDisposed){if(art!=null)art.Dispose();return;}pictures[slot].Image=art;ready[slot]=art!=null;if(art==null)names[slot].Text+="\n封面暂不可用 · 仍可下载";}
  }catch(Exception){if(!IsDisposed&&!cancel.IsCancellationRequested)names[slot].Text=choices[slot]==null?"抽选失败，请换一张":choices[slot].Entry.file_name+"\n封面暂不可用 · 仍可下载";}
  finally{previews--;if(!IsDisposed){rescan.Enabled=!scanning&&previews==0;rerolls[slot].Enabled=true;UpdateConfirmation();}}
 }
}
