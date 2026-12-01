using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Serialization;
using System.IO.Pipes;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using Forms = System.Windows.Forms;
using W = System.Windows;
using Media = System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;

public class Preferences {
    public int Minutes = 360;
    public int Version = 0;
    public bool Rotate = true;
    public bool Random = false;
    public bool IdleDownload = true;
    public bool ScreenSaver = false;
    public bool OriginalSceneEffects = false;
    public bool LockScreen = true;
    public int ScreenSaverMinutes = 10;
    public string Current = "";
}

static class DesktopHost {
    [ComImport,Guid("56FDF344-FD6D-11D0-958A-006097C9A090")] class TaskbarListClass {}
    [ComImport,Guid("56FDF342-FD6D-11D0-958A-006097C9A090"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ITaskbarList {
        [PreserveSig]int HrInit();[PreserveSig]int AddTab(IntPtr hwnd);[PreserveSig]int DeleteTab(IntPtr hwnd);[PreserveSig]int ActivateTab(IntPtr hwnd);[PreserveSig]int SetActiveAlt(IntPtr hwnd);
    }
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int command);
    public static void HideTaskbarEntry(IntPtr child) {
        if(child==IntPtr.Zero)return;
        SetWindowLong(child,-20,(GetWindowLong(child,-20)&~0x00040000)|0x08000080);
        ITaskbarList taskbar=null;
        try {taskbar=(ITaskbarList)new TaskbarListClass();if(taskbar.HrInit()==0)taskbar.DeleteTab(child);}catch(COMException){}finally{if(taskbar!=null)Marshal.ReleaseComObject(taskbar);}
    }
    public delegate bool EnumProc(IntPtr hwnd, IntPtr param);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc proc, IntPtr param);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint timeout, out IntPtr result);
    [DllImport("user32.dll", SetLastError=true)] static extern IntPtr SetParent(IntPtr child, IntPtr parent);
    [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [StructLayout(LayoutKind.Sequential)] struct WindowRect {public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out WindowRect rect);
    [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref Point p);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", SetLastError=true)] static extern bool SetLayeredWindowAttributes(IntPtr h, uint colorKey, byte alpha, uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint command);
    public static void KeepBehindIcons(IntPtr child, IntPtr host) {
        if(child==IntPtr.Zero||host==IntPtr.Zero||!IsWindow(child)||GetParent(child)!=host)return;
        // Recover external moves/resizes without repainting a correctly positioned surface.
        WindowRect actual;Rectangle screen=Forms.Screen.PrimaryScreen.Bounds;
        if(GetWindowRect(child,out actual)&&(actual.Left!=screen.Left||actual.Top!=screen.Top||actual.Right!=screen.Right||actual.Bottom!=screen.Bottom)){
            Point origin=new Point(screen.Left,screen.Top);
            if(ScreenToClient(host,ref origin))SetWindowPos(child,IntPtr.Zero,origin.X,origin.Y,screen.Width,screen.Height,0x0014);
        }
        IntPtr view=FindWindowEx(host,IntPtr.Zero,"SHELLDLL_DefView",null);
        if(view!=IntPtr.Zero && GetWindow(child,3)!=view)
            SetWindowPos(child,view,0,0,0,0,0x0013);
    }
    public static void SetOpacity(IntPtr child,byte alpha){if(IsWindow(child)){SetWindowLong(child,-20,GetWindowLong(child,-20)|0x00080000);SetLayeredWindowAttributes(child,0,alpha,2);}}
    public static IntPtr Attach(IntPtr child,byte initialAlpha=255) {
        ShowWindow(child,0);
        IntPtr progman = FindWindow("Progman", null), result;
        if (progman == IntPtr.Zero) throw new Exception("找不到 Windows 桌面。请确认资源管理器正在运行。");
        SendMessageTimeout(progman, 0x052c, new IntPtr(0xD), new IntPtr(1), 2, 1000, out result);
        IntPtr worker = IntPtr.Zero;
        IntPtr insertAfter = IntPtr.Zero;
        IntPtr iconView = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        IntPtr background = FindWindowEx(progman, IntPtr.Zero, "WorkerW", null);
        // Windows 11: static background is itself a child of Progman.
        // A child placed inside that background can be occluded by its compositor.
        // Make our surface a sibling, immediately behind the desktop icon view.
        if (iconView != IntPtr.Zero && background != IntPtr.Zero) {
            worker = progman;
            insertAfter = iconView;
        }
        if (worker == IntPtr.Zero) EnumWindows(delegate(IntPtr top, IntPtr unused) {
            if (FindWindowEx(top, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero) {
                worker = FindWindowEx(IntPtr.Zero, top, "WorkerW", null);
                if (worker != IntPtr.Zero) return false;
            }
            return true;
        }, IntPtr.Zero);
        if (worker == IntPtr.Zero) throw new Exception("当前 Windows 桌面结构暂不支持嵌入，请勿关闭资源管理器。");
        int style = GetWindowLong(child, -16);
        SetWindowLong(child, -16, (style & ~unchecked((int)0x80CF0000)) | 0x40000000);
        SetWindowLong(child, -20, (GetWindowLong(child, -20) & ~0x00040000) | 0x08000080);
        // A raised desktop has no GDI redirection bitmap. Its child surfaces
        // must be layered even when fully opaque, otherwise nothing is composed.
        if (worker == progman) {
            SetWindowLong(child, -20, GetWindowLong(child, -20) | 0x00080000);
            if (!SetLayeredWindowAttributes(child, 0, initialAlpha, 2)) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "启用桌面合成失败");
        }
        if(initialAlpha<255)SetOpacity(child,initialAlpha);
        SetParent(child, worker);
        if (GetParent(child) != worker) throw new Exception("无法将视频窗口放到桌面背景层。");
        Rectangle bounds = Forms.Screen.PrimaryScreen.Bounds;
        Point origin = new Point(bounds.X, bounds.Y);
        ScreenToClient(worker, ref origin);
        if (!SetWindowPos(child, insertAfter, origin.X, origin.Y, bounds.Width, bounds.Height, 0x0070)) throw new Exception("桌面视频尺寸设置失败。");
        HideTaskbarEntry(child);
        return worker;
    }
}

