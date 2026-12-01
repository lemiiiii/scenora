using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Drawing;
using System.Diagnostics;
using Forms=System.Windows.Forms;

public class QuarkEntry {
    public string fid {get;set;}
    public string original_md5 {get;set;}
    public string download_md5 {get;set;}
    public string share_fid_token {get;set;}
    public string file_name {get;set;}
    public bool dir {get;set;}
    public long size {get;set;}
    public long updated_at {get;set;}
    public string preview_url {get;set;}
    public string big_thumbnail {get;set;}
    public string thumbnail {get;set;}
    public bool IsPackage {get{return !dir&&Path.GetExtension(file_name).Equals(".mpkg",StringComparison.OrdinalIgnoreCase);}}
    public bool IsImage { get { return !dir&&new[]{".png",".jpg",".jpeg",".webp",".bmp",".gif",".tif",".tiff"}.Contains(Path.GetExtension(file_name).ToLowerInvariant()); } }
    public bool IsVideo { get { return !dir&&new[]{".mp4",".m4v",".webm",".mkv",".wmv"}.Contains(Path.GetExtension(file_name).ToLowerInvariant()); } }
}
public class QuarkData { public string stoken {get;set;} public List<QuarkEntry> list {get;set;} }
public class QuarkMetadata { public int _total {get;set;} }
public class QuarkResponse { public int status {get;set;} public int code {get;set;} public string message {get;set;} public QuarkData data {get;set;} public QuarkMetadata metadata {get;set;} }
public sealed class QuarkDirectoryClient : IDisposable {
    public const string LibraryId="027eb2073fd644e9acf0943b4094e24a";
    public static List<KeyValuePair<string,string>> DailyRoute(){return new List<KeyValuePair<string,string>>{new KeyValuePair<string,string>(LibraryId,"动态壁纸库"),new KeyValuePair<string,string>(DailyId,"每日更新")};}
    public const string DailyId="253e73b9255c4d789846bf3783c8266e";
    const string Api="https://drive-pc.quark.cn/1/clouddrive/share/sharepage/";
    readonly HttpClient http=new HttpClient(new HttpClientHandler {MaxConnectionsPerServer=6}) {Timeout=TimeSpan.FromSeconds(25)};
    readonly JavaScriptSerializer json=new JavaScriptSerializer {MaxJsonLength=16777216};
    string token; public readonly string ShareId;
    public QuarkDirectoryClient(string shareId=QuarkSources.DefaultShare) { QuarkSources.ValidateShare(shareId);ShareId=shareId;ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12; }
    QuarkResponse Parse(string text) {
        var r=json.Deserialize<QuarkResponse>(text);
        if(r==null||r.status!=200||r.code!=0||r.data==null)throw new IOException("夸克目录读取失败："+(r==null?"返回内容无效":r.message));
        return r;
    }
    public async Task<List<QuarkEntry>> ListAsync(string folder,CancellationToken cancel) {
        if(string.IsNullOrEmpty(folder)||folder.Any(c=>!Uri.IsHexDigit(c)))throw new ArgumentException("目录编号无效");
        if(token==null) {
            using(var body=new StringContent(json.Serialize(new {pwd_id=ShareId,passcode=""}),Encoding.UTF8,"application/json"))
            using(var response=await http.PostAsync(Api+"token?pr=ucpro&fr=pc",body,cancel)) {
                response.EnsureSuccessStatusCode(); token=Parse(await response.Content.ReadAsStringAsync()).data.stoken;
                if(string.IsNullOrEmpty(token))throw new IOException("分享未返回访问凭据。");
            }
        }
        var files=new List<QuarkEntry>();
        for(int page=1;page<=100;page++) {
            string url=Api+"detail?pr=ucpro&fr=pc&pwd_id="+ShareId+"&stoken="+Uri.EscapeDataString(token)+"&pdir_fid="+folder+"&_page="+page+"&_size=100&_sort=file_type:asc,updated_at:desc";
            using(var response=await http.GetAsync(url,cancel)) {
                response.EnsureSuccessStatusCode(); QuarkResponse result;
                try {result=Parse(await response.Content.ReadAsStringAsync());}catch {token=null;throw;}
                var batch=result.data.list??new List<QuarkEntry>(); files.AddRange(batch);
                if(batch.Count<100||(result.metadata!=null&&files.Count>=result.metadata._total))break;
                if(page==100)throw new IOException("目录过大，请选择更具体的子目录。");
            }
        }
        await Task.Run(()=>QuarkPathIndex.Record(ShareId,folder,files),cancel);
        return files.OrderByDescending(f=>f.dir).ThenByDescending(f=>f.updated_at).ThenBy(f=>f.file_name,StringComparer.CurrentCulture).ToList();
    }
    public async Task<string> OriginalUrlAsync(QuarkEntry entry,CancellationToken cancel) {
        if(entry.IsImage) {
            var body=new {fids=new[]{entry.fid},pwd_id=ShareId,stoken=token,fids_token=new[]{entry.share_fid_token}};
            using(var content=new StringContent(json.Serialize(body),Encoding.UTF8,"application/json"))
            using(var response=await http.PostAsync("https://drive-pc.quark.cn/1/clouddrive/file/download?pr=ucpro&fr=pc",content,cancel)) {
                response.EnsureSuccessStatusCode();var result=json.Deserialize<Dictionary<string,object>>(await response.Content.ReadAsStringAsync());
                if(Convert.ToInt32(result["code"])!=0)throw new IOException("夸克未返回图片原文件下载权限。");
                var records=(System.Collections.ArrayList)result["data"];if(records.Count==0)throw new IOException("图片下载地址为空。");
                var record=(Dictionary<string,object>)records[0];entry.original_md5=record.ContainsKey("md5")?Convert.ToString(record["md5"]):null;Uri address;
                if(!Uri.TryCreate(Convert.ToString(record["download_url"]),UriKind.Absolute,out address)||address.Scheme!="https"||!address.Host.EndsWith(".quark.cn",StringComparison.OrdinalIgnoreCase))throw new IOException("图片下载地址无效。");
                return address.AbsoluteUri;
            }
        }
        string url=Api+"video_preview?pr=ucpro&fr=pc&pwd_id="+ShareId+"&stoken="+Uri.EscapeDataString(token)+"&fid="+entry.fid+"&fid_token="+Uri.EscapeDataString(entry.share_fid_token??"");
        using(var response=await http.GetAsync(url,cancel)) {
            response.EnsureSuccessStatusCode();var r=json.Deserialize<Dictionary<string,object>>(await response.Content.ReadAsStringAsync());
            if(Convert.ToInt32(r["code"])!=0)throw new IOException("夸克未授权原文件下载。");
            var data=(Dictionary<string,object>)r["data"];var play=(Dictionary<string,object>)data["play_info"];
            if(Convert.ToInt64(play["size"])!=entry.size)throw new IOException("接口提供的不是原文件大小，已拒绝下载压缩版本。");
            Uri uri;string address=Convert.ToString(play["url"]);
            if(!Uri.TryCreate(address,UriKind.Absolute,out uri)||uri.Scheme!="https"||!uri.Host.EndsWith(".quark.cn",StringComparison.OrdinalIgnoreCase))throw new IOException("下载地址无效。");
            return address;
        }
    }
    // The public share H5 endpoint can return the original package, without an account
    // or exporting browser cookies. Keep URL resolution separate from the CDN session.
    public async Task<string> PackageOriginalUrlAsync(QuarkEntry entry,CancellationToken cancel) {
        if(!entry.IsPackage||string.IsNullOrEmpty(token))throw new IOException("请先刷新 MPKG 所在目录。");
        string url="https://drive.quark.cn/1/clouddrive/share/sharepage/rich_text/preview?pr=ucpro&fr=h5&pwd_id="+ShareId+"&stoken="+Uri.EscapeDataString(token)+"&fid="+Uri.EscapeDataString(entry.fid)+"&fid_token="+Uri.EscapeDataString(entry.share_fid_token??"");
        using(var request=new HttpRequestMessage(HttpMethod.Get,url)) {
            request.Headers.Referrer=new Uri("https://vt.quark.cn/");
            request.Headers.TryAddWithoutValidation("Origin","https://vt.quark.cn");
            request.Headers.TryAddWithoutValidation("x-clouddrive-st","null");
            request.Headers.TryAddWithoutValidation("User-Agent","Mozilla/5.0");
            using(var response=await http.SendAsync(request,cancel)) {
                response.EnsureSuccessStatusCode();
                return ParsePackageOriginalUrl(await response.Content.ReadAsStringAsync(),entry);
            }
        }
    }
    internal static string ParsePackageOriginalUrl(string text,QuarkEntry entry) {
        var result=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(text);
        object code,data;
        if(result==null||!result.TryGetValue("code",out code)||Convert.ToInt32(code)!=0||!result.TryGetValue("data",out data))throw new IOException("夸克未提供此文件的原包直链。");
        var record=data as Dictionary<string,object>;object fid,size,address;
        if(record==null||!record.TryGetValue("fid",out fid)||Convert.ToString(fid)!=entry.fid||!record.TryGetValue("size",out size)||Convert.ToInt64(size)!=entry.size||entry.size<=0)throw new IOException("原包信息与目录不符，未下载。");
        Uri uri;
        if(!record.TryGetValue("download_url",out address)||!Uri.TryCreate(Convert.ToString(address),UriKind.Absolute,out uri)||uri.Scheme!="https"||!uri.Host.EndsWith(".quark.cn",StringComparison.OrdinalIgnoreCase)||!string.IsNullOrEmpty(uri.UserInfo))throw new IOException("原包下载地址无效。");
        return uri.AbsoluteUri;
    }
    public async Task DownloadFileAsync(QuarkEntry entry,string path,CancellationToken cancel,Func<CancellationToken,Task> wait,Action<int> progress) {
        if(entry.IsPackage){
            string packageUrl=null;
            try {packageUrl=await PackageOriginalUrlAsync(entry,cancel);}
            catch(IOException) {cancel.ThrowIfCancellationRequested();}
            catch(HttpRequestException) {cancel.ThrowIfCancellationRequested();}
            if(packageUrl==null){await QuarkBrowser.DownloadAsync(entry,token,path,cancel,progress,ShareId);return;}
            using(var transfer=new HttpClient(new HttpClientHandler {UseCookies=false}) {Timeout=Timeout.InfiniteTimeSpan}) {
                transfer.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent","Mozilla/5.0");
                await IdleUpdater.DownloadOriginalAsync(packageUrl,path,entry.size,cancel,wait,progress,transfer,null,false);
            }
            return;
        }
        string url=await OriginalUrlAsync(entry,cancel);
        // The file-list md5 can differ from the object served by Quark. Verify the CDN ETag instead.
        await IdleUpdater.DownloadOriginalAsync(url,path,entry.size,cancel,wait,progress,http,hash=>entry.download_md5=hash);
    }

