using System;using System.IO;using System.Linq;using System.Threading;using System.Threading.Tasks;
class QuarkPackageTests {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static void Reject(string json,QuarkEntry entry,string name){try{QuarkDirectoryClient.ParsePackageOriginalUrl(json,entry);}catch(IOException){Console.WriteLine("PASS rejects "+name);return;}throw new Exception("Accepted "+name);}
 static void Main(string[] args){try{Run(args).GetAwaiter().GetResult();}catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}}
 static async Task Run(string[] args){
 var entry=new QuarkEntry{fid="abc",size=123,file_name="test.mpkg"};
 string valid="{\"code\":0,\"data\":{\"fid\":\"abc\",\"size\":123,\"download_url\":\"https://dl-c.drive.quark.cn/file\"}}";
 Check(QuarkDirectoryClient.ParsePackageOriginalUrl(valid,entry)=="https://dl-c.drive.quark.cn/file","original package accepted");
 Reject(valid.Replace("\"abc\"","\"other\""),entry,"wrong file");
 Reject(valid.Replace("123","124"),entry,"wrong size");
 Reject(valid.Replace("https:","http:"),entry,"insecure URL");
 Reject(valid.Replace("dl-c.drive.quark.cn","quark.cn.example.com"),entry,"untrusted host");
 Reject(valid.Replace("\"code\":0","\"code\":401"),entry,"permission failure");
 Reject("{\"code\":0,\"data\":{}}",entry,"missing original metadata");
 if(!args.Contains("--live"))return;
 using(var client=new QuarkDirectoryClient("4748b7a3769b"))using(var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(5))){
 var entries=await client.ListAsync("d1f8a6fe7780446ea525b84c01c864fd",timeout.Token);
 var package=entries.Single(e=>e.IsPackage&&e.file_name.Contains("星落之夜"));
 string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"data","mpkg-download-check");Directory.CreateDirectory(folder);
 string path=Path.Combine(folder,"original.mpkg");
 int reported=-1;
 await client.DownloadFileAsync(package,path,timeout.Token,null,p=>{if(p/25!=reported){reported=p/25;Console.WriteLine("DOWNLOAD "+p+"%");}});
 Check(new FileInfo(path).Length==package.size,"full original bytes: "+package.size);
 string extracted=MpkgImporter.ExtractVideo(path,folder,true);
 Check(File.Exists(extracted),"MPKG directory and payload bounds validated");
 Console.WriteLine("VALIDATED "+path);
 }
 }
}
