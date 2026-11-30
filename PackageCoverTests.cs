using System;using System.IO;using System.Linq;using System.Threading;using System.Threading.Tasks;
class PackageCoverTests {
 static void Main(string[] args){try{(args.Length==2?Sample(args[0],args[1]):Run()).GetAwaiter().GetResult();}catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}}
 static async Task Sample(string share,string folder){using(var client=new QuarkDirectoryClient(share)){var rows=await client.ListAsync(folder,CancellationToken.None);foreach(var entry in rows.Where(e=>e.IsPackage).Take(8)){try{using(var previewClient=new QuarkDirectoryClient(share))using(var image=await RandomSelection.LoadPreviewAsync(previewClient,new CatalogStore(),new RandomCandidate{Share=share,Folder=folder,Entry=entry},CancellationToken.None))Console.WriteLine("PASS "+entry.file_name);}catch(Exception e){Console.WriteLine("FAIL "+entry.file_name+" "+e);Environment.ExitCode=1;}}}}
 static async Task Run(){using(var client=new QuarkDirectoryClient(QuarkSources.NewShare)){
 foreach(var folder in new[]{"d1f8a6fe7780446ea525b84c01c864fd","168a2ca8adcf49fbb047886f65c121f8"}){
 var entries=await client.ListAsync(folder,CancellationToken.None);var entry=entries.First(e=>e.IsPackage);
 using(var previewClient=new QuarkDirectoryClient(QuarkSources.NewShare))using(var image=await RandomSelection.LoadPreviewAsync(previewClient,new CatalogStore(Path.Combine(Path.GetTempPath(),"scenora-empty-cover-tests")),new RandomCandidate{Share=QuarkSources.NewShare,Folder=folder,Entry=entry},CancellationToken.None)){
 if(image.Width<100||image.Height<100)throw new Exception("invalid cover dimensions");
 image.Save(Path.GetFullPath("data/embedded-"+folder+".jpg"));
 Console.WriteLine("PASS random cross-session cover "+entry.file_name+" "+image.Width+"x"+image.Height);
 }}
 }}
}