    public void Dispose(){http.Dispose();}
    static readonly SemaphoreSlim artworkGate=new SemaphoreSlim(5);
    async Task<byte[]> ReadPackageRange(string url,long offset,int length,long total,CancellationToken cancel){
        using(var clean=new HttpClient(new HttpClientHandler{UseCookies=false}){Timeout=TimeSpan.FromSeconds(30)})
        using(var request=new HttpRequestMessage(HttpMethod.Get,url)){
            request.Headers.Range=new System.Net.Http.Headers.RangeHeaderValue(offset,offset+length-1);
            using(var response=await clean.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,cancel)){
                var range=response.Content.Headers.ContentRange;
                if(response.StatusCode!=HttpStatusCode.PartialContent||range==null||range.From!=offset||range.To!=offset+length-1||range.Length!=total)throw new IOException("服务器不支持按范围读取原包封面。");
                using(var stream=await response.Content.ReadAsStreamAsync()){
                    var bytes=new byte[length];int read=0;while(read<length){int n=await stream.ReadAsync(bytes,read,length-read,cancel);if(n==0)throw new IOException("封面数据不完整。");read+=n;}return bytes;
                }
            }
        }
    }
    public async Task<Bitmap> LoadPackageCoverAsync(QuarkEntry entry,CancellationToken cancel){
        string url=await PackageOriginalUrlAsync(entry,cancel);
        byte[] header=await ReadPackageRange(url,0,(int)Math.Min(entry.size,262144),entry.size,cancel);
        long dataStart;var covers=new List<Tuple<string,long,int>>();
        using(var stream=new MemoryStream(header))using(var reader=new BinaryReader(stream,Encoding.UTF8)){
            if(reader.ReadUInt32()!=8)throw new IOException("原包格式不支持封面读取。");
            string magic=Encoding.ASCII.GetString(reader.ReadBytes(8));if(!System.Text.RegularExpressions.Regex.IsMatch(magic,@"^PKGM[0-9]{4}$"))throw new IOException("原包格式无效。");
            uint count=reader.ReadUInt32();if(count>10000)throw new IOException("原包目录过大。");
            for(uint i=0;i<count;i++){
                uint length=reader.ReadUInt32();if(length==0||length>4096||stream.Position+length+8>stream.Length)throw new IOException("原包目录超过封面读取范围。");
                string name=Encoding.UTF8.GetString(reader.ReadBytes((int)length)).Replace('\\','/');long off=reader.ReadUInt32();uint size=reader.ReadUInt32();
                string leaf=Path.GetFileNameWithoutExtension(name).ToLowerInvariant();string ext=Path.GetExtension(name).ToLowerInvariant();
                if(new[]{".jpg",".jpeg",".png",".gif",".bmp"}.Contains(ext)&&(leaf=="preview"||leaf=="cover"||leaf=="thumbnail"||leaf=="预览图"||leaf=="封面")&&size>0&&size<=10485760)covers.Add(Tuple.Create(name,off,(int)size));
            }
            dataStart=stream.Position;
        }
        var cover=covers.OrderBy(e=>e.Item1.Contains("/")?1:0).FirstOrDefault();if(cover==null)throw new IOException("此 MPKG 没有独立封面图。");
        long start=dataStart+cover.Item2;if(start<0||start+cover.Item3>entry.size)throw new IOException("原包封面范围无效。");
        var bytes=await ReadPackageRange(url,start,cover.Item3,entry.size,cancel);
        return await Task.Run(()=>{using(var stream=new MemoryStream(bytes))using(var image=Image.FromStream(stream))return WallpaperFraming.Thumbnail(image,640);},cancel);
    }
    public Task<Bitmap> LoadArtworkAsync(QuarkEntry entry,CancellationToken cancel) {
        // Keep network setup, disk IO and GDI decoding off the WinForms message thread.
        return Task.Run(async delegate {
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel)) {
                timeout.CancelAfter(TimeSpan.FromSeconds(30));
                await artworkGate.WaitAsync(timeout.Token).ConfigureAwait(false);
                try {return await LoadArtworkCoreAsync(entry,timeout.Token).ConfigureAwait(false);}
                finally {artworkGate.Release();}
            }
        },cancel);
    }
    async Task<Bitmap> LoadArtworkCoreAsync(QuarkEntry entry,CancellationToken cancel) {
        string address=new[]{entry.big_thumbnail,entry.thumbnail,entry.preview_url}.FirstOrDefault(s=>!string.IsNullOrEmpty(s));Uri uri;
        if(!Uri.TryCreate(address,UriKind.Absolute,out uri)||uri.Scheme!="https"||!uri.Host.EndsWith(".quark.cn",StringComparison.OrdinalIgnoreCase))throw new IOException("没有可用的图片预览地址。");
        string temp=Path.Combine(CatalogStore.DefaultRoot,"preview-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
        try {
            string source=Path.Combine(temp,"source.image");
            using(var request=new HttpRequestMessage(HttpMethod.Get,uri)) {
                request.Headers.Referrer=new Uri("https://pan.quark.cn/");
                using(var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,cancel)) {
                    response.EnsureSuccessStatusCode();
                    if(response.Content.Headers.ContentType==null||!response.Content.Headers.ContentType.MediaType.StartsWith("image/"))throw new IOException("返回内容不是图片。");
                    using(var input=await response.Content.ReadAsStreamAsync())using(var output=File.Create(source)) {
                        byte[] buffer=new byte[65536];int read;long total=0;
                        while((read=await input.ReadAsync(buffer,0,buffer.Length,cancel))>0) {total+=read;if(total>20971520)throw new IOException("预览图过大。");await output.WriteAsync(buffer,0,read,cancel);}
                    }
                }
            }
            await Task.Run(delegate {
                using(var process=new Process {StartInfo=new ProcessStartInfo {FileName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","mpv.exe"),UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
                    Arguments="--no-config --no-terminal --really-quiet --keep-open=no --idle=no --force-window=no --no-audio --vo=image --vo-image-format=png --vo-image-outdir=\""+temp+"\" --frames=1 --vf=lavfi=[scale=1600:900:force_original_aspect_ratio=decrease] -- \""+source+"\""}}) {
                    process.Start();var watch=Stopwatch.StartNew();
                    try {while(!process.WaitForExit(100)){cancel.ThrowIfCancellationRequested();if(watch.ElapsedMilliseconds>15000)throw new IOException("图片解码超时。");}if(process.ExitCode!=0)throw new IOException("无法解码预览图。");}
                    finally {if(!process.HasExited){process.Kill();process.WaitForExit(1000);}}
                }
            },cancel);
            cancel.ThrowIfCancellationRequested();string decoded=Directory.GetFiles(temp,"*.png").FirstOrDefault();if(decoded==null)throw new IOException("没有生成预览图。");
            using(var bitmap=Image.FromFile(decoded))return new Bitmap(bitmap);
        } finally {try {foreach(string file in Directory.GetFiles(temp))File.Delete(file);Directory.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){} }
    }
}

