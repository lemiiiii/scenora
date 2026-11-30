using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web.Script.Serialization;

public static class MpkgImporter {
    sealed class Entry { public string Name; public long Offset,Size; }
    // PKGM0014 is a file table followed by uncompressed payloads; never load a whole package into RAM.
    public static string ExtractVideo(string package,string destination,bool allowScene=false) {
        using(var input=File.OpenRead(package))using(var reader=new BinaryReader(input,Encoding.UTF8)) {
            if(input.Length<16||reader.ReadUInt32()!=8)throw new IOException("文件不是有效的 MPKG 包，可能下载不完整或外层仍有压缩包。");
            string version=Encoding.ASCII.GetString(reader.ReadBytes(8));
            if(!System.Text.RegularExpressions.Regex.IsMatch(version,@"^PKGM(?:001[2-9]|0020)$"))throw new IOException("不支持此 MPKG 文件头："+version+"；目前支持 PKGM0012～0020。");
            uint count=reader.ReadUInt32();if(count==0||count>10000)throw new IOException("MPKG 文件目录无效。");
            var entries=new List<Entry>();var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for(uint i=0;i<count;i++) {
                uint length=reader.ReadUInt32();if(length==0||length>4096||input.Position+length+8>input.Length)throw new IOException("MPKG 目录损坏。");
                string name=new UTF8Encoding(false,true).GetString(reader.ReadBytes((int)length)).Replace('\\','/');
                if(name.StartsWith("/")||name.Contains(":")||name.Any(c=>c<32)||name.Split('/').Any(p=>p=="..")||!names.Add(name))throw new IOException("MPKG 内含无效或重复路径。");
                entries.Add(new Entry {Name=name,Offset=reader.ReadUInt32(),Size=reader.ReadUInt32()});
            }
            long start=input.Position;
            foreach(var e in entries)if(e.Offset>input.Length-start||e.Size>input.Length-start-e.Offset)throw new IOException("MPKG 数据不完整，请重新下载。");
            string declared=null,declaredScene=null;var project=entries.FirstOrDefault(e=>e.Name.Equals("project.json",StringComparison.OrdinalIgnoreCase));
            if(project!=null) {
                if(project.Size>1048576)throw new IOException("MPKG 配置过大。");input.Position=start+project.Offset;
                var config=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(reader.ReadBytes((int)project.Size)).TrimStart('\ufeff'));
                object type,file;
                if(config!=null&&config.TryGetValue("type",out type)&&Convert.ToString(type)=="scene"&&config.TryGetValue("file",out file))declaredScene=Convert.ToString(file).Replace('\\','/');
                if(config!=null&&config.TryGetValue("type",out type)&&string.Equals(Convert.ToString(type),"video",StringComparison.OrdinalIgnoreCase)&&config.TryGetValue("file",out file))declared=Convert.ToString(file).Replace('\\','/');
            }
            var video=declared==null?null:entries.FirstOrDefault(e=>e.Name.Equals(declared,StringComparison.OrdinalIgnoreCase)&&CatalogStore.IsVideoPath(e.Name));
            if(video==null)video=entries.FirstOrDefault(e=>e.Name.Equals("wallpaper.mp4",StringComparison.OrdinalIgnoreCase));
            if(video==null&&allowScene&&entries.Any(e=>e.Name=="scene.json"||e.Name=="scene.pkg"||declaredScene!=null&&e.Name==declaredScene))return package;
            if(video==null)throw new IOException("此包没有可直接播放的壁纸视频，可能是场景包；拾景暂不支持场景渲染。预览图和场景素材不会被当作壁纸导入。");
            if(video.Size==0)throw new IOException("包内视频为空。");
            // Use a generated output name, never an archive-provided filesystem path.
            string output=Path.Combine(destination,Guid.NewGuid().ToString("N")+Path.GetExtension(video.Name).ToLowerInvariant());
            input.Position=start+video.Offset;byte[] buffer=new byte[65536];
            try {using(var target=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None)){long remaining=video.Size;while(remaining>0){int n=input.Read(buffer,0,(int)Math.Min(buffer.Length,remaining));if(n==0)throw new EndOfStreamException();target.Write(buffer,0,n);remaining-=n;}}return output;}
            catch {if(File.Exists(output))File.Delete(output);throw;}
        }
    }
    public static void Import(string package,CatalogStore store,string sourceKey="",string sourceUrl="",string title=null) {
        string extracted=null;
        try {
            extracted=ExtractVideo(package,store.Root,true);
            if(extracted==package){store.Execute(new CatalogRequest {Action="import",Path=package,Title=title??Path.GetFileNameWithoutExtension(package),SourceKey=sourceKey,SourceUrl=sourceUrl});extracted=null;return;}
            using(var process=Process.Start(new ProcessStartInfo {FileName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"runtime","mpv.exe"),Arguments="--no-config --no-terminal --really-quiet --no-audio --vo=null --frames=1 --idle=no --keep-open=no -- \""+extracted+"\"",UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden})) {
                if(!process.WaitForExit(30000)){process.Kill();process.WaitForExit();throw new IOException("包内视频验证超时。");}
                if(process.ExitCode!=0)throw new IOException("包内视频无法解码，未加入图库。");
            }
            store.Execute(new CatalogRequest {Action="import",Path=extracted,Move=true,Title=title??Path.GetFileNameWithoutExtension(package),SourceKey=sourceKey,SourceUrl=sourceUrl});
        } finally {if(extracted!=null&&File.Exists(extracted))File.Delete(extracted);}
    }
}
