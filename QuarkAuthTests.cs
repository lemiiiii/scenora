using System;using System.Linq;using System.Drawing;using System.Collections.Generic;using System.Windows.Forms;
class QuarkAuthTests {
 static IEnumerable<Control> Walk(Control root){foreach(Control c in root.Controls){yield return c;foreach(var child in Walk(c))yield return child;}}
 static void Check(bool condition,string text){if(!condition)throw new Exception(text);Console.WriteLine("PASS "+text);}
 [STAThread]static void Main(){Application.EnableVisualStyles();var root=new Form{Opacity=0,ShowInTaskbar=false};root.Shown+=async delegate{try{
 await QuarkBrowser.RefreshAuthenticationAsync(true);Check(QuarkBrowser.Authenticated==true,"official session confirms signed in");
 using(var icon=new Icon("Shijing.ico")){
 using(var daily=new QuarkDirectoryForm(icon)){daily.Show();Application.DoEvents();Check(Walk(daily).Single(c=>c.Text=="登录夸克").Visible==false,"daily directory hides login when authenticated");daily.Close();}
 using(var explorer=new ExplorerForm(icon)){explorer.Show();Application.DoEvents();foreach(string title in new[]{"精选与私藏壁纸","原动态壁纸库"}){((Button)Walk(explorer).Single(c=>c is LibraryTabButton&&c.Text==title)).PerformClick();Application.DoEvents();Check(Walk(explorer).Where(c=>c is Button&&c.Text=="登录夸克").All(c=>!c.Visible),title+" hides login when authenticated");}explorer.Close();}
 }
 }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}finally{root.Close();}};Application.Run(root);}
}
