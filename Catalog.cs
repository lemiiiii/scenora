using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

public class WallpaperEntry {
    public string Id="", Title="", FileName="", SourceName="", SourceKey="", SourceUrl="", SourceDate="", AddedUtc="";
    public bool Favorite, Disliked;
    public long Bytes;
}
public class WallpaperCatalog {
    public List<WallpaperEntry> Entries=new List<WallpaperEntry>();
    public List<string> SeenKeys=new List<string>();
    public List<string> PendingDailyDeleteIds=new List<string>();
    public string PendingDailyDate="",CompletedDailyDate="";
}
public class CatalogRequest {
    public string Action="status", Path="", Title="", SourceKey="", SourceUrl="", SourceDate="", Id="";
    public bool Move, Daily;
}
public class CatalogStore {
    public const string DefaultRoot=@"E:\ShijingWallpapers";
    public readonly string Root, Videos, Database;
    readonly JavaScriptSerializer json=new JavaScriptSerializer { MaxJsonLength=16777216 };
    readonly string mutexName;
    public CatalogStore(string root=null) {
        Root=root??DefaultRoot; Videos=System.IO.Path.Combine(Root,"videos"); Database=System.IO.Path.Combine(Root,"catalog.json");
        Directory.CreateDirectory(Videos);
        mutexName="Local\\ShijingCatalog-"+HashText(Root.ToLowerInvariant()).Substring(0,16);
    }
    static string HashText(string s) { using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(s))).Replace("-","").ToLowerInvariant(); }
    public static string HashFile(string p) { using(var f=File.OpenRead(p))using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant(); }
    public T Locked<T>(Func<T> body) {
        using(var m=new Mutex(false,mutexName)) {
            bool owned=false;
            try { try { owned=m.WaitOne(20000); } catch(AbandonedMutexException) { owned=true; } if(!owned)throw new IOException("图库正在更新，请稍后再试。"); return body(); }
            finally { if(owned)m.ReleaseMutex(); }
        }
    }
    public WallpaperCatalog Read() { return Locked(delegate { return ReadUnlocked(); }); }
    WallpaperCatalog ReadUnlocked() { return File.Exists(Database)?json.Deserialize<WallpaperCatalog>(File.ReadAllText(Database)):new WallpaperCatalog(); }
    public void WriteJson(string path, object value) {
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        File.WriteAllText(temp,json.Serialize(value),new System.Text.UTF8Encoding(false));
        if(File.Exists(path))File.Replace(temp,path,null); else File.Move(temp,path);
    }
    void Save(WallpaperCatalog c) { WriteJson(Database,c); }
    public string LocalPath(WallpaperEntry entry) {
        if(string.IsNullOrEmpty(entry.FileName) || System.IO.Path.GetFileName(entry.FileName)!=entry.FileName)throw new IOException("无效的缓存文件名");
        return System.IO.Path.Combine(Videos,entry.FileName);
    }
    public bool Cached(WallpaperEntry entry) { return File.Exists(LocalPath(entry)); }
    public List<WallpaperEntry> AddSharedFavorites(IEnumerable<WallpaperEntry> entries) {
        var validated=entries.Select(e=>FavoriteShareCode.Validate(FavoriteShareCode.FromEntry(e))).ToList();
        return Locked(delegate {var catalog=ReadUnlocked();var result=new List<WallpaperEntry>();foreach(var incoming in validated){var existing=catalog.Entries.FirstOrDefault(e=>e.Id==incoming.Id)??catalog.Entries.FirstOrDefault(e=>e.SourceKey==incoming.SourceKey);if(existing==null){existing=incoming;catalog.Entries.Add(existing);}else if(string.IsNullOrEmpty(existing.SourceKey)){existing.SourceKey=incoming.SourceKey;existing.SourceUrl=incoming.SourceUrl;}existing.Favorite=true;existing.Disliked=false;if(!result.Any(e=>e.Id==existing.Id))result.Add(existing);}Save(catalog);return result;});
    }
    public void SetFavorite(string id,bool favorite){Locked(delegate {var c=ReadUnlocked();var entry=c.Entries.Single(e=>e.Id==id);if(entry.Favorite!=favorite||favorite&&entry.Disliked){entry.Favorite=favorite;if(favorite)entry.Disliked=false;Save(c);}return true;});}
    public void ToggleFavorite(string id) { Locked(delegate { var c=ReadUnlocked(); var e=c.Entries.Single(x=>x.Id==id); e.Favorite=!e.Favorite;if(e.Favorite)e.Disliked=false; Save(c); return true; }); }
    public void SetDisliked(string id,bool disliked){Locked(delegate{var c=ReadUnlocked();var e=c.Entries.Single(x=>x.Id==id);e.Disliked=disliked;if(disliked)e.Favorite=false;Save(c);return true;});}
    public void ToggleDisliked(string id){Locked(delegate{var c=ReadUnlocked();var e=c.Entries.Single(x=>x.Id==id);e.Disliked=!e.Disliked;if(e.Disliked)e.Favorite=false;Save(c);return true;});}
    public static bool IsDisliked(WallpaperCatalog c,WallpaperEntry incoming){return c.Entries.Any(e=>e.Disliked&&(e.Id==incoming.Id||!string.IsNullOrEmpty(incoming.SourceKey)&&e.SourceKey==incoming.SourceKey));}
    void ReleaseIfPlaying(string path) {
        string active=System.IO.Path.Combine(Root,"active.json");
        if(!File.Exists(active))return;
        var data=json.Deserialize<Dictionary<string,object>>(File.ReadAllText(active));
        if(!data.ContainsKey("path") || !string.Equals(Convert.ToString(data["path"]),path,StringComparison.OrdinalIgnoreCase))return;
        try { var p=Process.GetProcessById(Convert.ToInt32(data["pid"])); if(p.HasExited || !string.Equals(p.ProcessName,"Shijing",StringComparison.OrdinalIgnoreCase))return; } catch { return; }
        string request=System.IO.Path.Combine(Root,"release.json"), ack=System.IO.Path.Combine(Root,"release-ack.txt");
        string token=Guid.NewGuid().ToString("N"); WriteJson(request,new { token=token, path=path });
        try {
            var watch=Stopwatch.StartNew();
            while(watch.ElapsedMilliseconds<12000) { if(File.Exists(ack)&&File.ReadAllText(ack)==token)return; Thread.Sleep(100); }
            throw new IOException("播放器尚未释放旧视频，已停止更新以保护正在播放的文件。");
        } finally { if(File.Exists(request))File.Delete(request); }
    }
    public void DeleteCached(string id) {
        Locked(delegate {var c=ReadUnlocked();var entry=c.Entries.Single(e=>e.Id==id);string path=LocalPath(entry);if(File.Exists(path)){ReleaseIfPlaying(path);File.Delete(path);}Save(c);return true;});
    }
    public int ScanLocal() {
        return Locked(delegate {
            var c=ReadUnlocked();int added=0;
            foreach(var path in Directory.GetFiles(Videos).Where(IsWallpaperPath)) {
                if(c.Entries.Any(e=>string.Equals(LocalPath(e),path,StringComparison.OrdinalIgnoreCase)))continue;
                var info=new FileInfo(path);if(info.Length==0||info.LastWriteTimeUtc>DateTime.UtcNow.AddSeconds(-10))continue;
                string hash;
                try {using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.None))using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();}catch(IOException){continue;}
                var entry=c.Entries.FirstOrDefault(e=>e.Id==hash);
                if(entry!=null&&Cached(entry))continue;
                if(entry==null){entry=new WallpaperEntry {Id=hash,Title=Path.GetFileNameWithoutExtension(path),SourceName=Path.GetFileName(path),AddedUtc=DateTime.UtcNow.ToString("o")};c.Entries.Add(entry);}
                entry.FileName=Path.GetFileName(path);entry.Bytes=info.Length;added++;
            }
            if(added>0)Save(c);return added;
        });
    }
    public static bool IsImagePath(string path){return new[]{".jpg",".jpeg",".png",".bmp",".webp",".gif",".tif",".tiff"}.Contains(Path.GetExtension(path).ToLowerInvariant());}
    public static bool IsWallpaperPath(string path){return IsVideoPath(path)||IsImagePath(path)||IsScenePath(path);}
    public static bool IsScenePath(string path){return Path.GetExtension(path).Equals(".mpkg",StringComparison.OrdinalIgnoreCase);}
    public static bool IsVideoPath(string path){return new[]{".mp4",".m4v",".wmv",".webm",".mkv"}.Contains(Path.GetExtension(path).ToLowerInvariant());}
    void FinishDailyCleanupUnlocked(WallpaperCatalog c) {
        if(string.IsNullOrEmpty(c.PendingDailyDate))return;
        foreach(string id in c.PendingDailyDeleteIds){var entry=c.Entries.FirstOrDefault(e=>e.Id==id);if(entry!=null&&Cached(entry)){ReleaseIfPlaying(LocalPath(entry));File.Delete(LocalPath(entry));}}
        c.PendingDailyDeleteIds.Clear();c.CompletedDailyDate=c.PendingDailyDate;c.PendingDailyDate="";Save(c);
    }
    public void FinishDailyCleanup(){Locked(delegate {FinishDailyCleanupUnlocked(ReadUnlocked());return true;});}
    public void ReplaceBatch(List<WallpaperEntry> incoming,string staging) {
        Locked(delegate {
            if(incoming.Count!=5||incoming.Select(e=>e.Id).Distinct().Count()!=5)throw new IOException("必须取得五个不同的新视频才能替换。");
            var c=ReadUnlocked();if(!string.IsNullOrEmpty(c.PendingDailyDate))throw new IOException("上次更新的旧文件清理尚未完成。");var old=c.Entries.Where(e=>Cached(e)&&IsVideoPath(e.FileName)).OrderBy(e=>e.Favorite).ThenBy(e=>e.AddedUtc,StringComparer.Ordinal).Take(5).ToList();

            foreach(var e in incoming)if(c.Entries.Any(x=>x.Id==e.Id)||c.SeenKeys.Contains(e.SourceKey))throw new IOException("发现历史重复视频，本批次未替换。");
            foreach(var e in incoming)if(!File.Exists(Path.Combine(staging,e.FileName))||HashFile(Path.Combine(staging,e.FileName))!=e.Id)throw new IOException("新视频校验失败，保留原图库。");
            foreach(var e in old)ReleaseIfPlaying(LocalPath(e));
            var moved=new List<string>();
            try {
                foreach(var e in incoming){string dest=LocalPath(e);File.Move(Path.Combine(staging,e.FileName),dest);moved.Add(dest);c.Entries.Add(e);c.SeenKeys.Add(e.SourceKey);}
                c.PendingDailyDeleteIds=old.Select(e=>e.Id).ToList();c.PendingDailyDate=DateTime.Now.ToString("yyyy-MM-dd");Save(c);
            }catch{foreach(string path in moved)if(File.Exists(path))File.Move(path,Path.Combine(staging,Path.GetFileName(path)));throw;}
            FinishDailyCleanupUnlocked(c);
            return true;
        });
    }
    public List<WallpaperEntry> InstallRandomBatch(List<WallpaperEntry> incoming,string staging) {
        return Locked(delegate {
            if(incoming.Count!=5||incoming.Select(e=>e.Id).Distinct().Count()!=5)throw new IOException("需要五个不同的新壁纸，旧壁纸未删除。");
            var c=ReadUnlocked();
            foreach(var e in incoming){if(IsDisliked(c,e))throw new IOException("随机结果包含已标记不喜欢的壁纸，请重新抽选；旧壁纸未删除。");if(!IsWallpaperPath(e.FileName))throw new IOException("随机更新仅支持图片、视频和 MPKG。");if(c.Entries.Any(x=>x.Id==e.Id&&Cached(x)))throw new IOException("文件已存在于图库，请重新抽选；旧壁纸未删除。");string path=Path.Combine(staging,Path.GetFileName(LocalPath(e)));if(!File.Exists(path)||new FileInfo(path).Length!=e.Bytes||HashFile(path)!=e.Id)throw new IOException("原文件校验失败，旧壁纸未删除。");}
            var old=c.Entries.Where(Cached).OrderBy(e=>e.Favorite).ThenBy(e=>e.AddedUtc,StringComparer.Ordinal).Take(5).ToList();
            var moved=new List<string>();
            try{
                foreach(var e in incoming){string dest=LocalPath(e);File.Move(Path.Combine(staging,e.FileName),dest);moved.Add(dest);var previous=c.Entries.FirstOrDefault(x=>x.Id==e.Id);if(previous!=null){e.Favorite=previous.Favorite;c.Entries.Remove(previous);}c.Entries.Add(e);if(!c.SeenKeys.Contains(e.SourceKey))c.SeenKeys.Add(e.SourceKey);}
                Save(c);
            }catch{foreach(string path in moved)if(File.Exists(path))File.Move(path,Path.Combine(staging,Path.GetFileName(path)));throw;}
            // Caller switches the renderer before deleting; never wait for UI while holding this mutex.
            return old;
        });
    }
    public object Execute(CatalogRequest r) {
        if(r.Action=="status")return new { root=Root, limit=(int?)null, catalog=Read(), cached=Directory.GetFiles(Videos).Length };
        return Locked<object>(delegate {
            var c=ReadUnlocked();
            if(r.Action=="prepare") { return new { ok=true, cached=c.Entries.Count(Cached) }; }
            if(r.Action!="import")throw new ArgumentException("未知图库操作");
            string source=System.IO.Path.GetFullPath(r.Path);
            string ext=System.IO.Path.GetExtension(source).ToLowerInvariant();
            if(!IsWallpaperPath(source))throw new ArgumentException("仅支持视频或图片壁纸文件");
            var info=new FileInfo(source); if(!info.Exists||info.Length==0)throw new IOException("下载文件不存在或为空");
            string hash=HashFile(source);
            var entry=c.Entries.FirstOrDefault(x=>x.Id==hash);
            bool known=entry!=null;
            if(known && r.Daily) {
                if(!string.IsNullOrEmpty(r.SourceKey)&&!c.SeenKeys.Contains(r.SourceKey))c.SeenKeys.Add(r.SourceKey);
                Save(c);
                if(r.Move&&!string.Equals(source,LocalPath(entry),StringComparison.OrdinalIgnoreCase))File.Delete(source);
                return new {ok=true,duplicate=true,id=entry.Id,cached=c.Entries.Count(Cached)};
            }
            if(entry==null) {
                entry=new WallpaperEntry {Id=hash,FileName=hash+ext,Title=string.IsNullOrWhiteSpace(r.Title)?System.IO.Path.GetFileNameWithoutExtension(source):r.Title,
                    SourceName=System.IO.Path.GetFileName(source),SourceKey=r.SourceKey,SourceUrl=r.SourceUrl,SourceDate=r.SourceDate,Bytes=info.Length,AddedUtc=DateTime.UtcNow.ToString("o")};
                c.Entries.Add(entry);
            }
            if(!string.IsNullOrEmpty(r.SourceKey) && !c.SeenKeys.Contains(r.SourceKey))c.SeenKeys.Add(r.SourceKey);
            string dest=LocalPath(entry);
            if(!Cached(entry)) {
                // Import never evicts other wallpapers; daily batches handle their own five removals.
                string temp=dest+".part";
                try { File.Copy(source,temp,true); if(HashFile(temp)!=hash)throw new IOException("视频校验失败"); File.Move(temp,dest); }
                finally { if(File.Exists(temp))File.Delete(temp); }
                entry.AddedUtc=DateTime.UtcNow.ToString("o");
            }
            Save(c);
            if(r.Move && !string.Equals(source,dest,StringComparison.OrdinalIgnoreCase))File.Delete(source);
            return new {ok=true, duplicate=known, id=entry.Id, path=dest, cached=c.Entries.Count(Cached)};
        });
    }
}