class Player : IDisposable {
    public readonly Player Video;
    public IntPtr Host;
    Process process;
    Task startingVideo;
    readonly Forms.Timer releaseVideo=new Forms.Timer {Interval=30000};
    readonly RendererLifetime rendererLifetime=new RendererLifetime();
    readonly string pipeName = "Shijing-" + Guid.NewGuid().ToString("N");
    readonly JavaScriptSerializer json = new JavaScriptSerializer();
    readonly Forms.Timer monitor = new Forms.Timer();
    readonly Action<string> report;
    readonly Action opened;
    bool pending, disposed, stillImage;
    string loadingPath="",readyPath="",loadError="";
    IntPtr videoWindow;
    SceneSurface scene,pendingScene;int sceneGeneration;
    int taskbarTick;
    DateTime loadStarted;
    public TimeSpan Position { get { if(process==null)return TimeSpan.Zero;var data=Query("time-pos"); return data==null?TimeSpan.Zero:TimeSpan.FromSeconds(Convert.ToDouble(data)); } }
    object Exchange(object[] command) {
        using(var pipe=new NamedPipeClientStream(".",pipeName,PipeDirection.InOut)) {
            pipe.Connect(1500);
            using(var writer=new StreamWriter(pipe,new System.Text.UTF8Encoding(false),1024,true))
            using(var reader=new StreamReader(pipe,System.Text.Encoding.UTF8,false,1024,true)) {
                writer.AutoFlush=true;
                writer.WriteLine(json.Serialize(new { command=command, request_id=1 }));
                for(int n=0;n<30;n++) {
                    var task=reader.ReadLineAsync();
                    if(!task.Wait(1500)) throw new TimeoutException("视频渲染器响应超时");
                    if(task.Result==null)throw new IOException("视频渲染器已断开");
                    var reply=json.Deserialize<Dictionary<string,object>>(task.Result);
                    if(!reply.ContainsKey("request_id"))continue;
                    if(Convert.ToString(reply["error"])!="success")return null;
                    return reply.ContainsKey("data")?reply["data"]:null;
                }
                throw new IOException("未收到视频渲染器响应");
            }
        }
    }
    object Query(string property) { return Exchange(new object[]{"get_property",property}); }
    public void Pause() { Exchange(new object[]{"set_property","pause",true}); }
    public void Play() { Exchange(new object[]{"set_property","pause",false}); }
    public Player(Action<string> report, Action opened) {
        Video=this;this.report=report;this.opened=opened;monitor.Interval=500;
            monitor.Tick+=delegate {
                if(scene==null&&pendingScene==null&&process!=null&&!process.HasExited) {DesktopHost.KeepBehindIcons(videoWindow,Host);if(++taskbarTick%10==0)DesktopHost.HideTaskbarEntry(videoWindow);}
                if(!pending)return;
                try {
                    object time=Query("time-pos");
                    if(string.Equals(Convert.ToString(Query("path")),loadingPath,StringComparison.OrdinalIgnoreCase)&&Convert.ToInt32(Query("width"))>0&&(stillImage||time!=null&&Convert.ToDouble(time)>0)) { pending=false;readyPath=loadingPath;monitor.Interval=1000;if(scene!=null){scene.Dispose();scene=null;}DesktopHost.HideTaskbarEntry(videoWindow); report("OPEN mpv "+Query("width")+"x"+Query("height")); opened(); }
                    else if((DateTime.Now-loadStarted).TotalSeconds>15) { pending=false;loadError="壁纸未能开始显示"; report("ERROR "+loadError); }
                } catch(Exception e) { pending=false;loadError=e.Message; report("ERROR "+e.Message); }
            };
        releaseVideo.Tick+=delegate{releaseVideo.Stop();if(scene!=null&&!pending&&pendingScene==null&&(startingVideo==null||startingVideo.IsCompleted))ReleaseVideo();};
    }
    Task EnsureVideoAsync(){if(process!=null&&!process.HasExited&&DesktopHost.IsWindow(videoWindow))return Task.FromResult(0);if(startingVideo!=null&&!startingVideo.IsCompleted)return startingVideo;return startingVideo=StartVideoAsync();}
    async Task StartVideoAsync(){
        ReleaseVideo();string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","mpv.exe");
        if(!File.Exists(exe))throw new FileNotFoundException("缺少 runtime/mpv.exe",exe);
        process=new Process {StartInfo=new ProcessStartInfo {FileName=exe,UseShellExecute=false,CreateNoWindow=true,
            Arguments="--no-config --idle=yes --force-window=yes --show-in-taskbar=no --taskbar-progress=no --focus-on=never --auto-window-resize=no --no-audio --loop-file=inf --image-display-duration=inf --no-osc --no-border --window-dragging=no --input-builtin-dragging=no --input-cursor=no --input-cursor-passthrough=yes --input-default-bindings=no --input-vo-keyboard=no --vo=gpu --gpu-api=d3d11 --d3d11-flip=no --hwdec=auto-safe --video-unscaled=no --panscan=1 --keepaspect=yes --video-align-x=0 --video-align-y=0 --cache=no --demuxer-max-bytes=32MiB --demuxer-max-back-bytes=0 --title=Shijing-Video --input-ipc-server=\\\\.\\pipe\\"+pipeName
        }};
        try{process.Start();rendererLifetime.Attach(process);var wait=Stopwatch.StartNew();
            while(wait.ElapsedMilliseconds<5000){if(disposed)throw new OperationCanceledException();process.Refresh();if(process.HasExited)throw new IOException("视频渲染器启动失败");if(process.MainWindowHandle!=IntPtr.Zero)break;await Task.Delay(30);}
            if(disposed)throw new OperationCanceledException();if(process.MainWindowHandle==IntPtr.Zero)throw new TimeoutException("视频窗口未创建");videoWindow=process.MainWindowHandle;Host=DesktopHost.Attach(videoWindow);
        }catch{ReleaseVideo();throw;}
    }
    void ReleaseVideo(){rendererLifetime.Dispose();if(process!=null){process.Dispose();process=null;}videoWindow=IntPtr.Zero;}
    public bool IsReady(string path){return string.Equals(readyPath,path,StringComparison.OrdinalIgnoreCase);}
    public async void Play(string path) {
        if(CatalogStore.IsScenePath(path)&&string.Equals(loadingPath,path,StringComparison.OrdinalIgnoreCase)&&(pendingScene!=null&&pendingScene.UsesOriginalEffects==SceneSurface.OriginalEffects||scene!=null&&readyPath==path&&scene.UsesOriginalEffects==SceneSurface.OriginalEffects))return;
        int generation=++sceneGeneration;releaseVideo.Stop();if(pendingScene!=null){pendingScene.Dispose();pendingScene=null;}
        if(CatalogStore.IsScenePath(path)){PlayScene(path,sceneGeneration);return;}
        pending=false;readyPath="";loadError="";stillImage=CatalogStore.IsImagePath(path);loadingPath=path;try {await EnsureVideoAsync();if(disposed||generation!=sceneGeneration)return;Exchange(new object[]{"loadfile",path,"replace"}); Exchange(new object[]{"set_property","pause",stillImage});
        DesktopHost.KeepBehindIcons(videoWindow,Host);
        DesktopHost.HideTaskbarEntry(videoWindow);
        loadStarted=DateTime.Now; pending=true;monitor.Interval=100;monitor.Start();
        }catch(Exception e){if(!disposed&&generation==sceneGeneration){loadError=e.Message;report("ERROR "+e.Message);}}
    }
    async void PlayScene(string path,int generation){
        pending=false;readyPath="";loadError="";loadingPath=path;var next=new SceneSurface();pendingScene=next;
        try{await next.LoadScene(path,true,delegate{monitor.Stop();if(scene!=null)scene.SuspendPlacement();});if(disposed||generation!=sceneGeneration){next.Dispose();return;}var previous=scene;scene=next;pendingScene=null;Host=next.Host;readyPath=path;if(previous!=null)previous.Dispose();else if(process!=null&&(startingVideo==null||startingVideo.IsCompleted))Exchange(new object[]{"stop"});monitor.Stop();releaseVideo.Start();report("OPEN scene");opened();
            try{var store=new CatalogStore();var entries=await System.Threading.Tasks.Task.Run(()=>store.Read());var entry=entries.Entries.Find(e=>string.Equals(store.LocalPath(e),path,StringComparison.OrdinalIgnoreCase));if(entry!=null){await System.Threading.Tasks.Task.Delay(3000);if(!disposed&&generation==sceneGeneration&&!next.IsDisposed)await ThumbnailStore.SaveSceneAsync(next,store,entry);}}catch{}
        }catch(Exception e){next.Dispose();if(!disposed&&generation==sceneGeneration){pendingScene=null;if(scene!=null)scene.ResumePlacement();else if(process!=null&&!process.HasExited)monitor.Start();loadError=e.Message;report("DETAIL scene switch "+e);report("ERROR "+e.Message);}}
    }
    public async System.Threading.Tasks.Task WaitForReadyAsync(string path) {
        var watch=Stopwatch.StartNew();
        while(!disposed&&string.Equals(loadingPath,path,StringComparison.OrdinalIgnoreCase)) {
            if(string.Equals(readyPath,path,StringComparison.OrdinalIgnoreCase))return;
            if(!string.IsNullOrEmpty(loadError))throw new IOException(loadError);
            if(watch.ElapsedMilliseconds>(CatalogStore.IsScenePath(path)?50000:17000))throw new TimeoutException("下一张壁纸加载超时，原文件未删除。");
            await System.Threading.Tasks.Task.Delay(80);
        }
        throw new IOException("壁纸切换已改变，原文件未删除。");
    }
    public void Dispose() {
        if(disposed)return; disposed=true;sceneGeneration++;if(scene!=null)scene.Dispose();if(pendingScene!=null)pendingScene.Dispose(); monitor.Dispose();releaseVideo.Dispose();ReleaseVideo();
    }
}

