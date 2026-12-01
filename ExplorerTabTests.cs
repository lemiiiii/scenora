using System;using System.Collections.Generic;using System.Reflection;using System.Drawing;using System.Windows.Forms;
class ExplorerTabTests{
 [STAThread]static void Main(){try{Application.EnableVisualStyles();using(var icon=new Icon("Shijing.ico")){var form=new ExplorerForm(icon);var flags=BindingFlags.NonPublic|BindingFlags.Instance;var select=typeof(ExplorerForm).GetMethod("SelectLibrary",flags);var host=(Panel)typeof(ExplorerForm).GetField("contentHost",flags).GetValue(form);var tabs=(List<Panel>)typeof(ExplorerForm).GetField("libraryPages",flags).GetValue(form);form.Show();Application.DoEvents();
 foreach(int i in new[]{1,2,0,2,1,0,1,2}){select.Invoke(form,new object[]{i});Application.DoEvents();if(host.Controls.Count!=1||host.Controls[0]!=tabs[i])throw new Exception("Old tab remains in active native host");foreach(var tab in tabs)if(tab!=tabs[i]&&(tab.Parent!=null||tab.Visible||tab.IsDisposed))throw new Exception("Inactive page not safely detached and retained");}
 form.Dispose();foreach(var tab in tabs)if(!tab.IsDisposed)throw new Exception("Detached page leaked");Console.WriteLine("PASS repeated tab switches isolate old pages and dispose cached pages on close");}}catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}}
}

