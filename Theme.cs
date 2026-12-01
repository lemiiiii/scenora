using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Theme {
    [System.Runtime.InteropServices.DllImport("uxtheme.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr handle,string app,string id);
    public static void DarkChrome(Control control){if(control.IsHandleCreated)SetWindowTheme(control.Handle,"Explorer",null);else control.HandleCreated+=delegate{SetWindowTheme(control.Handle,"Explorer",null);};}
    public static Control InputCard(Control input,string title){var card=new GlassPanel{Dock=DockStyle.Fill,Padding=new Padding(12),Margin=new Padding(0,0,0,12)};input.Dock=DockStyle.Fill;input.BackColor=Surface;input.ForeColor=Text;var box=input as TextBoxBase;if(box!=null)box.BorderStyle=BorderStyle.None;var list=input as ListBox;if(list!=null)list.BorderStyle=BorderStyle.None;card.Controls.Add(new ScrollFrame(input));card.Controls.Add(new Label{Text=title,Dock=DockStyle.Top,Height=30,ForeColor=Muted});return card;}

    public static readonly Color Background=Color.FromArgb(221,239,247), Surface=Color.FromArgb(252,253,252), Raised=Color.FromArgb(223,232,236), Border=Color.FromArgb(105,130,147), Text=Color.FromArgb(74,90,106), Muted=Color.FromArgb(74,90,106), Accent=Color.FromArgb(247,249,248), Secondary=Color.FromArgb(191,227,208), Star=Color.FromArgb(242,226,176), Selection=Color.FromArgb(216,232,243);
    public static Control MainBackdrop(Control c){Control root=null;for(var p=c;p!=null;p=p.Parent){if(p is AuroraLayout)return p;if(p is StarForm)root=p;}return root;}
    static bool OnSolidCard(Control c){for(var p=c.Parent;p!=null;p=p.Parent){var card=p as GlassPanel;if(card!=null)return !card.ClearSurface;if(p is StarForm)break;}return false;}
    static Point BackdropOffset(Control c,Control root){int x=0,y=0;for(var p=c;p!=null&&p!=root;p=p.Parent){x+=p.Left;y+=p.Top;}return new Point(x,y);}
    public static Color BackdropColor(Control c){if(OnSolidCard(c))return Surface;var root=MainBackdrop(c);if(root==null)return c.Parent==null?Background:c.Parent.BackColor.A==0?Background:c.Parent.BackColor;return SharedBackdrop.Sample(BackdropOffset(c,root),root.ClientSize);}
    public static void PaintBackdrop(Graphics g,Control c){if(OnSolidCard(c)){g.Clear(Surface);return;}var root=MainBackdrop(c);if(root==null){g.Clear(c.Parent==null?Background:c.Parent.BackColor.A==0?Background:c.Parent.BackColor);return;}SharedBackdrop.Draw(g,c.ClientRectangle,BackdropOffset(c,root),root.ClientSize);}
    public static GraphicsPath Round(RectangleF r,float radius) {
        var p=new GraphicsPath();float d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    public static void PaintButton(Graphics g,Rectangle bounds,bool hover,bool down,bool accent,bool enabled) {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var rect=new RectangleF(1,1,bounds.Width-3,bounds.Height-4);
        using(var shadow=Round(new RectangleF(1,3,rect.Width,rect.Height),9))using(var b=new SolidBrush(Color.FromArgb(205,216,224)))g.FillPath(b,shadow);
        using(var path=Round(rect,9)) {
            Color top=accent?(hover?Color.White:Accent):hover?Color.FromArgb(220,235,246):Color.FromArgb(239,245,249);
            Color bottom=accent?Color.FromArgb(242,246,248):hover?Color.FromArgb(204,224,239):Color.FromArgb(221,232,241);
            if(down){top=accent?Color.FromArgb(224,234,242):Color.FromArgb(198,218,234);bottom=top;} if(!enabled){top=Surface;bottom=Surface;}
            using(var fill=new LinearGradientBrush(rect,top,bottom,90))g.FillPath(fill,path);
            using(var stroke=new Pen(enabled?(accent?Color.FromArgb(111,141,162):Color.FromArgb(136,158,175)):Color.FromArgb(199,210,218),accent?1.3f:1f))g.DrawPath(stroke,path);
        }
    }
    public static void DrawFileIcon(Graphics g,float x,float y,string kind){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        if(kind=="folder"){using(var b=new SolidBrush(Color.FromArgb(199,157,72))){g.FillRectangle(b,x,y+2,9,4);g.FillRectangle(b,x,y+5,22,15);}using(var b=new SolidBrush(Color.FromArgb(234,196,110)))g.FillRectangle(b,x+1,y+8,20,11);return;}
        Color color=kind=="video"?Color.FromArgb(58,131,161):kind=="image"?Color.FromArgb(93,143,127):kind=="archive"?Color.FromArgb(176,140,83):Color.FromArgb(126,139,152);
        using(var path=Round(new RectangleF(x+2,y,18,22),3))using(var b=new SolidBrush(color))g.FillPath(b,path);
        using(var b=new SolidBrush(Color.White))using(var pen=new Pen(Color.White,1.3f)){
            if(kind=="video")g.FillPolygon(b,new[]{new PointF(x+8,y+6),new PointF(x+8,y+16),new PointF(x+15,y+11)});
            else if(kind=="image"){g.FillEllipse(b,x+6,y+4,3,3);g.DrawLines(pen,new[]{new PointF(x+5,y+17),new PointF(x+10,y+10),new PointF(x+13,y+13),new PointF(x+16,y+9)});}
            else if(kind=="archive"){for(int i=3;i<18;i+=4)g.FillRectangle(b,x+10,y+i,3,2);}
            else{for(int i=6;i<18;i+=4)g.DrawLine(pen,x+6,y+i,x+16,y+i);}
        }
    }
    public static void StyleDirectory(ListView list) {
        list.OwnerDraw=true;list.BackColor=Surface;list.ForeColor=Text;
        var images=new ImageList {ImageSize=new Size(1,44)};images.Images.Add(new Bitmap(1,44));list.SmallImageList=images;
        list.Disposed+=delegate {images.Dispose();};
        list.DrawColumnHeader+=delegate(object s,DrawListViewColumnHeaderEventArgs e) {
            using(var fill=new SolidBrush(Raised))e.Graphics.FillRectangle(fill,e.Bounds);
            using(var font=new Font(list.Font,FontStyle.Bold))TextRenderer.DrawText(e.Graphics,e.Header.Text,font,new Rectangle(e.Bounds.X+12,e.Bounds.Y,e.Bounds.Width-12,e.Bounds.Height),Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        };
        list.DrawItem+=delegate(object s,DrawListViewItemEventArgs e){if(list.View!=View.Details)e.DrawDefault=true;else using(var fill=new SolidBrush(e.Item.Selected?Selection:Surface))e.Graphics.FillRectangle(fill,new Rectangle(0,e.Bounds.Y,list.ClientSize.Width,e.Bounds.Height));};
        list.ClientSizeChanged+=delegate{if(list.Columns.Count<2||list.ClientSize.Width<100)return;int available=list.ClientSize.Width;if(list.Columns.Count==2){list.Columns[1].Width=90;list.Columns[0].Width=Math.Max(80,available-90);}else if(list.Columns.Count==4){list.Columns[1].Width=110;list.Columns[2].Width=100;list.Columns[3].Width=168;list.Columns[0].Width=Math.Max(150,available-378);}};
        list.DrawSubItem+=delegate(object s,DrawListViewSubItemEventArgs e) {
            Color bg=e.Item.Selected?Selection:e.ItemIndex%2==0?Surface:Color.FromArgb(243,248,246);
            using(var fill=new SolidBrush(bg))e.Graphics.FillRectangle(fill,e.Bounds);
            if(e.ColumnIndex==0&&e.Item.Selected)using(var fill=new SolidBrush(Accent))e.Graphics.FillRectangle(fill,e.Bounds.X,e.Bounds.Y+7,3,e.Bounds.Height-14);
            int inset=12;var entry=e.Item.Tag as QuarkEntry;
            if(e.ColumnIndex==0&&entry!=null){string ext=System.IO.Path.GetExtension(entry.file_name??"").ToLowerInvariant();string kind=entry.dir?"folder":entry.IsVideo?"video":entry.IsImage?"image":new[]{".zip",".rar",".7z",".mpkg"}.Contains(ext)?"archive":"text";DrawFileIcon(e.Graphics,e.Bounds.X+12,e.Bounds.Y+9,kind);inset=42;}
            TextRenderer.DrawText(e.Graphics,e.SubItem.Text,list.Font,new Rectangle(e.Bounds.X+inset,e.Bounds.Y,e.Bounds.Width-inset-8,e.Bounds.Height),e.ColumnIndex==0?Text:Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        };
    }
}
class SoftButton : Button {
    bool hover,down;public bool Accent;
    public SoftButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Height=42;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Theme.Background;ForeColor=Theme.Text;Cursor=Cursors.Hand;Margin=new Padding(0,0,10,0);}
    protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hover=false;down=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnPaint(PaintEventArgs e){Theme.PaintBackdrop(e.Graphics,this);Theme.PaintButton(e.Graphics,ClientRectangle,hover,down,Accent,Enabled);PaintContent(e.Graphics);if(Focused&&ShowFocusCues)using(var p=Theme.Round(new RectangleF(3,3,Width-7,Height-9),7))using(var pen=new Pen(Theme.Border,2))e.Graphics.DrawPath(pen,p);}
    protected virtual void PaintContent(Graphics g){TextRenderer.DrawText(g,Text,Font,new Rectangle(8,0,Width-16,Height-2),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}

}

class BufferedWallpaperList : ListBox {
    public BufferedWallpaperList(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
}
class BufferedDirectoryList : ListView {
    [System.Runtime.InteropServices.DllImport("uxtheme.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr handle,string app,string id);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr handle,int msg,IntPtr w,IntPtr l);
    public BufferedDirectoryList(){DoubleBuffered=true;BackColor=Theme.Surface;ForeColor=Theme.Text;BorderStyle=BorderStyle.None;}
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);SetWindowTheme(Handle,"Explorer",null);var header=SendMessage(Handle,0x101f,IntPtr.Zero,IntPtr.Zero);if(header!=IntPtr.Zero)SetWindowTheme(header,"ItemsView",null);}

}

class SmoothWallpaperList : Control {
    public readonly System.Collections.Generic.List<object> Items=new System.Collections.Generic.List<object>();
    public int ItemHeight=52;
    public event DrawItemEventHandler DrawItem;
    public event System.EventHandler SelectedIndexChanged;
    readonly Timer animation=new Timer {Interval=15};
    float offset,target;int selected=-1,updates;bool dragging;float grab;
    const int TrackWidth=ScrollVisual.Width;
    float Maximum {get{return System.Math.Max(0,Items.Count*ItemHeight-ClientSize.Height);}}
    public int TopIndex {get{return (int)(offset/ItemHeight);}set{offset=target=Clamp(value*ItemHeight);Invalidate();}}
    public int SelectedIndex {get{return selected;}set{int next=value>=0&&value<Items.Count?value:-1;if(next==selected)return;selected=next;if(SelectedIndexChanged!=null)SelectedIndexChanged(this,System.EventArgs.Empty);Invalidate();}}
    public SmoothWallpaperList(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);TabStop=true;AccessibleRole=AccessibleRole.List;animation.Tick+=delegate{offset+=(target-offset)*0.28f;if(System.Math.Abs(target-offset)<0.3f){offset=target;animation.Stop();}Invalidate();};}
    float Clamp(float value){return System.Math.Max(0,System.Math.Min(Maximum,value));}
    public void BeginUpdate(){updates++;}
    public void EndUpdate(){updates=System.Math.Max(0,updates-1);offset=Clamp(offset);target=Clamp(target);Invalidate();}
    RectangleF Thumb {get{var r=ScrollVisual.Thumb(Height,(int)Maximum,Height,(int)offset);r.X+=Width-TrackWidth;return r;}}
    protected override void OnPaint(PaintEventArgs e){if(updates>0)return;if(Theme.MainBackdrop(this)!=null)Theme.PaintBackdrop(e.Graphics,this);else e.Graphics.Clear(BackColor);e.Graphics.SetClip(new Rectangle(0,0,System.Math.Max(0,Width-TrackWidth),Height));for(int i=(int)(offset/ItemHeight);i<Items.Count&&i*ItemHeight-offset<Height;i++){var bounds=new Rectangle(0,(int)(i*ItemHeight-offset),Width-TrackWidth,ItemHeight);if(DrawItem!=null)DrawItem(this,new DrawItemEventArgs(e.Graphics,Font,bounds,i,i==selected?DrawItemState.Selected:DrawItemState.None));}e.Graphics.ResetClip();ScrollVisual.Paint(e.Graphics,new Rectangle(Width-TrackWidth,0,TrackWidth,Height),Thumb,Maximum>0,false);}
    protected override void OnMouseWheel(MouseEventArgs e){target=Clamp(target-e.Delta/120f*88);animation.Start();base.OnMouseWheel(e);}
    protected override void OnMouseDown(MouseEventArgs e){Focus();if(e.X>=Width-TrackWidth&&Maximum>0){animation.Stop();var thumb=Thumb;grab=thumb.Contains(e.Location)?e.Y-thumb.Y:thumb.Height/2;dragging=true;Capture=true;DragThumb(e.Y);}else if(e.X<Width-TrackWidth){SelectedIndex=(int)((e.Y+offset)/ItemHeight);}base.OnMouseDown(e);}
    void DragThumb(int y){float travel=Height-8-Thumb.Height;if(travel>0){offset=target=Clamp((y-grab-4)/travel*Maximum);Invalidate();}}
    protected override void OnMouseMove(MouseEventArgs e){if(dragging)DragThumb(e.Y);base.OnMouseMove(e);}
    protected override void OnMouseUp(MouseEventArgs e){dragging=false;Capture=false;base.OnMouseUp(e);}
    protected override void OnMouseDoubleClick(MouseEventArgs e){if(e.X<Width-TrackWidth)base.OnMouseDoubleClick(e);}
    protected override bool IsInputKey(Keys keyData){return keyData==Keys.Up||keyData==Keys.Down||keyData==Keys.Home||keyData==Keys.End||keyData==Keys.PageUp||keyData==Keys.PageDown||base.IsInputKey(keyData);}
    protected override void OnKeyDown(KeyEventArgs e){int index=selected;switch(e.KeyCode){case Keys.Up:index--;break;case Keys.Down:index++;break;case Keys.Home:index=0;break;case Keys.End:index=Items.Count-1;break;case Keys.PageUp:index-=System.Math.Max(1,Height/ItemHeight);break;case Keys.PageDown:index+=System.Math.Max(1,Height/ItemHeight);break;default:base.OnKeyDown(e);return;}SelectedIndex=System.Math.Max(0,System.Math.Min(Items.Count-1,index));if(selected*ItemHeight<offset)target=Clamp(selected*ItemHeight);else if((selected+1)*ItemHeight>offset+Height)target=Clamp((selected+1)*ItemHeight-Height);animation.Start();e.Handled=true;base.OnKeyDown(e);}
    protected override void OnResize(System.EventArgs e){offset=Clamp(offset);target=Clamp(target);base.OnResize(e);}
    protected override void Dispose(bool disposing){if(disposing)animation.Dispose();base.Dispose(disposing);}
}

class LibraryTabTrack : Panel {
 public LibraryTabTrack(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
 protected override void OnPaint(PaintEventArgs e){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var path=Theme.Round(new RectangleF(0,0,Width-1,Height-1),13))using(var fill=new SolidBrush(Theme.Background))e.Graphics.FillPath(fill,path);}
}
class LibraryTabButton : Button {
 public bool Selected;public int Glyph;bool hover,pressed;
 public LibraryTabButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Theme.Background;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.PageTab;}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;var bounds=new RectangleF(1,1,Width-3,Height-4);
  if(Selected){using(var shadow=Theme.Round(new RectangleF(1,3,bounds.Width,bounds.Height),10))using(var b=new SolidBrush(Color.FromArgb(205,216,224)))g.FillPath(b,shadow);}
  if(Selected||hover||pressed)using(var path=Theme.Round(bounds,10)){using(var b=new SolidBrush(pressed?Color.FromArgb(198,218,234):Selected?Theme.Selection:Theme.Raised))g.FillPath(b,path);if(Selected)using(var pen=new Pen(Theme.Border))g.DrawPath(pen,path);}
  Color ink=Selected?Theme.Text:Theme.Muted;using(var font=new Font(Font,Selected?FontStyle.Bold:FontStyle.Regular)){int textWidth=TextRenderer.MeasureText(Text,font).Width;float left=(Width-textWidth-(Glyph<0?0:28))/2f;float y=(Height-18)/2f;
   using(var pen=new Pen(ink,1.5f)){pen.LineJoin=LineJoin.Round;
    if(Glyph==0){for(int row=0;row<2;row++)for(int col=0;col<2;col++)using(var square=Theme.Round(new RectangleF(left+col*9,y+row*9,6,6),1.4f))g.DrawPath(pen,square);}
    else if(Glyph==1){g.DrawLines(pen,new[]{new PointF(left+8,y),new PointF(left+10.5f,y+5.5f),new PointF(left+16,y+8),new PointF(left+10.5f,y+10.5f),new PointF(left+8,y+16),new PointF(left+5.5f,y+10.5f),new PointF(left,y+8),new PointF(left+5.5f,y+5.5f),new PointF(left+8,y)});}
    else if(Glyph>=0){g.DrawLines(pen,new[]{new PointF(left,y+4),new PointF(left,y+1),new PointF(left+6,y+1),new PointF(left+9,y+4),new PointF(left+17,y+4),new PointF(left+17,y+15),new PointF(left,y+15),new PointF(left,y+4),new PointF(left+17,y+4)});}
   }TextRenderer.DrawText(g,Text,font,new Rectangle((int)left+(Glyph<0?0:26),0,Width-(int)left-(Glyph<0?0:26),Height-2),ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
  }
 }
}
class GearButton : Button {
    bool hover;
    public GearButton(){Size=new Size(32,32);Text="";AccessibleName="设置";AccessibleDescription="打开拾景设置";Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Theme.Background;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
    protected override void OnMouseEnter(System.EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(System.EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Parent==null?Theme.Background:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;float cx=Width/2f,cy=Height/2f;var points=new PointF[32];for(int i=0;i<32;i++){double angle=(i-0.5)*System.Math.PI/16;float radius=(i%4==0||i%4==3)?7:9;points[i]=new PointF(cx+(float)System.Math.Cos(angle)*radius,cy+(float)System.Math.Sin(angle)*radius);}using(var path=new GraphicsPath(FillMode.Alternate)){path.AddPolygon(points);path.AddEllipse(cx-3.2f,cy-3.2f,6.4f,6.4f);using(var brush=new SolidBrush(hover?Theme.Text:Theme.Muted))g.FillPath(brush,path);}}
}

// Read-only text retains the native selection, copy menu and horizontal scrolling.
class SelectableText : TextBox {
 public SelectableText(){ReadOnly=true;BorderStyle=BorderStyle.None;BackColor=Theme.Background;ForeColor=Theme.Muted;TabStop=true;HideSelection=true;AutoSize=false;Height=24;Cursor=Cursors.IBeam;}
 public override string Text {get{return base.Text;}set{if(base.Text==value)return;int start=SelectionStart,length=SelectionLength;base.Text=value;if(Focused)Select(Math.Min(start,TextLength),Math.Min(length,Math.Max(0,TextLength-start)));}}
 protected override void OnLeave(EventArgs e){Select(0,0);base.OnLeave(e);}
 protected override void OnLocationChanged(EventArgs e){base.OnLocationChanged(e);if(Theme.MainBackdrop(this)!=null)BackColor=Theme.BackdropColor(this);}
 protected override void OnParentChanged(EventArgs e){base.OnParentChanged(e);if(Theme.MainBackdrop(this)!=null)BackColor=Theme.BackdropColor(this);}
 protected override void OnKeyDown(KeyEventArgs e){if(e.Control&&e.KeyCode==Keys.A){SelectAll();e.SuppressKeyPress=true;return;}base.OnKeyDown(e);}
}

// Static painted scenery: no animation loop, blur capture, or background GPU surface.
public class StarForm : Form {
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
 // Buffer the complete native control tree, not just the Form background.
 // Embedded forms inherit composition from their top-level host. Browser/GPU
 // hosts opt out so their independent swap chains remain unaffected.
 protected virtual bool CompositeChildren {get{return true;}}
 protected override CreateParams CreateParams {get{var cp=base.CreateParams;if(TopLevel&&CompositeChildren)cp.ExStyle|=0x02000000;return cp;}}
 protected override void WndProc(ref Message m){
  if(m.Msg==0x0014&&m.WParam!=IntPtr.Zero){using(var g=Graphics.FromHdc(m.WParam))g.Clear(BackColor);m.Result=new IntPtr(1);return;}
  base.WndProc(ref m);
 }
 public StarForm(){DoubleBuffered=true;BackColor=Theme.Background;ForeColor=Theme.Text;Font=new Font("Microsoft YaHei UI",10);SetStyle(ControlStyles.ResizeRedraw,true);}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);if(TopLevel)try{int dark=0;DwmSetWindowAttribute(Handle,20,ref dark,4);int color=ColorTranslator.ToWin32(Color.White);DwmSetWindowAttribute(Handle,35,ref color,4);}catch{}}
 protected override void SetVisibleCore(bool value){if(value)ThemeTree(this);base.SetVisibleCore(value);}
 protected override void OnLoad(EventArgs e){ThemeTree(this);base.OnLoad(e);}
 static void ThemeTree(Control root){foreach(Control c in root.Controls){if(c is Form)continue;
   if(c is TextBoxBase||c is ListBox||c is NumericUpDown||c is ComboBox){c.BackColor=c is SelectableText?Theme.BackdropColor(c):Theme.Raised;c.ForeColor=c is SelectableText?Theme.Muted:Theme.Text;Theme.DarkChrome(c);var edit=c as TextBoxBase;if(edit!=null)edit.BorderStyle=edit is SelectableText||edit.Multiline?BorderStyle.None:BorderStyle.FixedSingle;}
   else if(c is Label||c is CheckBox){if(c.ForeColor==SystemColors.ControlText)c.ForeColor=Theme.Text;c.BackColor=Theme.MainBackdrop(c)!=null?Color.Transparent:root.BackColor;}
   else if(c is Panel&&c.BackColor!=Color.Transparent&&!(c is GlassPanel)&&!(c is LibraryTabTrack)&&c.BackColor!=Theme.Surface&&c.BackColor!=Theme.Raised)c.BackColor=Theme.MainBackdrop(c)!=null?Color.Transparent:root.BackColor;
   ThemeTree(c);
  }}
 protected override void OnPaintBackground(PaintEventArgs e){if(Width<1||Height<1)return;Theme.PaintBackdrop(e.Graphics,this);}

}
class GlassPanel : Panel {
 public bool ClearSurface;
 public GlassPanel(){DoubleBuffered=true;BackColor=Theme.Surface;Padding=new Padding(16);SetStyle(ControlStyles.ResizeRedraw,true);}
 protected override void OnPaintBackground(PaintEventArgs e){Theme.PaintBackdrop(e.Graphics,this);if(Width<2||Height<2)return;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var path=Theme.Round(new RectangleF(0,0,Width-1,Height-1),16)){if(!ClearSurface)using(var fill=new SolidBrush(Theme.Surface))e.Graphics.FillPath(fill,path);using(var pen=new Pen(Color.FromArgb(ClearSurface?100:255,Theme.Border)))e.Graphics.DrawPath(pen,path);}}
}
class StarToggle : CheckBox {
 bool hover;
 public StarToggle(){BackColor=Theme.Background;AutoSize=false;Size=new Size(400,36);Cursor=Cursors.Hand;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
 public override Size GetPreferredSize(Size proposedSize){return new Size(TextRenderer.MeasureText(Text,Font).Width+66,36);}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnPaint(PaintEventArgs e){Theme.PaintBackdrop(e.Graphics,this);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var p=Theme.Round(new RectangleF(1,8,38,20),10)){using(var b=new SolidBrush(Checked?Theme.Selection:Theme.Raised))e.Graphics.FillPath(b,p);using(var pen=new Pen(Theme.Border))e.Graphics.DrawPath(pen,p);}using(var b=new SolidBrush(Checked?Theme.Text:Theme.Muted))e.Graphics.FillEllipse(b,Checked?23:5,12,12,12);TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(52,0,Width-52,Height),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);if(Focused||hover)using(var pen=new Pen(Theme.Accent))e.Graphics.DrawLine(pen,52,Height-3,Math.Min(Width-4,80),Height-3);}
}
// Match mpv --panscan=1: fill the primary screen, preserving aspect, centered.
static class WallpaperFraming {
 public static float ScreenAspect {get{var b=Screen.PrimaryScreen.Bounds;return b.Width/(float)Math.Max(1,b.Height);}}
 public static RectangleF CenterCrop(Size source,float aspect){float w=source.Width,h=source.Height;if(w/h>aspect)w=h*aspect;else h=w/aspect;return new RectangleF((source.Width-w)/2,(source.Height-h)/2,w,h);}
 public static void Draw(Graphics g,Image image,RectangleF destination){if(destination.Width<=0||destination.Height<=0)return;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;using(var attributes=new System.Drawing.Imaging.ImageAttributes()){attributes.SetWrapMode(WrapMode.TileFlipXY);var source=CenterCrop(image.Size,ScreenAspect);g.DrawImage(image,Rectangle.Round(destination),source.X,source.Y,source.Width,source.Height,GraphicsUnit.Pixel,attributes);}}
 public static Bitmap Thumbnail(Image image,int width){int height=Math.Max(1,(int)Math.Round(width/ScreenAspect));var result=new Bitmap(width,height);using(var g=Graphics.FromImage(result))Draw(g,image,new Rectangle(0,0,width,height));return result;}
}
class CoverPicture : PictureBox {
 public CoverPicture(){SizeMode=PictureBoxSizeMode.Normal;BackColor=Theme.Surface;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
 protected override void OnPaint(PaintEventArgs e){if(Theme.MainBackdrop(this)!=null)Theme.PaintBackdrop(e.Graphics,this);else e.Graphics.Clear(Parent==null?Theme.Surface:Parent.BackColor);if(Image==null){base.OnPaint(e);return;}float aspect=WallpaperFraming.ScreenAspect,w=Width,h=w/aspect;if(h>Height){h=Height;w=h*aspect;}var destination=new RectangleF((Width-w)/2,(Height-h)/2,w,h);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;var saved=e.Graphics.Save();using(var clip=Theme.Round(destination,10)){e.Graphics.SetClip(clip);WallpaperFraming.Draw(e.Graphics,Image,destination);}e.Graphics.Restore(saved);}
}

class StarBanner : Panel {
 protected override void OnPaintBackground(PaintEventArgs e){Theme.PaintBackdrop(e.Graphics,this);}
 public StarBanner(){DoubleBuffered=true;BackColor=Theme.Background;SetStyle(ControlStyles.ResizeRedraw,true);}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float x=Math.Max(20,Width-340),y=Height/2f;using(var pen=new Pen(Color.FromArgb(55,Theme.Secondary)))g.DrawLines(pen,new[]{new PointF(x,y+9),new PointF(x+64,y-12),new PointF(x+140,y+13),new PointF(x+216,y-8),new PointF(x+292,y+5)});for(int i=0;i<5;i++){float px=x+new[]{0,64,140,216,292}[i],py=y+new[]{9,-12,13,-8,5}[i];using(var brush=new SolidBrush(Color.FromArgb(24,Theme.Star)))g.FillEllipse(brush,px-7,py-7,14,14);using(var brush=new SolidBrush(Theme.Star))g.FillEllipse(brush,px-1.5f,py-1.5f,3,3);}using(var pen=new Pen(Color.FromArgb(120,Theme.Secondary))) {g.DrawLine(pen,x+140,y+8,x+140,y+18);g.DrawLine(pen,x+135,y+13,x+145,y+13);}}
}

class DarkFlowPanel : FlowLayoutPanel {
 [System.Runtime.InteropServices.DllImport("uxtheme.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr handle,string app,string id);
 public DarkFlowPanel(){DoubleBuffered=true;BackColor=Theme.Background;}
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);SetWindowTheme(Handle,"Explorer",null);}
}

// Shared geometry and paint for every app-owned scrollbar.
static class ScrollVisual {
 public const int Width=20;
 public static RectangleF Thumb(int length,int maximum,int page,int value){float h=Math.Min(Math.Max(0,length-8),Math.Max(36,length*page/(float)Math.Max(1,maximum+page)));return new RectangleF(4,4+(maximum==0?0:value/(float)maximum*(length-8-h)),12,h);}
 public static void Paint(Graphics g,Rectangle bounds,RectangleF thumb,bool enabled,bool horizontal){g.SmoothingMode=SmoothingMode.AntiAlias;using(var b=new SolidBrush(Theme.Raised))g.FillRectangle(b,bounds);if(bounds.Width<8||bounds.Height<8)return;var r=horizontal?new RectangleF(thumb.Y,thumb.X,thumb.Height,thumb.Width):thumb;using(var path=Theme.Round(r,5))using(var b=new SolidBrush(enabled?Color.FromArgb(134,164,179):Theme.Border))g.FillPath(b,path);}
}
class SoftScrollBar : Control {
 public bool Horizontal;public int Maximum,Page,Value;public event Action<int> Scrolled;bool dragging;float grab;
 public SoftScrollBar(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);TabStop=true;AccessibleRole=AccessibleRole.ScrollBar;AccessibleName="滚动条";Cursor=Cursors.Hand;}
 int Length{get{return Horizontal?Width:Height;}}
 RectangleF Thumb{get{return ScrollVisual.Thumb(Length,Maximum,Page,Value);}}
 public void UpdateRange(int maximum,int page,int value){maximum=Math.Max(0,maximum);page=Math.Max(1,page);value=Math.Max(0,Math.Min(maximum,value));if(Maximum==maximum&&Page==page&&Value==value)return;Maximum=maximum;Page=page;Value=value;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){ScrollVisual.Paint(e.Graphics,ClientRectangle,Thumb,Maximum>0,Horizontal);}
 void MoveTo(int value){value=Math.Max(0,Math.Min(Maximum,value));if(Scrolled!=null)Scrolled(value);}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left||Maximum==0)return;Focus();float point=Horizontal?e.X:e.Y;var t=Thumb;grab=point>=t.Y&&point<=t.Bottom?point-t.Y:t.Height/2;dragging=true;Capture=true;Drag(point);}
 void Drag(float point){float travel=Length-8-Thumb.Height;if(travel>0)MoveTo((int)Math.Round((point-grab-4)/travel*Maximum));}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(dragging)Drag(Horizontal?e.X:e.Y);}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=false;Capture=false;}
 protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)dragging=false;base.OnMouseCaptureChanged(e);}
 protected override void OnMouseWheel(MouseEventArgs e){MoveTo(Value-e.Delta/120*Math.Max(1,Page/5));base.OnMouseWheel(e);}
 protected override bool IsInputKey(Keys key){return key==Keys.Up||key==Keys.Down||key==Keys.Left||key==Keys.Right||key==Keys.Home||key==Keys.End||key==Keys.PageUp||key==Keys.PageDown||base.IsInputKey(key);}
 protected override void OnKeyDown(KeyEventArgs e){switch(e.KeyCode){case Keys.Up:case Keys.Left:MoveTo(Value-1);break;case Keys.Down:case Keys.Right:MoveTo(Value+1);break;case Keys.Home:MoveTo(0);break;case Keys.End:MoveTo(Maximum);break;case Keys.PageUp:MoveTo(Value-Page);break;case Keys.PageDown:MoveTo(Value+Page);break;default:base.OnKeyDown(e);return;}e.Handled=true;}
}
// Keep native text selection, keyboard navigation and wheel handling. Clip only
// the native non-client scrollbars; no periodic polling or replacement list model.
class ScrollFrame : Panel {
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]struct Info {public int size;public uint mask;public int min,max;public uint page;public int pos,track;}
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool GetScrollInfo(IntPtr h,int bar,ref Info info);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 readonly Panel viewport=new Panel();readonly Control content;readonly SoftScrollBar vertical=new SoftScrollBar(),horizontal=new SoftScrollBar{Horizontal=true};Watcher watcher;bool queued,syncing;
 public ScrollFrame(Control control){DoubleBuffered=true;Dock=DockStyle.Fill;Margin=Padding.Empty;BackColor=control.BackColor;content=control;var listBox=control as ListBox;if(listBox!=null)listBox.IntegralHeight=false;viewport.BackColor=BackColor;Controls.Add(viewport);Controls.Add(vertical);Controls.Add(horizontal);control.Dock=DockStyle.None;control.Anchor=AnchorStyles.Top|AnchorStyles.Left;control.Location=Point.Empty;viewport.Controls.Add(control);vertical.Scrolled+=v=>ScrollTo(false,v);horizontal.Scrolled+=v=>ScrollTo(true,v);control.HandleCreated+=delegate{Attach();};control.HandleDestroyed+=delegate{if(watcher!=null){watcher.ReleaseHandle();watcher=null;}};control.SizeChanged+=delegate{Schedule();};control.TextChanged+=delegate{Schedule();};VisibleChanged+=delegate{Schedule();};if(control.IsHandleCreated)Attach();}
 void Attach(){watcher=new Watcher(this,content.Handle);Schedule();}
 void Schedule(){if(queued||syncing||IsDisposed||!IsHandleCreated)return;queued=true;BeginInvoke(new Action(delegate{queued=false;if(!IsDisposed)Sync();}));}
 Info Read(bool horizontalAxis){var info=new Info{size=System.Runtime.InteropServices.Marshal.SizeOf(typeof(Info)),mask=0x17};GetScrollInfo(content.Handle,horizontalAxis?0:1,ref info);return info;}
 protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);Sync();}
 public void Sync(){if(syncing||IsDisposed||content==null||!content.IsHandleCreated)return;syncing=true;try{int style=GetWindowLong(content.Handle,-16);bool v=(style&0x00200000)!=0,h=(style&0x00100000)!=0;int width=Math.Max(1,ClientSize.Width-ScrollVisual.Width),height=Math.Max(1,ClientSize.Height-(h?ScrollVisual.Width:0));viewport.SetBounds(0,0,width,height);vertical.SetBounds(width,0,ScrollVisual.Width,height);horizontal.Visible=h;horizontal.SetBounds(0,height,width,ScrollVisual.Width);content.SetBounds(0,0,width+(v?SystemInformation.VerticalScrollBarWidth:0),height+(h?SystemInformation.HorizontalScrollBarHeight:0));var vi=Read(false);var hi=Read(true);vertical.UpdateRange(v?Math.Max(0,vi.max-(int)vi.page+1-vi.min):0,(int)vi.page,vi.pos-vi.min);horizontal.UpdateRange(h?Math.Max(0,hi.max-(int)hi.page+1-hi.min):0,(int)hi.page,hi.pos-hi.min);}finally{syncing=false;}}
 public void ScrollTo(bool horizontalAxis,int value){if(!content.IsHandleCreated)return;var info=Read(horizontalAxis);int maximum=Math.Max(0,info.max-(int)info.page+1-info.min);value=Math.Max(0,Math.Min(maximum,value));int delta=value-(info.pos-info.min);var flow=content as ScrollableControl;var list=content as ListView;var box=content as ListBox;var edit=content as TextBoxBase;
  if(flow!=null){var point=flow.AutoScrollPosition;flow.AutoScrollPosition=new Point(horizontalAxis?value:-point.X,horizontalAxis?-point.Y:value);}
  else if(list!=null){int pixels=delta;if(!horizontalAxis&&list.Items.Count>0)pixels*=Math.Max(1,list.Items[0].Bounds.Height);SendMessage(list.Handle,0x1014,new IntPtr(horizontalAxis?pixels:0),new IntPtr(horizontalAxis?0:pixels));}
  else if(box!=null&&!horizontalAxis)box.TopIndex=value;
  else if(edit!=null)SendMessage(edit.Handle,0x00B6,new IntPtr(horizontalAxis?delta:0),new IntPtr(horizontalAxis?0:delta));
  else SendMessage(content.Handle,horizontalAxis?0x114:0x115,new IntPtr(4|((value+info.min)<<16)),IntPtr.Zero);
  Sync();
 }
 protected override void Dispose(bool disposing){if(disposing&&watcher!=null){watcher.ReleaseHandle();watcher=null;}base.Dispose(disposing);}
 sealed class Watcher : NativeWindow {readonly ScrollFrame owner;public Watcher(ScrollFrame frame,IntPtr handle){owner=frame;AssignHandle(handle);}protected override void WndProc(ref Message m){base.WndProc(ref m);if(m.Msg==0xF||m.Msg==0x5||m.Msg==0x115||m.Msg==0x114||m.Msg==0x20A||m.Msg==0x20E||m.Msg==0x100)owner.Schedule();}}
}

