using System;using System.Linq;using System.Drawing;using System.Windows.Forms;
class ScrollbarTests {
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static void Pump(){for(int i=0;i<12;i++)Application.DoEvents();}
 static SoftScrollBar Bar(ScrollFrame frame){return frame.Controls.OfType<SoftScrollBar>().First(b=>!b.Horizontal);}
 static void Test(Control content,Action bottom){
 using(var form=new Form{Size=new Size(480,320),ShowInTaskbar=false}){
 var frame=new ScrollFrame(content);form.Controls.Add(frame);form.Show();Pump();frame.Sync();Pump();
 var bar=Bar(frame);Check(bar.Maximum>0,content.GetType().Name+" range");
 frame.ScrollTo(false,bar.Maximum);Pump();Check(bar.Value==bar.Maximum,content.GetType().Name+" reaches bottom");bottom();
 frame.ScrollTo(false,0);Pump();Check(bar.Value==0,content.GetType().Name+" returns to top");
 form.Size=new Size(540,420);Pump();Check(bar.Width==ScrollVisual.Width,"consistent width after resize");
 using(var image=new Bitmap(frame.Width,frame.Height)){frame.DrawToBitmap(image,frame.ClientRectangle);Check(image.GetPixel(frame.Width-2,2).ToArgb()==Theme.Raised.ToArgb(),"shared track color");}
 form.Close();
 }}
 [STAThread]static void Main(){try{Application.EnableVisualStyles();
 var list=new BufferedDirectoryList{View=View.Details};list.Columns.Add("Files",280);for(int i=0;i<100;i++)list.Items.Add("wallpaper "+i);Test(list,()=>Check(list.Items[99].Bounds.Bottom<=list.ClientSize.Height,"last directory item visible"));
 foreach(int columns in new[]{2,4})using(var form=new Form{Size=new Size(900,400),ShowInTaskbar=false}){
 var table=new BufferedDirectoryList{View=View.Details};for(int i=0;i<columns;i++)table.Columns.Add("column "+i,100);Theme.StyleDirectory(table);var frame=new ScrollFrame(table);form.Controls.Add(frame);form.Show();
 foreach(int count in new[]{3,100,0}){table.Items.Clear();for(int i=0;i<count;i++)table.Items.Add("item "+i);Pump();frame.Sync();Pump();
 foreach(int width in new[]{900,740}){form.Width=width;Pump();Check(table.Columns.Cast<ColumnHeader>().Sum(c=>c.Width)==table.ClientSize.Width,"header fills client width: "+columns+" columns, "+count+" items");}}
 form.Close();}
 var box=new ListBox{BorderStyle=BorderStyle.None};for(int i=0;i<100;i++)box.Items.Add("favorite "+i);Test(box,()=>Check(box.TopIndex>70,"listbox position"));
 var text=new TextBox{Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false,BorderStyle=BorderStyle.None,Text=string.Join("\r\n",Enumerable.Range(0,100).Select(i=>"download "+i).ToArray())};text.Select(3,5);Test(text,()=>Check(text.SelectionStart==3&&text.SelectionLength==5,"text selection preserved"));
 var flow=new DarkFlowPanel{AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false};for(int i=0;i<30;i++)flow.Controls.Add(new Label{Text="setting "+i,Size=new Size(250,50)});Test(flow,()=>Check(flow.AutoScrollPosition.Y< -1000,"flow position"));
 }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}}
}