class MainForm : StarForm {
    readonly EventWaitHandle showRequest=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\ShijingShowMain");
    IdleUpdater updater;
    bool scanning,deleting;
    string deletingPath="";
    DateTime nextScan=DateTime.MinValue;
    readonly string root = AppDomain.CurrentDomain.BaseDirectory;
    readonly string library;
    readonly string settingsFile;
    readonly CatalogStore catalog = new CatalogStore();
    WallpaperEntry[] visibleEntries = new WallpaperEntry[0];
    readonly Forms.CheckBox favoritesOnly = new StarToggle();
    readonly HeartButton favoriteButton = new HeartButton();
    readonly HeartButton dislikeButton = new HeartButton {Negative=true};
    readonly Icon appIcon = new Icon(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Shijing.ico"));
    DateTime catalogStamp = DateTime.MinValue;
    bool externalResume;
    Preferences prefs = new Preferences();
    readonly SmoothWallpaperList list = new SmoothWallpaperList();
    readonly CoverPicture hero = new CoverPicture {Dock=Forms.DockStyle.Fill};
    readonly Forms.Label heroTitle=new Forms.Label {Dock=Forms.DockStyle.Top,Height=32,AutoEllipsis=true};
    readonly Forms.Label heroHint=new Forms.Label {Dock=Forms.DockStyle.Top,Height=25,Text="选择壁纸查看封面 · 双击应用到桌面",ForeColor=Theme.Muted};
    readonly SemaphoreSlim heroGate=new SemaphoreSlim(1);int heroVersion;string heroId="";readonly CancellationTokenSource heroLifetime=new CancellationTokenSource();
    readonly SelectableText status = new SelectableText();
    readonly SelectableText downloadStatus = new SelectableText();
    readonly SelectableText selectedPath = new SelectableText();
    QuarkDirectoryForm dailyWindow;
    ExplorerForm explorerWindow;
    readonly Forms.Label info = new Forms.Label();
    readonly Forms.NumericUpDown minutes = new Forms.NumericUpDown();
    readonly Forms.CheckBox rotate = new StarToggle(), random = new StarToggle();
    readonly Forms.Timer timer = new Forms.Timer(), health = new Forms.Timer(), testTimer = new Forms.Timer();
    readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
    readonly Random rng = new Random();
    Player player;
    WallpaperScreenSaver saver;
    LockScreenWallpaper lockScreen;
    RowThumbnailCache rowThumbnails;
    uint saverAttempt;
    bool replacingRandom;
    readonly HashSet<string> randomDeleting=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    bool exiting, paused, testing;
    int testPhase, openedCount;
    string[] files = new string[0];
    string current = "";
    public MainForm(bool test,bool startup=false) {
        testing=test;
        library=catalog.Videos;
        settingsFile=Path.Combine(root,"data","dynamic-settings.xml");
        Directory.CreateDirectory(library);
        try { using(var f=File.OpenRead(settingsFile)) prefs=(Preferences)new XmlSerializer(typeof(Preferences)).Deserialize(f); } catch { }
        SceneSurface.OriginalEffects=prefs.OriginalSceneEffects;
        if(prefs.Version<2) { prefs.Minutes=360; prefs.Version=2; }
        lockScreen=new LockScreenWallpaper(catalog,()=>current){Enabled=prefs.LockScreen};
        QuarkBrowser.Initialize(this);
        Text="拾景";
        Icon=appIcon;
        Size=new Size(1220,800); MinimumSize=new Size(1100,700); StartPosition=Forms.FormStartPosition.CenterScreen;
        Font=new Font("Microsoft YaHei UI",10); BackColor=Theme.Background; ForeColor=Theme.Text;DoubleBuffered=true;
        var layout=new AuroraLayout { Dock=Forms.DockStyle.Fill, Padding=new Forms.Padding(32), RowCount=6, ColumnCount=1 };
        foreach(int h in new[]{60,48,0,68,60,52}) layout.RowStyles.Add(new Forms.RowStyle(h==0?Forms.SizeType.Percent:Forms.SizeType.Absolute,h==0?100:h));
        Controls.Add(layout);
        var header=new Forms.TableLayoutPanel {Dock=Forms.DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Forms.Padding.Empty};
        header.ColumnStyles.Add(new Forms.ColumnStyle(Forms.SizeType.Percent,100));header.ColumnStyles.Add(new Forms.ColumnStyle(Forms.SizeType.Absolute,370));
        header.Controls.Add(new Forms.Label {Text="拾景  /  SCENORA",Font=new Font(Font.FontFamily,22,FontStyle.Bold),AutoSize=true},0,0);header.Controls.Add(new StarBanner {Dock=Forms.DockStyle.Fill},1,0);layout.Controls.Add(header,0,0);
        info.Text="本地视频 · 静音循环 · 无需 Steam"; info.AutoSize=true; info.ForeColor=Theme.Muted; var details=new Forms.Panel {Dock=Forms.DockStyle.Fill};info.Dock=Forms.DockStyle.Top;selectedPath.Dock=Forms.DockStyle.Bottom;selectedPath.Height=22;selectedPath.Text=catalog.Videos;details.Controls.Add(selectedPath);details.Controls.Add(info);layout.Controls.Add(details,0,1);
        list.Dock=Forms.DockStyle.Fill; list.BackColor=Theme.Surface; list.ForeColor=ForeColor; list.ItemHeight=72;
        rowThumbnails=new RowThumbnailCache(catalog,delegate{if(!IsDisposed&&!list.IsDisposed)list.Invalidate();});
        ThumbnailStore.Updated+=OnThumbnailUpdated;
        list.DrawItem+=DrawWallpaperRow;
        list.DoubleClick+=delegate { Safe(PlaySelected); };
        var libraryBody=new Forms.TableLayoutPanel {Dock=Forms.DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Forms.Padding.Empty};
        libraryBody.ColumnStyles.Add(new Forms.ColumnStyle(Forms.SizeType.Percent,57));libraryBody.ColumnStyles.Add(new Forms.ColumnStyle(Forms.SizeType.Percent,43));
        var previewCard=new GlassPanel {ClearSurface=true,BackColor=Color.Transparent,Dock=Forms.DockStyle.Fill,Margin=new Forms.Padding(0,0,20,0),Padding=new Forms.Padding(16)};
        var previewLayout=new Forms.TableLayoutPanel {Dock=Forms.DockStyle.Fill,RowCount=3,ColumnCount=1};previewLayout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Percent,100));previewLayout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,38));previewLayout.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,28));
        heroTitle.Font=new Font(Font.FontFamily,13,FontStyle.Bold);heroTitle.Padding=new Forms.Padding(0,7,0,0);previewLayout.Controls.Add(hero,0,0);previewLayout.Controls.Add(heroTitle,0,1);previewLayout.Controls.Add(heroHint,0,2);previewCard.Controls.Add(previewLayout);hero.DoubleClick+=delegate{Safe(PlaySelected);};
        var libraryCard=new GlassPanel{ClearSurface=true,BackColor=Color.Transparent,Dock=Forms.DockStyle.Fill,Margin=Forms.Padding.Empty,Padding=new Forms.Padding(10)};var libraryLabel=new Forms.Label {Text="我的壁纸",Dock=Forms.DockStyle.Top,Height=38,Padding=new Forms.Padding(8,4,0,0),Font=new Font(Font.FontFamily,12,FontStyle.Bold)};libraryCard.Controls.Add(list);libraryCard.Controls.Add(libraryLabel);libraryBody.Controls.Add(previewCard,0,0);libraryBody.Controls.Add(libraryCard,1,0);layout.Controls.Add(libraryBody,0,2);
        list.SelectedIndexChanged+=delegate { UpdateHeart();UpdateHero();selectedPath.Text=list.SelectedIndex>=0&&list.SelectedIndex<visibleEntries.Length?catalog.LocalPath(visibleEntries[list.SelectedIndex]):catalog.Videos; };
        var buttons=new Forms.FlowLayoutPanel { BackColor=Color.Transparent, Dock=Forms.DockStyle.Fill, Padding=new Forms.Padding(0,16,0,0), WrapContents=false, Margin=Forms.Padding.Empty };
        buttons.Controls.Add(Button("下一张",delegate { Next(); }));
        buttons.Controls.Add(Button("刷新列表",delegate { ScanLocalFiles(); }));
        buttons.Controls.Add(favoriteButton);buttons.Controls.Add(dislikeButton);
        buttons.Controls.Add(Button("收藏",delegate {using(var favorites=new FavoritesForm(catalog,appIcon,delegate(WallpaperEntry entry){if(catalog.Cached(entry))Play(catalog.LocalPath(entry));else SetStatus("壁纸已清理，请在喜欢列表中点击重新下载。");})){favorites.ShowDialog(this);LoadFiles();}}));
        buttons.Controls.Add(Button("删除壁纸",delegate { DeleteSelected(); }));
        layout.Controls.Add(buttons,0,3);
        var options=new DarkFlowPanel { Dock=Forms.DockStyle.Fill, Padding=new Forms.Padding(0,18,0,0), WrapContents=false, Margin=Forms.Padding.Empty };
        rotate.Text="自动轮播"; rotate.AutoSize=true; rotate.Checked=prefs.Rotate;
        rotate.FlatStyle=Forms.FlatStyle.Flat;rotate.ForeColor=Theme.Text;
        minutes.Minimum=1; minutes.Maximum=24; minutes.Value=Math.Max(1,Math.Min(24,prefs.Minutes/60)); minutes.Width=70;
        random.Text="随机顺序"; random.AutoSize=true; random.Checked=prefs.Random;
        random.FlatStyle=Forms.FlatStyle.Flat;random.ForeColor=Theme.Text;minutes.BackColor=Theme.Raised;minutes.ForeColor=Theme.Text;
        rotate.Margin=new Forms.Padding(0,5,20,0); minutes.Margin=new Forms.Padding(0,2,8,0); random.Margin=new Forms.Padding(24,5,28,0);
        options.Controls.AddRange(new Forms.Control[]{rotate,minutes,new Forms.Label {Text="小时",AutoSize=true,Margin=new Forms.Padding(0,5,0,0)},random,favoritesOnly});
        var idleOption=new StarToggle {Text="闲置 10 分钟后更新",AutoSize=true,Checked=prefs.IdleDownload,FlatStyle=Forms.FlatStyle.Flat,Margin=new Forms.Padding(24,5,0,0)};
        updater=new IdleUpdater(catalog,delegate(string message){if(!IsDisposed)BeginInvoke(new Action(delegate {SetStatus(message);}));});updater.Enabled=prefs.IdleDownload;
        idleOption.CheckedChanged+=delegate {prefs.IdleDownload=idleOption.Checked;updater.Enabled=idleOption.Checked;Save();};options.Controls.Add(idleOption);
        var settingsWindow=new StarForm {Text="拾景设置",Icon=appIcon,Size=new Size(560,790),FormBorderStyle=Forms.FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,StartPosition=Forms.FormStartPosition.CenterParent,BackColor=Theme.Background,ForeColor=Theme.Text,Font=Font};
        options.Controls.Clear();options.AutoScroll=true;options.Padding=new Forms.Padding(24);options.FlowDirection=Forms.FlowDirection.TopDown;options.WrapContents=false;
        var rotationRow=new Forms.FlowLayoutPanel {Width=350,Height=48,Margin=Forms.Padding.Empty};
        rotate.Margin=new Forms.Padding(0,5,14,0);rotationRow.Controls.AddRange(new Forms.Control[]{rotate,minutes,new Forms.Label {Text="小时",AutoSize=true,Margin=new Forms.Padding(0,5,0,0)}});
        options.Controls.Add(SettingsHeading("播放与轮播"));options.Controls.Add(rotationRow);options.Controls.Add(random);options.Controls.Add(favoritesOnly);options.Controls.Add(SettingsHeading("自动更新"));options.Controls.Add(idleOption);
        random.Margin=favoritesOnly.Margin=idleOption.Margin=new Forms.Padding(0,8,0,12);
        options.Controls.Add(SettingsHeading("MPKG 兼容性"));
        var originalScene=new StarToggle {Text="MPKG 原始效果模式",AutoSize=true,Checked=prefs.OriginalSceneEffects,Margin=new Forms.Padding(0,8,0,8)};
        options.Controls.Add(originalScene);
        options.Controls.Add(new Forms.Label {Text="关闭文字清理和额外时段选层，按作者设置播放。\n可能恢复时钟、文字等组件；开启后立即重载当前 MPKG。",AutoSize=true,MaximumSize=new Size(430,0),Margin=new Forms.Padding(0,0,0,12),ForeColor=Theme.Text});
        originalScene.CheckedChanged+=delegate{prefs.OriginalSceneEffects=originalScene.Checked;SceneSurface.OriginalEffects=originalScene.Checked;Save();foreach(var entry in visibleEntries)rowThumbnails.InvalidateEntry(entry.Id);heroId="";UpdateHero();if(CatalogStore.IsScenePath(current)&&player!=null)player.Play(current);};
        var saverOption=new StarToggle {Text="启用屏保（拾景运行时）",AutoSize=true,Checked=prefs.ScreenSaver,Margin=new Forms.Padding(0,8,0,12)};
        var saverMinutes=new Forms.NumericUpDown {Minimum=1,Maximum=240,Value=Math.Max(1,Math.Min(240,prefs.ScreenSaverMinutes)),Width=64};
        var saverRow=new Forms.FlowLayoutPanel {Width=400,Height=46};saverRow.Controls.Add(new Forms.Label{Text="闲置分钟",AutoSize=true,Margin=new Forms.Padding(0,8,10,0)});saverRow.Controls.Add(saverMinutes);saverRow.Controls.Add(Button("预览屏保",delegate{StartScreenSaver();}));
        saverOption.CheckedChanged+=delegate{prefs.ScreenSaver=saverOption.Checked;Save();};saverMinutes.ValueChanged+=delegate{prefs.ScreenSaverMinutes=(int)saverMinutes.Value;Save();};options.Controls.Add(SettingsHeading("屏保"));options.Controls.Add(saverOption);options.Controls.Add(saverRow);
        options.Controls.Add(new Forms.Label{Text="屏保使用另一张本地壁纸；移动鼠标或按键退出。",AutoSize=true,ForeColor=Theme.Muted});
        var lockOption=new StarToggle{Text="使用拾景壁纸作为 Windows 锁屏",AutoSize=true,Checked=prefs.LockScreen,Margin=new Forms.Padding(0,20,0,12)};
        lockOption.CheckedChanged+=delegate{prefs.LockScreen=lockOption.Checked;lockScreen.Enabled=lockOption.Checked;Save();lockScreen.Tick();};options.Controls.Add(SettingsHeading("锁屏"));options.Controls.Add(lockOption);
        options.Controls.Add(Button("锁屏换一张",delegate{if(!prefs.LockScreen){lockOption.Checked=true;}lockScreen.Refresh();lockScreen.Tick();}));
        var lockInfo=new Forms.Label{AutoSize=true,MaximumSize=new Size(410,0),ForeColor=Theme.Muted,Margin=new Forms.Padding(0,12,0,0)};options.Controls.Add(lockInfo);
        settingsWindow.Controls.Add(new ScrollFrame(options));var settingsButton=new GearButton {Anchor=Forms.AnchorStyles.Right|Forms.AnchorStyles.Top};settingsButton.Click+=delegate {settingsWindow.ShowDialog(this);};settingsButton.Anchor=Forms.AnchorStyles.Top|Forms.AnchorStyles.Right;settingsButton.Location=new Point(ClientSize.Width-42,10);Controls.Add(settingsButton);settingsButton.BringToFront();
        FormClosed+=delegate {settingsWindow.Dispose();};
        var favoriteBar=new Forms.FlowLayoutPanel {BackColor=Color.Transparent,Dock=Forms.DockStyle.Fill,WrapContents=false,Margin=Forms.Padding.Empty,Padding=new Forms.Padding(0,12,0,0)};
        favoritesOnly.Text="只看喜欢"; favoritesOnly.AutoSize=true; favoritesOnly.CheckedChanged+=delegate { Safe(LoadFiles); };
        favoritesOnly.FlatStyle=Forms.FlatStyle.Flat;favoritesOnly.ForeColor=Theme.Text;favoritesOnly.Margin=new Forms.Padding(0,8,0,12);
        favoriteButton.Click+=delegate { Safe(ToggleFavorite); };
        dislikeButton.Click+=delegate{Safe(delegate{if(list.SelectedIndex<0)return;var entry=visibleEntries[list.SelectedIndex];catalog.ToggleDisliked(entry.Id);LoadFiles();SetStatus(catalog.Read().Entries.Single(e=>e.Id==entry.Id).Disliked?"已标记不喜欢：后续随机抽选将排除此壁纸，再次点击可取消。":"已取消不喜欢。之前的抽选历史仍会保留。");});};
        favoriteBar.Controls.AddRange(new Forms.Control[]{Button("每日更新目录",delegate { OpenDailyDirectory(); }),Button("探索",delegate {if(explorerWindow==null||explorerWindow.IsDisposed){explorerWindow=new ExplorerForm(appIcon);explorerWindow.Show(this);}else{explorerWindow.Show();explorerWindow.WindowState=Forms.FormWindowState.Normal;explorerWindow.Activate();}}),Button("查看来源目录",OpenSource),Button("打开 E 盘图库",delegate { Process.Start(catalog.Root); })});
        layout.Controls.Add(favoriteBar,0,4);
        status.Dock=Forms.DockStyle.Fill; status.ForeColor=Theme.Muted; status.Text="原文件播放 · 本地数量不限 · 每日更新五份"; var footer=new Forms.TableLayoutPanel {Dock=Forms.DockStyle.Fill,RowCount=2,ColumnCount=1};footer.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Absolute,24));footer.RowStyles.Add(new Forms.RowStyle(Forms.SizeType.Percent,100));footer.Controls.Add(status,0,0);downloadStatus.Dock=Forms.DockStyle.Fill;downloadStatus.ForeColor=Theme.Muted;footer.Controls.Add(downloadStatus,0,1);layout.Controls.Add(footer,0,5);
        rotate.CheckedChanged+=delegate { Safe(Configure); }; minutes.ValueChanged+=delegate { Safe(Configure); }; random.CheckedChanged+=delegate { Safe(Configure); };
        timer.Tick+=delegate { if(!paused && player!=null && saver==null && !replacingRandom) Safe(Next); };
        health.Interval=1000; health.Tick+=delegate {downloadStatus.Text=RandomWallpaperDownloads.Busy?RandomWallpaperDownloads.Status:WorkshopDownloads.Shared.PendingCount>0?WorkshopDownloads.Shared.Status:WallpaperDownloads.Shared.PendingCount>0?WallpaperDownloads.Shared.Status:(!string.IsNullOrEmpty(RandomWallpaperDownloads.Status)?RandomWallpaperDownloads.Status:WallpaperDownloads.Shared.Status); if(showRequest.WaitOne(0))RestoreFromTray(); Safe(RefreshLibrary); if(DateTime.UtcNow>=nextScan)ScanLocalFiles(); if(!RandomWallpaperDownloads.Busy&&saver==null)updater.Tick(); CheckScreenSaver(); lockScreen.Tick();lockInfo.Text=lockScreen.Status; }; health.Start();
        RandomWallpaperDownloads.Apply=ApplyRandomBatch;
        tray.Icon=appIcon; tray.Text="拾景"; tray.Visible=true;
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("打开拾景",null,delegate { RestoreFromTray(); });
        menu.Items.Add("下一张",null,delegate { Safe(Next); });
        menu.Items.Add("关闭软件",null,delegate { exiting=true; Close(); });
        tray.ContextMenuStrip=menu; tray.DoubleClick+=delegate { RestoreFromTray(); };
        // Use the standard Windows taskbar behavior when minimized.
        FormClosing+=delegate(object s, Forms.FormClosingEventArgs e) { if(!exiting && e.CloseReason==Forms.CloseReason.UserClosing) { e.Cancel=true; HideToTray(); tray.ShowBalloonTip(1500,"拾景仍在播放","右键托盘图标选择“关闭软件”即可退出并恢复原桌面。",Forms.ToolTipIcon.Info); } };
        FormClosed+=delegate {ThumbnailStore.Updated-=OnThumbnailUpdated;heroLifetime.Cancel();heroVersion++;if(hero.Image!=null){hero.Image.Dispose();hero.Image=null;}rowThumbnails.Dispose();lockScreen.Dispose();RandomWallpaperDownloads.Stop();if(saver!=null)saver.Close();QuarkBrowser.Shutdown();WallpaperDownloads.Shared.Dispose();WorkshopDownloads.Shared.Dispose(); showRequest.Dispose(); updater.Dispose(); Stop(); tray.Visible=false; tray.Dispose(); timer.Dispose(); health.Dispose(); testTimer.Dispose(); appIcon.Dispose(); };
        LoadFiles(); Configure();
        Shown+=delegate { if(files.Length>0) Safe(PlaySelected); Activate();list.Focus(); if(testing) { testTimer.Interval=8000; testTimer.Tick+=TestTick; testTimer.Start(); } };
    }
    Forms.Label SettingsHeading(string text){return new Forms.Label{Text=text,AutoSize=false,Width=430,Height=38,ForeColor=Theme.Text,Font=new Font(Font.FontFamily,12,FontStyle.Bold),Margin=new Forms.Padding(0,12,0,6)};}
    void OnThumbnailUpdated(string id){if(IsDisposed)return;if(InvokeRequired){BeginInvoke(new Action(()=>OnThumbnailUpdated(id)));return;}rowThumbnails.InvalidateEntry(id);if(heroId==id){heroId="";UpdateHero();}}
    async void UpdateHero(){
        int index=list.SelectedIndex;if(index<0||index>=visibleEntries.Length){heroId="";heroVersion++;heroTitle.Text="还没有壁纸";var previous=hero.Image;hero.Image=null;if(previous!=null)previous.Dispose();return;}
        var entry=visibleEntries[index];heroTitle.Text=entry.Title;if(heroId==entry.Id)return;heroId=entry.Id;heroHint.Text="按主屏幕比例居中裁切 · 双击应用到桌面";int version=++heroVersion;var old=hero.Image;hero.Image=null;if(old!=null)old.Dispose();
        try{string file=await ThumbnailStore.EnsureAsync(catalog,entry,heroLifetime.Token);if(file==null||IsDisposed||version!=heroVersion)return;
            await heroGate.WaitAsync(heroLifetime.Token);Bitmap bitmap;
            try{if(IsDisposed||version!=heroVersion)return;bitmap=await Task.Run(delegate{string original=catalog.LocalPath(entry);string source=CatalogStore.IsImagePath(entry.FileName)&&File.Exists(original)?original:file;using(var image=System.Drawing.Image.FromFile(source)){float scale=Math.Min(1f,Math.Min(960f/image.Width,600f/image.Height));var result=new Bitmap(Math.Max(1,(int)(image.Width*scale)),Math.Max(1,(int)(image.Height*scale)));using(var g=Graphics.FromImage(result)){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(image,0,0,result.Width,result.Height);}return result;}});}finally{heroGate.Release();}if(IsDisposed||version!=heroVersion){bitmap.Dispose();return;}hero.Image=bitmap;
        }catch(OperationCanceledException){}catch(Exception){if(!IsDisposed&&version==heroVersion)heroHint.Text="暂无封面 · 双击右侧壁纸应用到桌面";}
    }
    Forms.Button Button(string text, Action action) {
        var b=new SoftButton { Text=text,Width=Math.Max(112,Forms.TextRenderer.MeasureText(text,Font).Width+40),Height=42,Accent=text=="下一张" };
        b.Click+=delegate { Safe(action); }; return b;
    }
    void DrawWallpaperRow(object sender,Forms.DrawItemEventArgs e) {
        if(e.Index<0||e.Index>=visibleEntries.Length)return;
        var item=visibleEntries[e.Index];bool selected=(e.State&Forms.DrawItemState.Selected)!=0;

        var card=new RectangleF(e.Bounds.X+8,e.Bounds.Y+5,e.Bounds.Width-16,e.Bounds.Height-10);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        if(selected)using(var path=Theme.Round(card,9))using(var fill=new SolidBrush(Color.FromArgb(150,Theme.Selection)))e.Graphics.FillPath(fill,path);
        if(selected)using(var pen=new Pen(Theme.Border))using(var path=Theme.Round(card,9))e.Graphics.DrawPath(pen,path);
        var thumb=new Rectangle(e.Bounds.X+18,e.Bounds.Y+13,80,45);var thumbnail=rowThumbnails.Get(item);var saved=e.Graphics.Save();
        using(var clip=Theme.Round(thumb,5)){e.Graphics.SetClip(clip,CombineMode.Intersect);using(var fill=new SolidBrush(Theme.Raised))e.Graphics.FillRectangle(fill,thumb);if(thumbnail!=null)WallpaperFraming.Draw(e.Graphics,thumbnail,thumb);else Theme.DrawFileIcon(e.Graphics,thumb.X+21,thumb.Y+7,CatalogStore.IsImagePath(item.FileName)?"image":CatalogStore.IsScenePath(item.FileName)?"archive":"video");}e.Graphics.Restore(saved);
        using(var titleFont=new Font(Font.FontFamily,11,FontStyle.Bold))Forms.TextRenderer.DrawText(e.Graphics,item.Title,titleFont,new Rectangle(e.Bounds.X+112,e.Bounds.Y+12,e.Bounds.Width-152,23),Theme.Text,Forms.TextFormatFlags.EndEllipsis|Forms.TextFormatFlags.VerticalCenter);
        string detail=catalog.Cached(item)?(CatalogStore.IsImagePath(item.FileName)?"静态图片  ·  ":"动态视频  ·  ")+(item.Bytes/1048576.0).ToString("F1")+" MB":"已收藏  ·  缓存已清理，可从来源找回";
        Forms.TextRenderer.DrawText(e.Graphics,detail,Font,new Rectangle(e.Bounds.X+112,e.Bounds.Y+40,e.Bounds.Width-152,20),Theme.Muted,Forms.TextFormatFlags.EndEllipsis);
        if(item.Favorite)Forms.TextRenderer.DrawText(e.Graphics,"♥",Font,new Rectangle(e.Bounds.Right-36,e.Bounds.Y+22,24,24),Color.FromArgb(240,112,145));
    }
    void CheckScreenSaver(){if(!prefs.ScreenSaver||saver!=null||replacingRandom)return;uint stamp=WallpaperScreenSaver.InputStamp();if(WallpaperScreenSaver.IdleMilliseconds>=(uint)prefs.ScreenSaverMinutes*60000&&stamp!=saverAttempt){saverAttempt=stamp;Safe(StartScreenSaver);}}
    void StartScreenSaver(){if(saver!=null)return;var candidates=WallpaperScreenSaver.Candidates(catalog,current);if(candidates.Length==0){SetStatus("屏保需要至少另一张已下载的壁纸。");return;}saver=new WallpaperScreenSaver(candidates[rng.Next(candidates.Length)]);var desktopPlayer=player;bool resume=desktopPlayer!=null&&CatalogStore.IsVideoPath(current);if(resume)desktopPlayer.Pause();saver.FormClosed+=delegate{saver=null;if(resume&&player==desktopPlayer&&!exiting)desktopPlayer.Play();};saver.Show();}
    async Task ApplyRandomBatch(List<WallpaperEntry> incoming,string staging){
        replacingRandom=true;
        try {
            if(saver!=null)saver.Close();
            var old=await Task.Run(()=>catalog.InstallRandomBatch(incoming,staging));foreach(var e in old)randomDeleting.Add(catalog.LocalPath(e));LoadFiles();
            if(old.Any(e=>string.Equals(catalog.LocalPath(e),current,StringComparison.OrdinalIgnoreCase))){string next=catalog.LocalPath(incoming[0]);Play(next);var renderer=player;await renderer.WaitForReadyAsync(next);if(player!=renderer||!string.Equals(current,next,StringComparison.OrdinalIgnoreCase))throw new IOException("新壁纸已导入，但切换未完成，旧壁纸尚未清理。");}
            foreach(var entry in old){
                if(entry.Favorite)await ThumbnailStore.EnsureAsync(catalog,entry,CancellationToken.None);
                // User can click the library during downloads; protect the active wallpaper during cleanup too.
                if(string.Equals(current,catalog.LocalPath(entry),StringComparison.OrdinalIgnoreCase))throw new IOException("新壁纸已导入；旧壁纸正在使用，本次清理已停止。");
                await Task.Run(()=>catalog.DeleteCached(entry.Id));
            }LoadFiles();
        } finally{randomDeleting.Clear();replacingRandom=false;}
    }
    void HideToTray() { Hide(); ShowInTaskbar=false; }
    void RestoreFromTray() { ShowInTaskbar=true; Show(); WindowState=Forms.FormWindowState.Normal; Activate(); }
    void UpdateHeart() {
        bool valid=list.SelectedIndex>=0&&list.SelectedIndex<visibleEntries.Length;
        favoriteButton.Enabled=valid;favoriteButton.Liked=valid&&visibleEntries[list.SelectedIndex].Favorite;
        dislikeButton.Enabled=valid;dislikeButton.Liked=valid&&visibleEntries[list.SelectedIndex].Disliked;
    }
    void Safe(Action action) { try { action(); } catch(Exception e) { SetStatus("操作失败："+e.Message); Log("ERROR "+e); } }
    void Log(string text) { try { string path=Path.Combine(root,"data",testing?"self-test.log":"player.log"); if(File.Exists(path)&&new FileInfo(path).Length>2097152)File.WriteAllText(path,""); File.AppendAllText(path,DateTime.Now.ToString("s")+" "+text+Environment.NewLine); } catch {} }
    void SetStatus(string text) { status.Text=text; }
    void Save() {
        if(testing)return;
        using(var f=File.Create(settingsFile+".tmp")) new XmlSerializer(typeof(Preferences)).Serialize(f,prefs);
        if(File.Exists(settingsFile)) File.Replace(settingsFile+".tmp",settingsFile,null); else File.Move(settingsFile+".tmp",settingsFile);
    }
    void Configure() { timer.Stop(); prefs.Minutes=(int)minutes.Value*60; prefs.Rotate=rotate.Checked; prefs.Random=random.Checked; timer.Interval=prefs.Minutes*60000; timer.Enabled=prefs.Rotate && player!=null; Save(); }
    void LoadFiles() {
        string selected=list.SelectedIndex>=0&&list.SelectedIndex<visibleEntries.Length?visibleEntries[list.SelectedIndex].Id:"";
        var entries=catalog.Read().Entries;
        var cached=entries.Where(catalog.Cached).OrderByDescending(e=>e.AddedUtc).ToArray();
        files=cached.Select(catalog.LocalPath).ToArray();
        visibleEntries=(favoritesOnly.Checked?entries.Where(e=>e.Favorite):cached).OrderByDescending(e=>e.AddedUtc).ToArray();
        int top=list.TopIndex;list.BeginUpdate();
        list.Items.Clear(); foreach(var e in visibleEntries) list.Items.Add((e.Favorite?"♥  ":"    ")+e.Title+(catalog.Cached(e)?"":"  [未缓存，可打开来源找回]"));
        if(visibleEntries.Length>0) { int i=Array.FindIndex(visibleEntries,e=>e.Id==selected); if(i<0)i=Array.FindIndex(visibleEntries,e=>catalog.LocalPath(e)==prefs.Current); list.SelectedIndex=i<0?0:i; }
        if(visibleEntries.Length==0)list.SelectedIndex=-1;
        if(list.Items.Count>0)list.TopIndex=Math.Min(top,list.Items.Count-1);list.EndUpdate();
        info.Text="E 盘本地 "+files.Length+" 份 · "+(cached.Sum(e=>e.Bytes)/1048576.0).ToString("F1")+" MB · 喜欢 "+entries.Count(e=>e.Favorite)+" 份 · 原始画质";
        selectedPath.Text=list.SelectedIndex>=0&&list.SelectedIndex<visibleEntries.Length?catalog.LocalPath(visibleEntries[list.SelectedIndex]):catalog.Videos;
        catalogStamp=File.GetLastWriteTimeUtc(catalog.Database);
        UpdateHeart();
    }
    async void DeleteSelected() {
        if(deleting||replacingRandom||list.SelectedIndex<0)return;var entry=visibleEntries[list.SelectedIndex];
        if(!catalog.Cached(entry)){SetStatus("该壁纸的本地文件已经不存在。");return;}
        string original=catalog.LocalPath(entry);deleting=true;deletingPath=original;
        try {
            if(entry.Favorite)await ThumbnailStore.EnsureAsync(catalog,entry,CancellationToken.None);
            if(player!=null&&string.Equals(current,original,StringComparison.OrdinalIgnoreCase)) {
                var choices=files.Where(f=>!string.Equals(f,original,StringComparison.OrdinalIgnoreCase)&&File.Exists(f)).ToArray();
                if(choices.Length>0) {
                    int index=Array.IndexOf(files,original);string next=files.Skip(index+1).Concat(files.Take(index+1)).First(f=>choices.Contains(f));
                    if(prefs.Random)next=choices[rng.Next(choices.Length)];
                    Play(next);var renderer=player;await renderer.WaitForReadyAsync(next);
                    if(player!=renderer||string.Equals(current,original,StringComparison.OrdinalIgnoreCase))throw new IOException("切换尚未完成，原文件未删除。");
                }else Stop();
            }
            await System.Threading.Tasks.Task.Run(()=>catalog.DeleteCached(entry.Id));LoadFiles();SetStatus("已永久删除："+entry.Title+"（喜欢和来源记录保留）");
        }catch(Exception e){SetStatus("删除未完成："+e.Message);}
        finally {deleting=false;deletingPath="";}
    }
    async void ToggleFavorite() { if(list.SelectedIndex<0)return; var entry=visibleEntries[list.SelectedIndex];catalog.ToggleFavorite(entry.Id); LoadFiles();if(catalog.Read().Entries.Any(e=>e.Id==entry.Id&&e.Favorite))await ThumbnailStore.EnsureAsync(catalog,entry,CancellationToken.None); SetStatus("喜欢记录已保存；即使缓存清理也能在“只看喜欢”中找到。"); }
    void OpenDailyDirectory(){if(dailyWindow==null||dailyWindow.IsDisposed){dailyWindow=new QuarkDirectoryForm(appIcon);dailyWindow.Show(this);}else {dailyWindow.WindowState=Forms.FormWindowState.Normal;dailyWindow.Show();dailyWindow.Activate();}}
    void OpenSource() {
        if(list.SelectedIndex<0)return;
        var e=visibleEntries[list.SelectedIndex]; Uri uri;
        if(Uri.TryCreate(e.SourceUrl,UriKind.Absolute,out uri)&&uri.Scheme=="https"&&uri.Host=="pan.quark.cn") {
            string folder=uri.Fragment.Split('/').Last();
            var browser=new QuarkDirectoryForm(appIcon,folder,null,QuarkSources.ShareFromUrl(e.SourceUrl),true);browser.Show(this);
        }
        else if(Uri.TryCreate(e.SourceUrl,UriKind.Absolute,out uri)&&uri.Scheme=="https"&&uri.Host=="steamcommunity.com")Process.Start(uri.AbsoluteUri);
        else SetStatus("此壁纸没有记录来源。");
    }
    async void ScanLocalFiles() {
        if(scanning)return;scanning=true;nextScan=DateTime.UtcNow.AddSeconds(30);
        try {int count=await System.Threading.Tasks.Task.Run(()=>catalog.ScanLocal());if(count>0||File.GetLastWriteTimeUtc(catalog.Database)!=catalogStamp)LoadFiles();if(count>0)SetStatus("已加入 "+count+" 个本地壁纸；未完成的下载会自动跳过。");}
        catch(Exception e){SetStatus("刷新失败："+e.Message);}
        finally{scanning=false;}
    }
    void RefreshLibrary() {
        string request=Path.Combine(catalog.Root,"release.json");
        if(File.Exists(request)) {
            var r=new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(File.ReadAllText(request));
            if(current==r["path"] && player!=null) { Stop(); externalResume=true; }
            File.WriteAllText(Path.Combine(catalog.Root,"release-ack.txt"),r["token"]); return;
        }
        if(File.GetLastWriteTimeUtc(catalog.Database)!=catalogStamp) LoadFiles();
        if(externalResume&&files.Length>0) { externalResume=false; Play(files[0]); }
        if(player!=null&&player.Host!=IntPtr.Zero&&!DesktopHost.IsWindow(player.Host)) { Stop(); SetStatus("桌面进程发生变化，双击壁纸重新连接。"); }
    }
    void PlaySelected() {
        if(replacingRandom){SetStatus("正在完成随机壁纸切换，请稍候。");return;}
        if(list.SelectedIndex<0) { SetStatus("请先将图片或视频加入图库。"); return; }
        var e=visibleEntries[list.SelectedIndex];
        if(!catalog.Cached(e)) { OpenSource(); return; }
        Play(catalog.LocalPath(e));
    }
    void Play(string file) {
        if(randomDeleting.Contains(file)){SetStatus("该旧壁纸正在清理，请选择其他壁纸。");return;}
        if(saver!=null)saver.Close();
        if(player!=null&&player.IsReady(file)){SetStatus("正在显示所选壁纸。");return;}
        if(deleting&&string.Equals(file,deletingPath,StringComparison.OrdinalIgnoreCase)){SetStatus("该壁纸正在删除，请选择其他壁纸。");return;}
        if(player==null) player=new Player(delegate(string msg) { Log(msg); if(msg.StartsWith("ERROR")) { timer.Stop(); SetStatus("壁纸播放失败："+msg.Substring(5).Trim()); } },delegate { openedCount++; var entry=catalog.Read().Entries.FirstOrDefault(e=>catalog.LocalPath(e)==current); SetStatus("原画播放："+(entry==null?Path.GetFileName(current):entry.Title)); });
        current=file; paused=false; prefs.Current=file; player.Play(file); Configure();
        catalog.WriteJson(Path.Combine(catalog.Root,"active.json"),new {pid=Process.GetCurrentProcess().Id,path=file});
        list.SelectedIndex=Array.FindIndex(visibleEntries,e=>catalog.LocalPath(e)==file); SetStatus("正在加载原文件"); Log("PLAY "+file+" HOST="+player.Host);
    }
    void Next() {
        if(replacingRandom)return;
        if(files.Length==0)return;
        int i=Array.IndexOf(files,current);
        int n=(i+1)%files.Length;
        if(prefs.Random){var candidates=catalog.Read().Entries.Where(e=>!e.Disliked&&catalog.Cached(e)&&files.Contains(catalog.LocalPath(e))).Select(catalog.LocalPath).ToArray();if(candidates.Length==0){SetStatus("没有可随机播放的壁纸，请取消部分不喜欢标记。");return;}var alternatives=candidates.Where(p=>p!=current).ToArray();Play(alternatives.Length>0?alternatives[rng.Next(alternatives.Length)]:candidates[0]);return;}
        Play(files[n]);
    }
    void Stop() { timer.Stop(); if(player!=null) { player.Dispose(); player=null; } paused=false; catalog.WriteJson(Path.Combine(catalog.Root,"active.json"),new {pid=Process.GetCurrentProcess().Id,path=""}); SetStatus("已停止动态壁纸，原桌面已恢复。"); Log("STOP"); }
    void Import() {
        using(var dialog=new Forms.OpenFileDialog { Filter="动态视频|*.mp4;*.m4v;*.wmv;*.webm;*.mkv",Multiselect=true,InitialDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads") }) {
            if(dialog.ShowDialog()!=Forms.DialogResult.OK)return;
            bool resume=player!=null; Stop();
            foreach(string path in dialog.FileNames) {
                catalog.Execute(new CatalogRequest {Action="import",Path=path});
            }
            externalResume=resume;
        }
        LoadFiles(); SetStatus("导入完成，双击视频即可播放。");
    }
    void TestTick(object sender, EventArgs e) {
        testPhase++;
        if(testPhase==1) { Log("TEST_FIRST opened="+openedCount+" position="+(player==null?"none":player.Video.Position.ToString())); Safe(Next); }
        else { Log("TEST_SECOND opened="+openedCount+" position="+(player==null?"none":player.Video.Position.ToString())); Log(openedCount>=2?"DECODE_SWITCH_PASS (desktop visibility requires visual verification)":"TEST_FAIL"); exiting=true; Close(); }
    }
}