// Static, inexpensive scenery in the unused area beside the main actions.
class AuroraLayout : TableLayoutPanel {
 protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);RefreshText(this);}
 void RefreshText(Control root){foreach(Control c in root.Controls){if(c is SelectableText)c.BackColor=Theme.BackdropColor(c);RefreshText(c);}}
 public AuroraLayout(){DoubleBuffered=true;BackColor=Theme.Background;SetStyle(ControlStyles.ResizeRedraw,true);}
 protected override void OnPaintBackground(PaintEventArgs e){Theme.PaintBackdrop(e.Graphics,this);if(Width<720||Height<70)return;var g=e.Graphics;var saved=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;
 var area=new RectangleF(Width*.66f,Math.Max(8,Height-195),Width*.30f,100);g.SetClip(area);
 // Overlapping radial glows fade to zero at every edge; no stroked tube or hard endpoints.
 var clouds=new[]{new RectangleF(area.X+12,area.Y+12,area.Width*.68f,70),new RectangleF(area.X+area.Width*.32f,area.Y+26,area.Width*.62f,62),new RectangleF(area.X+area.Width*.25f,area.Y+6,area.Width*.44f,76)};
 for(int i=0;i<clouds.Length;i++)using(var cloud=new GraphicsPath()){cloud.AddEllipse(clouds[i]);using(var glow=new PathGradientBrush(cloud)){var tint=i==1?Theme.Accent:Theme.Secondary;glow.CenterColor=Color.FromArgb(i==0?90:60,tint);glow.SurroundColors=new[]{Color.FromArgb(0,tint)};g.FillPath(glow,cloud);}}
 var stars=new Random(41);for(int i=0;i<18;i++){float x=area.X+(float)stars.NextDouble()*area.Width,y=area.Y+(float)stars.NextDouble()*area.Height;float radius=i%7==0?1.5f:.8f;using(var b=new SolidBrush(Color.FromArgb(i%7==0?240:170,Theme.Star)))g.FillEllipse(b,x,y,radius*2,radius*2);if(i%11==0)using(var pen=new Pen(Color.FromArgb(80,Theme.Star))){g.DrawLine(pen,x-3,y+1,x+5,y+1);g.DrawLine(pen,x+1,y-3,x+1,y+5);}}
 g.Restore(saved);
 }
}

