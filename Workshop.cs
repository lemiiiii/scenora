using System;using System.IO;using System.Linq;using System.Net;using System.Net.Http;using System.Text.RegularExpressions;using System.Threading;using System.Threading.Tasks;using System.Collections.Generic;using System.Web.Script.Serialization;using System.Drawing;using System.Windows.Forms;using Microsoft.Win32;
public class WorkshopTag {public string tag;}
public class WorkshopItem {
 public string publishedfileid,title,filename,file_url,preview_url,description;public int result,consumer_app_id;public long file_size;public List<WorkshopTag> tags;
 public bool Video {get{return tags!=null&&tags.Any(t=>string.Equals(t.tag,"Video",StringComparison.OrdinalIgnoreCase));}}
 public string Page {get{return "https://steamcommunity.com/sharedfiles/filedetails/?id="+publishedfileid;}}
 public bool Direct {get{return Video&&WorkshopClient.TrustedUrl(file_url)&&CatalogStore.IsVideoPath(filename??"");}}
}
public class WorkshopDetails {public WorkshopResponse response;}
public class WorkshopResponse {public List<WorkshopItem> publishedfiledetails;}
public sealed class WorkshopClient : IDisposable {
 readonly HttpClient http=new HttpClient {Timeout=TimeSpan.FromSeconds(35)};
 readonly JavaScriptSerializer json=new JavaScriptSerializer {MaxJsonLength=16777216};
 public WorkshopClient(){ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;http.DefaultRequestHeaders.UserAgent.ParseAdd("Shijing/1.0");}
 public static bool TrustedUrl(string address){Uri uri;if(!Uri.TryCreate(address,UriKind.Absolute,out uri)||uri.Scheme!="https")return false;return new[]{"steamusercontent.com","steamcontent.com","steamstatic.com","akamaihd.net"}.Any(host=>uri.Host==host||uri.Host.EndsWith("."+host,StringComparison.OrdinalIgnoreCase));}
 public async Task<List<WorkshopItem>> BrowseAsync(string search,int page,CancellationToken cancel){
  string url="https://steamcommunity.com/workshop/browse/?appid=431960&requiredtags%5B%5D=Video&browsesort=trend&section=readytouseitems&actualsort=trend&numperpage=12&p="+Math.Max(1,page)+"&searchtext="+Uri.EscapeDataString(search??"");
  using(var response=await http.GetAsync(url,cancel)){response.EnsureSuccessStatusCode();string html=await response.Content.ReadAsStringAsync();var ids=Regex.Matches(html,@"sharedfiles/filedetails/\?id=(\d+)").Cast<Match>().Select(m=>m.Groups[1].Value).Distinct().Take(12).ToArray();if(ids.Length==0)return new List<WorkshopItem>();return await DetailsAsync(ids,cancel);}
 }
 public async Task<List<WorkshopItem>> DetailsAsync(string[] ids,CancellationToken cancel){
  var values=new List<KeyValuePair<string,string>>{new KeyValuePair<string,string>("itemcount",ids.Length.ToString())};for(int i=0;i<ids.Length;i++){if(!Regex.IsMatch(ids[i],@"^\d+$"))throw new ArgumentException("无效的作品编号");values.Add(new KeyValuePair<string,string>("publishedfileids["+i+"]",ids[i]));}
  using(var body=new FormUrlEncodedContent(values))using(var response=await http.PostAsync("https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/",body,cancel)){response.EnsureSuccessStatusCode();var result=json.Deserialize<WorkshopDetails>(await response.Content.ReadAsStringAsync());return (result.response.publishedfiledetails??new List<WorkshopItem>()).Where(x=>x.result==1&&x.consumer_app_id==431960).ToList();}
 }
 public async Task<Bitmap> CoverAsync(WorkshopItem item,CancellationToken cancel){if(!TrustedUrl(item.preview_url))throw new IOException("没有可用封面");using(var response=await http.GetAsync(item.preview_url,HttpCompletionOption.ResponseHeadersRead,cancel)){response.EnsureSuccessStatusCode();using(var input=await response.Content.ReadAsStreamAsync())using(var data=new MemoryStream()){byte[] buffer=new byte[65536];int count;while((count=await input.ReadAsync(buffer,0,buffer.Length,cancel))>0){if(data.Length+count>20971520)throw new IOException("封面过大");data.Write(buffer,0,count);}data.Position=0;using(var image=Image.FromStream(data))return new Bitmap(image);}}}
 public static string LocalVideo(WorkshopItem item){
  var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string key in new[]{@"HKEY_CURRENT_USER\Software\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam"})foreach(string name in new[]{"SteamPath","InstallPath"}){string value=Convert.ToString(Registry.GetValue(key,name,null));if(!string.IsNullOrWhiteSpace(value)&&Directory.Exists(value))roots.Add(value);}
  roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
  foreach(string root in roots.ToArray()){string config=Path.Combine(root,"steamapps","libraryfolders.vdf");if(File.Exists(config)){foreach(Match match in Regex.Matches(File.ReadAllText(config),"\"path\"\\s+\"([^\"]+)\""))roots.Add(match.Groups[1].Value.Replace("\\\\","\\"));}}
  foreach(string root in roots){string folder=Path.Combine(root,"steamapps","workshop","content","431960",item.publishedfileid);string file=ProjectVideo(folder);if(file!=null)return file;}return null;
 }
 public static string ProjectVideo(string folder){
  if(!Directory.Exists(folder))return null;string project=Path.Combine(folder,"project.json");
  if(File.Exists(project)){var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(project));if(!data.ContainsKey("file"))return null;string file=Path.GetFullPath(Path.Combine(folder,Convert.ToString(data["file"])));if(!file.StartsWith(Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return null;if(CatalogStore.IsVideoPath(file)&&File.Exists(file)&&SafeProjectPath(folder,file))return file;return null;}
  return Directory.GetFiles(folder).FirstOrDefault(f=>CatalogStore.IsVideoPath(f)&&SafeProjectPath(folder,f));
 }
 public static bool SafeProjectPath(string folder,string file){string root=Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;string full=Path.GetFullPath(file);if(!full.StartsWith(root,StringComparison.OrdinalIgnoreCase))return false;for(string current=full;current!=null&&current.Length>=root.Length;current=Path.GetDirectoryName(current)){if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)return false;}return true;}
 public void Dispose(){http.Dispose();}
}
class ExplorerForm : StarForm {
 readonly Panel contentHost=new Panel{Dock=DockStyle.Fill,BackColor=Theme.Background};
 readonly List<Panel> libraryPages=new List<Panel>();readonly List<LibraryTabButton> selectors=new List<LibraryTabButton>();int selectedLibrary;
 readonly Dictionary<Panel,Form> pages=new Dictionary<Panel,Form>();
 public ExplorerForm(Icon icon){Text="拾景 · 探索";Icon=icon;Size=new Size(1180,800);MinimumSize=new Size(1110,700);StartPosition=FormStartPosition.CenterParent;BackColor=Theme.Background;Font=new Font("Microsoft YaHei UI",10);Padding=new Padding(16);
  var shell=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,112));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));Controls.Add(shell);
  var header=new StarBanner{Dock=DockStyle.Fill,Margin=Padding.Empty};header.Controls.Add(new Label{Text="探索壁纸",Location=new Point(20,4),AutoSize=true,Font=new Font(Font.FontFamily,19,FontStyle.Bold)});var track=new LibraryTabTrack{Location=new Point(20,48),Size=new Size(620,48)};header.Controls.Add(track);shell.Controls.Add(header,0,0);shell.Controls.Add(contentHost,0,1);
  string[] titles={"创意工坊","精选与私藏壁纸","原动态壁纸库"};string[] sources={"steam",QuarkSources.NewShare,QuarkSources.DefaultShare};
  for(int i=0;i<titles.Length;i++){int index=i;var page=new Panel{Dock=DockStyle.Fill,Tag=sources[i],Text=titles[i],BackColor=Theme.Background,Visible=i==0};libraryPages.Add(page);if(i==0)contentHost.Controls.Add(page);
   var button=new LibraryTabButton{Text=titles[i],Glyph=i,Selected=i==0,Location=new Point(4+i*204,4),Size=new Size(204,40),TabIndex=i,AccessibleName=titles[i]};button.Click+=delegate{SelectLibrary(index);};button.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right){int next=(index+(e.KeyCode==Keys.Left?2:1))%3;SelectLibrary(next);selectors[next].Focus();e.Handled=true;e.SuppressKeyPress=true;}};selectors.Add(button);track.Controls.Add(button);
  }Shown+=delegate{SelectLibrary(0);};
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int message,IntPtr w,IntPtr l);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool RedrawWindow(IntPtr h,IntPtr rectangle,IntPtr region,uint flags);
 void SelectLibrary(int index){
  if(index<0||index>=libraryPages.Count)return;
  if(selectedLibrary==index&&pages.ContainsKey(libraryPages[index]))return;
  bool redraw=contentHost.IsHandleCreated;
  if(redraw)SendMessage(contentHost.Handle,0x000B,IntPtr.Zero,IntPtr.Zero);
  contentHost.SuspendLayout();
  try{
   // Keep cached pages alive, but detach their native child windows from the
   // active host. A late directory response cannot repaint the previous tab.
   foreach(var page in libraryPages)page.Visible=false;
   contentHost.Controls.Clear();selectedLibrary=index;ShowLibrary();
   var target=libraryPages[index];contentHost.Controls.Add(target);target.Visible=true;target.BringToFront();
   for(int i=0;i<selectors.Count;i++){selectors[i].Selected=i==index;selectors[i].AccessibleDescription=i==index?"当前壁纸库":"切换到此壁纸库";selectors[i].Invalidate();}
  }finally{contentHost.ResumeLayout(true);if(redraw){SendMessage(contentHost.Handle,0x000B,new IntPtr(1),IntPtr.Zero);RedrawWindow(contentHost.Handle,IntPtr.Zero,IntPtr.Zero,0x0185);}}
 }
 protected override void Dispose(bool disposing){if(disposing)foreach(var page in libraryPages)if(!page.IsDisposed)page.Dispose();base.Dispose(disposing);}

 void ShowLibrary(){var tab=libraryPages[selectedLibrary];if(pages.ContainsKey(tab))return;string share=(string)tab.Tag;Form content;
  var pageLayout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=share=="steam"?1:2,Margin=Padding.Empty,BackColor=Theme.Background};pageLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));tab.Controls.Add(pageLayout);
  if(share=="steam")content=new WorkshopForm(Icon);
  else{
   content=new QuarkDirectoryForm(Icon,share==QuarkSources.NewShare?QuarkSources.NewRoot:QuarkDirectoryClient.LibraryId,tab.Text,share);
   pageLayout.RowStyles.Add(new RowStyle(SizeType.Absolute,56));var heading=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20,4,0,4),WrapContents=false,BackColor=Theme.Background};var draw=new SoftButton{Text="随机五张",Width=120,Height=40,Accent=true};draw.Click+=delegate{new RandomWallpapersForm(share,Icon).Show();};heading.Controls.Add(draw);heading.Controls.Add(new Label{Text="发现新壁纸，逐张预览后再下载",AutoSize=true,ForeColor=Theme.Muted,Margin=new Padding(12,11,0,0)});pageLayout.Controls.Add(heading,0,0);
  }
  pageLayout.RowStyles.Add(new RowStyle(SizeType.Percent,100));content.TopLevel=false;content.FormBorderStyle=FormBorderStyle.None;content.MinimumSize=Size.Empty;content.Dock=DockStyle.Fill;content.Margin=Padding.Empty;pages.Add(tab,content);pageLayout.Controls.Add(content,0,share=="steam"?0:1);content.Show();
 }

}
class WorkshopForm : StarForm {
 readonly WorkshopClient client=new WorkshopClient();readonly CancellationTokenSource lifetime=new CancellationTokenSource();CancellationTokenSource coverCancel;
 readonly TextBox search=new TextBox();readonly ListView list=new BufferedDirectoryList();readonly PictureBox cover=new CoverPicture {Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Theme.Surface};
 readonly Label details=new Label(),status=new Label();readonly SoftButton direct=new SoftButton {Text="下载壁纸",Width=112,Accent=true},steam=new SoftButton {Text="在 Steam 中获取",Width=155},import=new SoftButton {Text="导入已下载",Width=125},prev=new SoftButton {Text="上一页",Width=90},next=new SoftButton {Text="下一页",Width=90};
 readonly CheckBox steamLogin=new StarToggle {Text="Steam 扫码下载",Checked=true,AutoSize=true,Margin=new Padding(16,10,0,0)}; readonly SoftButton progress=new SoftButton {Text="下载进度",Width=105}; readonly System.Windows.Forms.Timer downloadTimer=new System.Windows.Forms.Timer {Interval=500}; WorkshopProgressForm progressWindow;
 int page=1;bool loading,downloading;string query="",lastDownloadStatus="尚无创意工坊下载任务";
 WorkshopItem Selected {get{return list.SelectedItems.Count==0?null:list.SelectedItems[0].Tag as WorkshopItem;}}
 public WorkshopForm(Icon icon){Text="拾景 · 探索创意工坊";Icon=icon;Size=new Size(1110,740);MinimumSize=new Size(1000,650);StartPosition=FormStartPosition.CenterParent;BackColor=Theme.Background;ForeColor=Theme.Text;Font=new Font("Microsoft YaHei UI",10);
  var layout=new TableLayoutPanel {Dock=DockStyle.Fill,Padding=new Padding(20,8,20,16),ColumnCount=1,RowCount=4,Margin=Padding.Empty};layout.RowStyles.Add(new RowStyle(SizeType.Absolute,64));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,64));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,48));Controls.Add(layout);
  var bar=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=1,Margin=Padding.Empty};bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,84));bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,108));bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,218));bar.Controls.Add(new Label{Text="搜索作品",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft},0,0);search.Dock=DockStyle.Fill;search.Margin=new Padding(0,18,16,0);search.AccessibleName="搜索创意工坊作品";bar.Controls.Add(search,1,0);var find=new SoftButton {Text="搜索",Dock=DockStyle.Fill,Margin=new Padding(0,8,12,12)};bar.Controls.Add(find,2,0);steamLogin.AutoSize=false;steamLogin.Dock=DockStyle.Fill;steamLogin.Margin=new Padding(8,10,0,10);bar.Controls.Add(steamLogin,3,0);layout.Controls.Add(bar,0,0);
  var body=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty};body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,44));body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,56));layout.Controls.Add(body,0,1);
  list.Dock=DockStyle.Fill;list.View=View.Details;list.FullRowSelect=true;list.MultiSelect=false;list.HideSelection=false;list.BorderStyle=BorderStyle.None;list.Columns.Add("作品",300);list.Columns.Add("类型",90);Theme.StyleDirectory(list);var libraryCard=new GlassPanel{Dock=DockStyle.Fill,Padding=new Padding(12),Margin=new Padding(0,0,16,0)};libraryCard.Controls.Add(new ScrollFrame(list));body.Controls.Add(libraryCard,0,0);
  var previewCard=new GlassPanel{Dock=DockStyle.Fill,Padding=new Padding(16),Margin=Padding.Empty};var preview=new TableLayoutPanel {Dock=DockStyle.Fill,RowCount=2,ColumnCount=1,Margin=Padding.Empty};preview.RowStyles.Add(new RowStyle(SizeType.Percent,100));preview.RowStyles.Add(new RowStyle(SizeType.Absolute,120));preview.Controls.Add(cover,0,0);details.Dock=DockStyle.Fill;details.Padding=new Padding(0,16,0,0);details.AutoEllipsis=true;details.Text="选择作品查看封面预览与获取方式。";preview.Controls.Add(details,0,1);previewCard.Controls.Add(preview);body.Controls.Add(previewCard,1,0);
  var actions=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(0,16,0,0),Margin=Padding.Empty};actions.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,210));actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));var paging=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};paging.Controls.AddRange(new Control[]{prev,next});var commands=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=false,Margin=Padding.Empty};commands.Controls.AddRange(new Control[]{direct,steam,import,progress});actions.Controls.Add(paging,0,0);actions.Controls.Add(commands,1,0);layout.Controls.Add(actions,0,2);status.Dock=DockStyle.Fill;status.ForeColor=Theme.Muted;status.Padding=new Padding(0,12,0,0);status.AutoEllipsis=true;layout.Controls.Add(status,0,3);
  find.Click+=async delegate{query=search.Text;page=1;await Browse();};search.KeyDown+=async delegate(object s,KeyEventArgs e){if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;query=search.Text;page=1;await Browse();}};
  prev.Click+=async delegate{if(page>1){page--;await Browse();}};next.Click+=async delegate{page++;await Browse();};list.SelectedIndexChanged+=async delegate{await SelectionChanged();};
  steam.Click+=delegate{var item=Selected;if(item!=null)System.Diagnostics.Process.Start(item.Page);};direct.Click+=delegate{QueueDownload();};progress.Click+=delegate{ShowProgress();};import.Click+=async delegate{await ImportLocal();};Shown+=async delegate{await Browse();};
  downloadTimer.Tick+=delegate{string text=WorkshopDownloads.Shared.Status;if(text!=lastDownloadStatus){lastDownloadStatus=text;status.Text=text;}};downloadTimer.Start();
  Disposed+=delegate{downloadTimer.Dispose();lifetime.Cancel();if(coverCancel!=null)coverCancel.Cancel();client.Dispose();if(cover.Image!=null)cover.Image.Dispose();};UpdateButtons();
 }
 void UpdateButtons(){var item=Selected;bool enabled=!loading&&!downloading;prev.Enabled=enabled&&page>1;next.Enabled=enabled;direct.Enabled=enabled&&item!=null&&item.Video;steam.Enabled=enabled&&item!=null;import.Enabled=enabled&&item!=null&&item.Video;}
 async Task Browse(){if(loading||downloading)return;loading=true;UpdateButtons();status.Text="正在读取 Steam 创意工坊……";try{var match=Regex.Match(query??"",@"^(?:https://steamcommunity\.com/sharedfiles/filedetails/\?id=)?(\d{1,20})(?:&.*)?$");var items=match.Success?await client.DetailsAsync(new[]{match.Groups[1].Value},lifetime.Token):await client.BrowseAsync(query,page,lifetime.Token);if(IsDisposed)return;list.BeginUpdate();list.Items.Clear();foreach(var item in items){var row=new ListViewItem(item.title){Tag=item};row.SubItems.Add(item.Video?"视频":"不兼容");list.Items.Add(row);}list.EndUpdate();status.Text="第 "+page+" 页 · "+items.Count+" 个作品 · 预览为封面；此入口仅下载视频类作品。";if(list.Items.Count>0)list.Items[0].Selected=true;}catch(OperationCanceledException){}catch(Exception e){if(!IsDisposed)status.Text="读取失败："+e.Message;}finally{loading=false;if(!IsDisposed)UpdateButtons();}}
 async Task SelectionChanged(){if(coverCancel!=null)coverCancel.Cancel();coverCancel=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);var cancel=coverCancel.Token;var item=Selected;UpdateButtons();var old=cover.Image;cover.Image=null;if(old!=null)old.Dispose();if(item==null)return;
  details.Text=item.title+Environment.NewLine+(item.file_size/1048576.0).ToString("F1")+" MB · "+(item.Video?"视频壁纸":"场景或其他格式，此入口暂不支持")+Environment.NewLine+(item.Direct?"提供公开原文件直链，可直接下载。":"可通过 Steam 下载原文件；勾选扫码下载后，在下载进度窗口登录。");
  try{var image=await client.CoverAsync(item,cancel);if(IsDisposed||cancel.IsCancellationRequested){image.Dispose();return;}cover.Image=image;}catch(OperationCanceledException){}catch(Exception){if(!IsDisposed&&!cancel.IsCancellationRequested)status.Text="封面暂不可用，仍可打开作品页。";}
 }
 void ShowProgress(){if(progressWindow==null||progressWindow.IsDisposed){progressWindow=new WorkshopProgressForm(Icon);progressWindow.Show();}else {progressWindow.WindowState=FormWindowState.Normal;progressWindow.Activate();}}
 void QueueDownload(){var item=Selected;if(item==null)return;try{status.Text=WorkshopDownloads.Shared.Enqueue(item,steamLogin.Checked)?"已加入下载队列，可继续浏览或关闭探索窗口。":"该作品已在下载队列中。";ShowProgress();}catch(Exception error){status.Text=error.Message;}}
 async Task ImportLocal(){var item=Selected;if(item==null||downloading)return;
  try{string path=WorkshopClient.LocalVideo(item);if(path==null){using(var picker=new FolderBrowserDialog {Description="请选择该作品的 Steam 下载目录（包含 project.json 或视频文件）"}){if(picker.ShowDialog(this)!=DialogResult.OK)return;path=WorkshopClient.ProjectVideo(picker.SelectedPath);}if(path==null){status.Text="没有找到可播放的原视频。";return;}}
   downloading=true;UpdateButtons();status.Text="正在加入拾景图库……";string source=path;await Task.Run(()=>new CatalogStore().Execute(new CatalogRequest {Action="import",Path=source,Title=item.title,SourceKey="steam:"+item.publishedfileid,SourceUrl=item.Page}),lifetime.Token);if(!IsDisposed)status.Text="已加入轮播："+item.title;
  }catch(OperationCanceledException){}catch(Exception e){if(!IsDisposed)status.Text="获取失败："+e.Message;}finally{downloading=false;if(!IsDisposed)UpdateButtons();}
 }
}