public sealed class QuarkPathNode {public string Id,Parent,Name;}
public static class QuarkPathIndex {
 static readonly object sync=new object();
 static string Folder(string share){QuarkSources.ValidateShare(share);return Path.Combine(CatalogStore.DefaultRoot,"source-paths",share);}
 static string NodeFile(string share,string fid){if(string.IsNullOrEmpty(fid)||fid.Any(c=>!Uri.IsHexDigit(c)))throw new IOException("无效来源目录编号");return Path.Combine(Folder(share),fid+".json");}
 public static string Root(string share){return share==QuarkSources.NewShare?QuarkSources.NewRoot:QuarkDirectoryClient.LibraryId;}
 public static string RootName(string share){return share==QuarkSources.NewShare?"壁纸【每日不停更新中🔥】":"动态壁纸库";}
 public static void Record(string share,string parent,IEnumerable<QuarkEntry> rows){
  var nodes=QuarkSources.Visible(share,parent,rows).Where(e=>e.dir).Select(e=>new QuarkPathNode{Id=e.fid,Parent=parent,Name=e.file_name}).ToArray();
  lock(sync){Directory.CreateDirectory(Folder(share));var store=new CatalogStore();foreach(var node in nodes)store.WriteJson(NodeFile(share,node.Id),node);store.WriteJson(NodeFile(share,parent)+".children",nodes);}
 }
 public static List<KeyValuePair<string,string>> CachedRoute(string share,string target){lock(sync){var result=new List<KeyValuePair<string,string>>();var visited=new HashSet<string>();string fid=target;while(fid!=Root(share)){if(!visited.Add(fid))return null;string file=NodeFile(share,fid);if(!File.Exists(file))return null;var node=new JavaScriptSerializer().Deserialize<QuarkPathNode>(File.ReadAllText(file));if(node==null||node.Id!=fid||string.IsNullOrEmpty(node.Name))return null;result.Add(new KeyValuePair<string,string>(node.Id,node.Name));fid=node.Parent;}result.Add(new KeyValuePair<string,string>(Root(share),RootName(share)));result.Reverse();return result;}}
 public static async Task<List<KeyValuePair<string,string>>> ResolveAsync(QuarkDirectoryClient client,string target,CancellationToken token,Action<string> report){
  string share=client.ShareId;var cached=await Task.Run(()=>CachedRoute(share,target),token);if(cached!=null)return cached;
  // Older catalog records contain only a folder ID. Resolve it once and retain names/parents locally.
  using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(token)){timeout.CancelAfter(120000);var queue=new Queue<string>();queue.Enqueue(Root(share));var visited=new HashSet<string>();int count=0;bool fresh=false;
   while(queue.Count>0){timeout.Token.ThrowIfCancellationRequested();var batch=new List<string>();while(queue.Count>0&&batch.Count<6){string folder=queue.Dequeue();if(visited.Add(folder))batch.Add(folder);}report("正在补查网盘路径 · 已查 "+count+" 个目录");
    var children=await Task.WhenAll(batch.Select(async folder=>{string path=NodeFile(share,folder)+".children";if(!fresh&&File.Exists(path))return new JavaScriptSerializer().Deserialize<QuarkPathNode[]>(await Task.Run(()=>File.ReadAllText(path),timeout.Token));var rows=await client.ListAsync(folder,timeout.Token);return QuarkSources.Visible(share,folder,rows).Where(e=>e.dir).Select(e=>new QuarkPathNode{Id=e.fid,Parent=folder,Name=e.file_name}).ToArray();}));count+=batch.Count;
    cached=await Task.Run(()=>CachedRoute(share,target),timeout.Token);if(cached!=null)return cached;foreach(var nodes in children)foreach(var child in nodes)if(!visited.Contains(child.Id))queue.Enqueue(child.Id);if(queue.Count==0&&!fresh){fresh=true;visited.Clear();queue.Enqueue(Root(share));}
   }
  }throw new IOException("来源目录已移动、失效或不在当前库范围内。");
 }
}
class QuarkDirectoryForm : StarForm {
    readonly QuarkDirectoryClient client;readonly string shareId;
    readonly Forms.ListView list=new BufferedDirectoryList();
    readonly SelectableText breadcrumb=new SelectableText(),status=new SelectableText();
    readonly Forms.TextBox search=new Forms.TextBox();
    readonly Forms.Button up=new SoftButton(),refresh=new SoftButton(),home=new SoftButton(),preview=new SoftButton(),download=new SoftButton {Accent=true};
    readonly List<KeyValuePair<string,string>> route=new List<KeyValuePair<string,string>>();
    List<QuarkEntry> entries=new List<QuarkEntry>();
    readonly CancellationTokenSource lifetime=new CancellationTokenSource();
    readonly string initialFolder,initialName;readonly bool resolveSourcePath;
    readonly Forms.Timer downloadMonitor=new Forms.Timer {Interval=400};
    readonly SelectableText downloadStatus=new SelectableText();
    bool busy,resourcesDisposed;
    readonly Dictionary<string,ArtworkPreview> previews=new Dictionary<string,ArtworkPreview>();
    public QuarkDirectoryForm(Icon icon,string folder=null,string name=null,string share=QuarkSources.DefaultShare,bool sourcePath=false) {
        resolveSourcePath=sourcePath;
        shareId=share;client=new QuarkDirectoryClient(share);
        initialFolder=folder??(shareId==QuarkSources.NewShare?QuarkSources.NewRoot:QuarkDirectoryClient.DailyId);initialName=name??(shareId==QuarkSources.NewShare?"精选与私藏壁纸":"每日更新");
        Text=shareId==QuarkSources.NewShare?"拾景 · 精选与私藏壁纸":"拾景 · 夸克目录";Icon=icon;Size=new Size(1100,720);MinimumSize=new Size(1040,600);StartPosition=Forms.FormStartPosition.CenterParent;
        Font=new Font("Microsoft YaHei UI",10);BackColor=Theme.Background;ForeColor=Theme.Text;
        var layout=new Forms.TableLayoutPanel {Dock=Forms.DockStyle.Fill,Padding=new Forms.Padding(20),RowCount=4,ColumnCount=1};
        layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,64));layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,38));layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Percent,100));layout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,76));Controls.Add(layout);
        var toolbar=new Forms.TableLayoutPanel{Dock=Forms.DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Forms.Padding.Empty};toolbar.ColumnStyles.Add(new Forms.ColumnStyle(Forms.SizeType.Percent,100));toolbar.ColumnStyles.Add(new Forms.ColumnStyle(Forms.SizeType.Absolute,236));var bar=new Forms.FlowLayoutPanel {Dock=Forms.DockStyle.Fill,WrapContents=false,Margin=Forms.Padding.Empty,Padding=new Forms.Padding(0,8,0,0)};toolbar.Controls.Add(bar,0,0);
        up.Text="上一级";refresh.Text="刷新";home.Text=shareId==QuarkSources.NewShare||initialFolder==QuarkDirectoryClient.LibraryId?"来源首页":"每日更新";preview.Text="查看预览";download.Text="下载壁纸";((SoftButton)download).Accent=true;
        foreach(var b in new[]{up,refresh,home,preview,download}){b.Width=88;b.Height=40;bar.Controls.Add(b);}
        var login=new SoftButton {Text="登录夸克",Width=88,Height=40,Visible=QuarkBrowser.Authenticated==false};login.Click+=delegate{QuarkBrowser.OpenLogin();};bar.Controls.Add(login);
        Action updateLogin=delegate{if(!IsDisposed)login.Visible=QuarkBrowser.Authenticated!=true;};
        QuarkBrowser.AuthenticationChanged+=updateLogin;
        VisibleChanged+=async delegate{if(Visible){await QuarkBrowser.RefreshAuthenticationAsync();updateLogin();}};
        Disposed+=delegate{QuarkBrowser.AuthenticationChanged-=updateLogin;};

        var searchBar=new Forms.TableLayoutPanel{Dock=Forms.DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Forms.Padding.Empty};searchBar.ColumnStyles.Add(new Forms.ColumnStyle(Forms.SizeType.Absolute,52));searchBar.ColumnStyles.Add(new Forms.ColumnStyle(Forms.SizeType.Percent,100));searchBar.Controls.Add(new Forms.Label {Text="筛选",Dock=Forms.DockStyle.Top,Height=40,Margin=new Forms.Padding(0,8,0,0),TextAlign=ContentAlignment.MiddleLeft,ForeColor=Theme.Muted},0,0);search.Dock=Forms.DockStyle.Fill;search.AccessibleName="筛选当前目录文件";search.BackColor=Theme.Raised;search.ForeColor=Theme.Text;search.BorderStyle=Forms.BorderStyle.FixedSingle;search.Margin=new Forms.Padding(0,17,0,0);searchBar.Controls.Add(search,1,0);toolbar.Controls.Add(searchBar,1,0);layout.Controls.Add(toolbar,0,0);
        breadcrumb.Dock=Forms.DockStyle.Fill;layout.Controls.Add(breadcrumb,0,1);
        list.Dock=Forms.DockStyle.Fill;list.View=Forms.View.Details;list.FullRowSelect=true;list.MultiSelect=false;list.HideSelection=false;list.BackColor=Theme.Surface;list.ForeColor=ForeColor;list.BorderStyle=Forms.BorderStyle.None;
        list.Columns.Add("名称",480);list.Columns.Add("类型",100);list.Columns.Add("大小",100);list.Columns.Add("更新时间",170);var directoryCard=new GlassPanel{Dock=Forms.DockStyle.Fill,Padding=new Forms.Padding(12),Margin=Forms.Padding.Empty};directoryCard.Controls.Add(new ScrollFrame(list));layout.Controls.Add(directoryCard,0,2);
        Theme.StyleDirectory(list);
        status.Dock=Forms.DockStyle.Fill;status.Padding=new Forms.Padding(0,12,0,0);status.ForeColor=Theme.Muted;var footer=new Forms.TableLayoutPanel {Dock=Forms.DockStyle.Fill,RowCount=2,ColumnCount=1};footer.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,36));footer.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Percent,100));footer.Controls.Add(status,0,0);downloadStatus.Dock=Forms.DockStyle.Fill;downloadStatus.ForeColor=Theme.Muted;footer.Controls.Add(downloadStatus,0,1);layout.Controls.Add(footer,0,3);
        downloadMonitor.Tick+=delegate {downloadStatus.Text=WallpaperDownloads.Shared.Status;};downloadMonitor.Start();downloadStatus.Text=WallpaperDownloads.Shared.Status;
        search.TextChanged+=delegate { Render(); };
        list.DoubleClick+=async delegate { if(!busy&&list.SelectedItems.Count>0) { var e=(QuarkEntry)list.SelectedItems[0].Tag; if(e.dir) {var next=new List<KeyValuePair<string,string>>(route);next.Add(new KeyValuePair<string,string>(e.fid,e.file_name));await Navigate(next);}else ShowPreview(); } };
        download.Enabled=false;download.Click+=delegate {DownloadSelected();};
        preview.Enabled=false;preview.Click+=delegate {ShowPreview();};
        list.SelectedIndexChanged+=delegate {download.Enabled=!busy&&list.SelectedItems.Count>0&&(((QuarkEntry)list.SelectedItems[0].Tag).IsVideo||((QuarkEntry)list.SelectedItems[0].Tag).IsImage||((QuarkEntry)list.SelectedItems[0].Tag).IsPackage);preview.Enabled=!busy&&list.SelectedItems.Count>0&&(((QuarkEntry)list.SelectedItems[0].Tag).IsImage||((QuarkEntry)list.SelectedItems[0].Tag).IsVideo||((QuarkEntry)list.SelectedItems[0].Tag).IsPackage); if(!busy&&list.SelectedItems.Count>0) {var e=(QuarkEntry)list.SelectedItems[0].Tag;status.Text=e.dir?"双击进入文件夹":(e.IsVideo||e.IsPackage)?"双击查看视频封面 · 不播放视频":e.IsImage?"双击放大图片":"此文件不支持图片预览。";} };
        up.Click+=async delegate {if(route.Count>1)await Navigate(route.Take(route.Count-1).ToList());};
        home.Click+=async delegate {await Navigate(HomeRoute());};
        refresh.Click+=async delegate {if(resolveSourcePath&&route.Count==0)await OpenSourcePath();else await Navigate(new List<KeyValuePair<string,string>>(route));};
        Shown+=async delegate {if(resolveSourcePath)await OpenSourcePath();else await Navigate(initialFolder==QuarkDirectoryClient.DailyId&&shareId==QuarkSources.DefaultShare?HomeRoute():new List<KeyValuePair<string,string>>{new KeyValuePair<string,string>(initialFolder,initialName)});if(!IsDisposed)list.Focus();};
        Disposed+=delegate {if(resourcesDisposed)return;resourcesDisposed=true;downloadMonitor.Dispose();lifetime.Cancel();client.Dispose();lifetime.Dispose();};
    }
    async Task OpenSourcePath(){busy=true;up.Enabled=refresh.Enabled=home.Enabled=false;breadcrumb.Text="正在解析真实网盘路径……";try{var path=await QuarkPathIndex.ResolveAsync(client,initialFolder,lifetime.Token,s=>{if(!IsDisposed)status.Text=s;});if(IsDisposed)return;busy=false;await Navigate(path);}catch(Exception e){if(!IsDisposed){breadcrumb.Text=QuarkSources.Url(shareId,initialFolder);status.Text="路径补查未完成："+e.Message+"，点击刷新重试。";}}finally{if(!IsDisposed){busy=false;home.Enabled=true;refresh.Enabled=true;}}}
    List<KeyValuePair<string,string>> HomeRoute(){if(resolveSourcePath)return new List<KeyValuePair<string,string>>{new KeyValuePair<string,string>(QuarkPathIndex.Root(shareId),QuarkPathIndex.RootName(shareId))};return shareId==QuarkSources.NewShare?new List<KeyValuePair<string,string>>{new KeyValuePair<string,string>(QuarkSources.NewRoot,"精选与私藏壁纸")}:initialFolder==QuarkDirectoryClient.LibraryId?new List<KeyValuePair<string,string>>{new KeyValuePair<string,string>(QuarkDirectoryClient.LibraryId,"动态壁纸库")}:QuarkDirectoryClient.DailyRoute();}
    void DownloadSelected() {
        if(busy||list.SelectedItems.Count==0)return;var entry=(QuarkEntry)list.SelectedItems[0].Tag;
        status.Text=WallpaperDownloads.Shared.Enqueue(entry,route.Last().Key,shareId)?"已加入下载队列，可继续浏览、预览或关闭本窗口。":"该文件已在下载队列中，或不支持作为壁纸。";
        downloadStatus.Text=WallpaperDownloads.Shared.Status;
    }
    void ShowPreview() {if(busy||list.SelectedItems.Count==0)return;var entry=(QuarkEntry)list.SelectedItems[0].Tag;if(!entry.IsImage&&!entry.IsVideo&&!entry.IsPackage)return;ArtworkPreview existing;if(previews.TryGetValue(entry.fid,out existing)&&!existing.IsDisposed){existing.Activate();return;}var form=new ArtworkPreview(new QuarkDirectoryClient(shareId),entry,Icon,true);previews[entry.fid]=form;form.FormClosed+=delegate {previews.Remove(entry.fid);};form.Show(TopLevelControl as Forms.Form);}
    async Task Navigate(List<KeyValuePair<string,string>> target) {
        if(busy||target.Count==0)return;busy=true;up.Enabled=refresh.Enabled=home.Enabled=false;list.UseWaitCursor=true;status.Text="正在读取夸克文件列表……";
        try {
            var result=await client.ListAsync(target.Last().Key,lifetime.Token);
            if(IsDisposed)return;entries=QuarkSources.Visible(shareId,target.Last().Key,result);route.Clear();route.AddRange(target);breadcrumb.Text=string.Join("  /  ",route.Select(r=>r.Value));search.Clear();Render();status.Text=entries.Count+" 项 · 实时读取夸克公开分享 · 双击进入文件夹";
        }catch(OperationCanceledException){if(!IsDisposed)status.Text="读取超时，请点击刷新重试。";}
        catch(Exception e){if(!IsDisposed)status.Text="读取失败："+e.Message+"。可点击首页或刷新重试。";}
        finally {if(!IsDisposed){busy=false;up.Enabled=route.Count>1;refresh.Enabled=route.Count>0;home.Enabled=true;list.UseWaitCursor=false;}}
    }
    void Render() {
        list.BeginUpdate();list.Items.Clear();
        foreach(var e in entries.Where(e=>string.IsNullOrWhiteSpace(search.Text)||e.file_name.IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)>=0)) {
            var item=new Forms.ListViewItem(e.file_name){Tag=e};item.SubItems.Add(e.dir?"文件夹":e.IsPackage?"场景/视频包":e.IsVideo?"动态视频":e.IsImage?"静态图片":Path.GetExtension(e.file_name));item.SubItems.Add(e.dir?"—":(e.size/1048576.0).ToString("F1")+" MB");
            item.SubItems.Add(DateTimeOffset.FromUnixTimeMilliseconds(e.updated_at).ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd HH:mm"));list.Items.Add(item);
        }
        list.EndUpdate();
    }
}

