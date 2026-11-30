using System;using System.IO;using System.Text;
class MpkgVersionTests {
 static void Package(string path,string version,bool truncated=false){using(var f=File.Create(path))using(var w=new BinaryWriter(f)){w.Write((uint)8);w.Write(Encoding.ASCII.GetBytes(version));w.Write((uint)1);var name=Encoding.UTF8.GetBytes("scene.json");w.Write((uint)name.Length);w.Write(name);w.Write((uint)0);w.Write((uint)2);if(!truncated)w.Write(Encoding.UTF8.GetBytes("{}"));}}
 static void Main(){string folder=Path.Combine(Path.GetTempPath(),"ScenoraMpkg-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"test.mpkg");try{
 foreach(string version in new[]{"PKGM0012","PKGM0019","PKGM0020"}){Package(path,version);if(MpkgImporter.ExtractVideo(path,folder,true)!=path)throw new Exception("scene not recognized");Console.WriteLine("PASS "+version);}
 Package(path,"PKGM0021");try{MpkgImporter.ExtractVideo(path,folder,true);throw new Exception("unknown version accepted");}catch(IOException e){if(!e.Message.Contains("PKGM0021"))throw;Console.WriteLine("PASS unknown version diagnostic");}
 Package(path,"PKGM0020",true);try{MpkgImporter.ExtractVideo(path,folder,true);throw new Exception("truncated payload accepted");}catch(IOException){Console.WriteLine("PASS truncated payload rejected");}
 }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}finally{File.Delete(path);Directory.Delete(folder);}}
}