static class Program {
    [STAThread] static void Main(string[] args) {
        if(args.Length==3&&args[0]=="--catalog") {
            try { var json=new JavaScriptSerializer(); var r=json.Deserialize<CatalogRequest>(File.ReadAllText(args[1])); File.WriteAllText(args[2],json.Serialize(new CatalogStore().Execute(r))); }
            catch(Exception e) { File.WriteAllText(args[2],e.Message); Environment.ExitCode=1; }
            return;
        }
        bool created;
        using(var mutex=new Mutex(true,"Local\\ShijingDynamicWallpaper",out created)) {
            if(!created) {try{using(var signal=EventWaitHandle.OpenExisting("Local\\ShijingShowMain"))signal.Set();}catch(WaitHandleCannotBeOpenedException){Forms.MessageBox.Show("拾景正在启动，请稍候。");}return;}
            DesktopHost.SetProcessDPIAware(); Forms.Application.EnableVisualStyles();
            try { var main=new MainForm(args.Contains("--self-test"),args.Contains("--tray"));if(args.Contains("--quark-login"))main.Shown+=delegate{QuarkBrowser.OpenLogin();};Forms.Application.Run(main); }
            catch(Exception e) { Forms.MessageBox.Show(e.ToString(),"拾景启动失败"); }
        }
    }
}
