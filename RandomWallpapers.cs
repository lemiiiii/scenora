using System;using System.IO;using System.Linq;using System.Drawing;using System.Collections.Generic;using System.Threading;using System.Threading.Tasks;using Forms=System.Windows.Forms;

public sealed class RandomCandidate {public QuarkEntry Entry;public string Share,Folder;public string Key{get{return QuarkSources.SourceKey(Share,Entry.fid);}}}
public static class RandomSelection {
 public static bool Eligible(QuarkEntry e){return !e.dir&&!e.IsPackage&&(e.IsImage||e.IsVideo);}
 public static RandomCandidate Pick(IEnumerable<RandomCandidate> pool,IEnumerable<string> excluded,Random random){var keys=new HashSet<string>(excluded);var available=pool.Where(e=>!keys.Contains(e.Key)).ToArray();if(available.Length==0)throw new IOException("没有其他可选壁纸，请重新扫描来源库。");return available[random.Next(available.Length)];}
 public static async Task<List<RandomCandidate>> Scan(string share,CatalogStore store,CancellationToken token,Action<string> report){
  var random=new Random();var result=new List<RandomCandidate>();var known=new HashSet<string>(store.Read().Entries.Where(store.Cached).Select(e=>e.SourceKey));var visited=new HashSet<string>();var ids=new HashSet<string>();
  var folders=new List<string>{share==QuarkSources.NewShare?QuarkSources.NewRoot:QuarkDirectoryClient.LibraryId};int count=0;
  using(var client=new QuarkDirectoryClient(share)){
   // Shuffle directory traversal and bound network work. This is a random pool, not a globally uniform sample.
   while(folders.Count>0&&count<180&&result.Count<600){token.ThrowIfCancellationRequested();int i=random.Next(folders.Count);string folder=folders[i];folders.RemoveAt(i);if(!visited.Add(folder))continue;
    report("随机扫描目录 "+(++count)+" · 已找到 "+result.Count+" 个图片 / 视频");
    var rows=QuarkSources.Visible(share,folder,await client.ListAsync(folder,token));
    folders.AddRange(rows.Where(e=>e.dir).Select(e=>e.fid));
    result.AddRange(rows.Where(Eligible).Where(e=>!known.Contains(QuarkSources.SourceKey(share,e.fid))&&ids.Add(e.fid)).Select(e=>new RandomCandidate{Entry=e,Share=share,Folder=folder}));
   }
  }
  if(result.Count<5)throw new IOException("此来源中可用且未在本地的图片 / 视频不足五个。");return result;
 }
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

sealed class RandomWallpapersForm : Forms.Form {
 readonly string share;readonly CatalogStore store=new CatalogStore();readonly CancellationTokenSource cancel=new CancellationTokenSource();readonly Random random=new Random();
 bool scanning;int previews;
 List<RandomCandidate> pool=new List<RandomCandidate>();readonly RandomCandidate[] choices=new RandomCandidate[5];readonly Forms.PictureBox[] pictures=new Forms.PictureBox[5];readonly Forms.Label[] names=new Forms.Label[5];readonly SoftButton[] rerolls=new SoftButton[5];readonly bool[] ready=new bool[5];
 readonly Forms.Label status=new Forms.Label{Dock=Forms.DockStyle.Fill,AutoEllipsis=true};readonly SoftButton confirm=new SoftButton{Text="确定 · 下载并替换五张",Width=220,Height=40,Enabled=false};readonly SoftButton rescan=new SoftButton{Text="重新扫描",Width=120,Height=40};
 public RandomWallpapersForm(string source,Icon icon){share=source;Icon=icon;Text="拾景 · 随机五张";Size=new Size(1120,500);MinimumSize=new Size(1000,450);StartPosition=Forms.FormStartPosition.CenterParent;BackColor=Theme.Background;Font=new Font("Microsoft YaHei UI",10);
  var layout=new Forms.TableLayoutPanel{Dock=Forms.DockStyle.Fill,Padding=new Forms.Padding(24),RowCount=4,ColumnCount=1};layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,48));layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Percent,100));layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,44));layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,44));Controls.Add(layout);
  layout.Controls.Add(new Forms.Label{Text="随机五张 · 图片与视频原文件，不含 MPKG",Dock=Forms.DockStyle.Fill,Font=new Font(Font.FontFamily,16,FontStyle.Bold)},0,0);
  var cards=new Forms.TableLayoutPanel{Dock=Forms.DockStyle.Fill,ColumnCount=5,RowCount=1};layout.Controls.Add(cards,0,1);
  for(int i=0;i<5;i++){int slot=i;cards.ColumnStyles.Add(new Forms.ColumnStyle(Forms.SizeType.Percent,20));var card=new Forms.TableLayoutPanel{Dock=Forms.DockStyle.Fill,RowCount=3,ColumnCount=1,Padding=new Forms.Padding(8),BackColor=Theme.Surface,Margin=new Forms.Padding(5)};card.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Percent,100));card.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,48));card.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,40));pictures[i]=new Forms.PictureBox{Dock=Forms.DockStyle.Fill,SizeMode=Forms.PictureBoxSizeMode.Zoom,BackColor=Theme.Raised};names[i]=new Forms.Label{Dock=Forms.DockStyle.Fill,AutoEllipsis=true,Text="等待抽选"};rerolls[i]=new SoftButton{Text="换一张",Dock=Forms.DockStyle.Fill,Enabled=false};rerolls[i].Click+=async delegate{await Reroll(slot);};card.Controls.Add(pictures[i],0,0);card.Controls.Add(names[i],0,1);card.Controls.Add(rerolls[i],0,2);cards.Controls.Add(card,i,0);}
  layout.Controls.Add(status,0,2);var actions=new Forms.FlowLayoutPanel{Dock=Forms.DockStyle.Fill};actions.Controls.Add(confirm);actions.Controls.Add(rescan);layout.Controls.Add(actions,0,3);
  confirm.Click+=delegate{if(RandomWallpaperDownloads.Busy){status.Text="已有随机下载正在进行，请等待完成。";return;}RandomWallpaperDownloads.Start(choices.ToArray());Close();};rescan.Click+=async delegate{await Scan();};Shown+=async delegate{await Scan();};FormClosed+=delegate{cancel.Cancel();foreach(var p in pictures)if(p.Image!=null)p.Image.Dispose();};
 }
 async Task Scan(){if(scanning||previews>0)return;scanning=true;confirm.Enabled=false;rescan.Enabled=false;foreach(var button in rerolls)button.Enabled=false;Array.Clear(ready,0,5);Array.Clear(choices,0,5);
  try{pool=await RandomSelection.Scan(share,store,cancel.Token,s=>{if(!IsDisposed)status.Text=s;});if(IsDisposed)return;await Task.WhenAll(Enumerable.Range(0,5).Select(Reroll));if(!IsDisposed)status.Text="从本次扫描的 "+pool.Count+" 份原文件中随机抽选；全部满意后确认，才会下载并替换旧壁纸。";}
  catch(Exception e){if(!IsDisposed)status.Text="扫描未完成："+e.Message;}
  finally{scanning=false;if(!IsDisposed)rescan.Enabled=previews==0;}
 }
 async Task Reroll(int slot){previews++;rescan.Enabled=false;ready[slot]=false;confirm.Enabled=false;rerolls[slot].Enabled=false;
  try{choices[slot]=RandomSelection.Pick(pool,choices.Where(e=>e!=null).Select(e=>e.Key),random);names[slot].Text=choices[slot].Entry.file_name;var old=pictures[slot].Image;pictures[slot].Image=null;if(old!=null)old.Dispose();
   using(var client=new QuarkDirectoryClient(share)){var art=await client.LoadArtworkAsync(choices[slot].Entry,cancel.Token);if(IsDisposed){if(art!=null)art.Dispose();return;}pictures[slot].Image=art;ready[slot]=art!=null;if(art==null)names[slot].Text+="\n封面不可用，请换一张";}
  }catch(Exception e){if(!IsDisposed)status.Text="预览未完成："+e.Message+"；请换一张。";}
  finally{previews--;if(!IsDisposed){rescan.Enabled=!scanning&&previews==0;rerolls[slot].Enabled=true;confirm.Enabled=ready.All(x=>x);}}
 }
}