public static class QuarkSources {
 public const string DefaultShare="e62f6160815c",NewShare="4748b7a3769b",NewRoot="69e0df9705f54a399c61eff068a1b176";
 public static readonly string[] VisibleRoots={"c6a36bf606504acfad9f2ce24913c585","51e8c1d2d5394760801b24893a3b38f8"};
 static readonly string[] HiddenFolders={"a39d50111806429ba5dea2fec7c42dbc","3193487889244f9d97a1e8db2ebfc064","d21c732c0ed5420b92d7bc842586dc59"};
 public static void ValidateShare(string share){if(share!=DefaultShare&&share!=NewShare)throw new IOException("未配置的夸克来源。");}
 public static string ShareFromUrl(string url){Uri uri;if(!Uri.TryCreate(url,UriKind.Absolute,out uri)||uri.Scheme!="https"||uri.Host!="pan.quark.cn")throw new IOException("没有可用的夸克来源。");string[] parts=uri.AbsolutePath.Trim('/').Split('/');if(parts.Length!=2||parts[0]!="s")throw new IOException("夸克分享链接无效。");ValidateShare(parts[1]);return parts[1];}
 public static string FileId(string key,string share){ValidateShare(share);string prefix="quark:"+share+":";string fid=key??"";if(fid.StartsWith(prefix,StringComparison.Ordinal))fid=fid.Substring(prefix.Length);else if(share!=DefaultShare)throw new IOException("文件编号与分享来源不匹配。");if(fid.Length==0||fid.Length>64||fid.Any(c=>!Uri.IsHexDigit(c)))throw new IOException("文件编号无效。");return fid;}
 public static string SourceKey(string share,string fid){ValidateShare(share);return share==DefaultShare?fid:"quark:"+share+":"+fid;}
 public static string Url(string share,string folder){ValidateShare(share);return "https://pan.quark.cn/s/"+share+"#/list/share/"+folder;}
 public static bool HiddenLegacyPackage(QuarkEntry entry){string name=entry.file_name??"";return !entry.dir&&Path.GetExtension(name).Equals(".zip",StringComparison.OrdinalIgnoreCase)&&(name.Contains("最强互动壁纸")||name.Contains("平板与手机版本解压安装即可"));}
 public static List<QuarkEntry> Visible(string share,string folder,IEnumerable<QuarkEntry> entries){if(share!=NewShare)return entries.Where(e=>share!=DefaultShare||(!HiddenLegacyPackage(e)&&!(e.dir&&((e.file_name??"").Contains("竖屏动态壁纸素材")||(e.file_name??"").Contains("时间变化壁纸"))))).ToList();return entries.Where(e=>!(e.dir&&(e.file_name??"").Contains("随时间变化壁纸"))&&!HiddenFolders.Contains(e.fid)&&(folder!=NewRoot||(e.dir&&VisibleRoots.Contains(e.fid)))).ToList();}
}