static class SharedBackdrop {
 static Bitmap backdrop;
 static void EnsureBackdrop(){if(backdrop!=null)return;backdrop=new Bitmap(360,240);var blue=Color.FromArgb(205,231,244);var white=Theme.Accent;
 for(int y=0;y<backdrop.Height;y++)for(int x=0;x<backdrop.Width;x++){double u=x/(double)(backdrop.Width-1),v=y/(double)(backdrop.Height-1);double wave=Math.Sin(u*7+v*3)*.07;double t=.06+.78*Math.Exp(-((u-.04)*(u-.04)/.10+(v-.12-wave)*(v-.12-wave)/.08))+.65*Math.Exp(-((u-.87)*(u-.87)/.10+(v-.32+wave)*(v-.32+wave)/.09))+.72*Math.Exp(-((u-.35)*(u-.35)/.13+(v-.86-wave)*(v-.86-wave)/.07));double headerFade=Math.Min(1,Math.Max(0,(Math.Abs(v-.15)-.045)/.05));double footerFade=Math.Min(1,Math.Max(0,(.88-v)/.06));t=Math.Max(0,Math.Min(.9,t))*headerFade*footerFade;backdrop.SetPixel(x,y,Color.FromArgb((int)(white.R+(blue.R-white.R)*t),(int)(white.G+(blue.G-white.G)*t),(int)(white.B+(blue.B-white.B)*t)));}}
 public static Color Sample(Point offset,Size size){EnsureBackdrop();int x=Math.Max(0,Math.Min(backdrop.Width-1,offset.X*backdrop.Width/Math.Max(1,size.Width))),y=Math.Max(0,Math.Min(backdrop.Height-1,offset.Y*backdrop.Height/Math.Max(1,size.Height)));return backdrop.GetPixel(x,y);}
 public static void Draw(Graphics g,Rectangle bounds,Point offset,Size size){EnsureBackdrop();var saved=g.Save();g.SetClip(bounds,CombineMode.Intersect);g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.DrawImage(backdrop,new Rectangle(-offset.X,-offset.Y,Math.Max(1,size.Width),Math.Max(1,size.Height)));g.Restore(saved);}
}
