using System;using System.IO;using System.Linq;using System.Threading;using System.Threading.Tasks;
class PackageCoverTests {
 static void Main(){try{Run().GetAwaiter().GetResult();}catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}}
 static async Task Run(){using(var client=new QuarkDirectoryClient(QuarkSources.NewShare)){
 foreach(var folder in new[]{"d1f8a6fe7780446ea525b84c01c864fd","168a2ca8adcf49fbb047886f65c121f8"}){
 var entries=await client.ListAsync(folder,CancellationToken.None);var entry=entries.First(e=>e.IsPackage);
 using(var image=await client.LoadPackageCoverAsync(entry,CancellationToken.None)){
 if(image.Width!=640||image.Height<100)throw new Exception("invalid cover dimensions");
 image.Save(Path.GetFullPath("data/embedded-"+folder+".jpg"));
 Console.WriteLine("PASS embedded cover "+entry.file_name+" "+image.Width+"x"+image.Height);
 }}
 }}
}
