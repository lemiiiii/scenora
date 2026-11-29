using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Theme {
    public static readonly Color Background=Color.FromArgb(246,246,246), Surface=Color.FromArgb(255,255,255), Raised=Color.FromArgb(238,238,238), Border=Color.FromArgb(215,215,215), Text=Color.FromArgb(42,42,42), Muted=Color.FromArgb(112,112,112), Accent=Color.FromArgb(60,60,60), Selection=Color.FromArgb(235,235,235);
    public static GraphicsPath Round(RectangleF r,float radius) {
        var p=new GraphicsPath();float d=radius*2;p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    public static void PaintButton(Graphics g,Rectangle bounds,bool hover,bool down,bool accent,bool enabled) {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var rect=new RectangleF(1,1,bounds.Width-3,bounds.Height-4);
        using(var shadow=Round(new RectangleF(1,3,rect.Width,rect.Height),9))using(var b=new SolidBrush(Color.FromArgb(226,226,226)))g.FillPath(b,shadow);
        using(var path=Round(rect,9)) {
            Color top=accent?Color.FromArgb(66,66,66):hover?Color.FromArgb(244,244,244):Color.FromArgb(255,255,255);
            Color bottom=accent?Color.FromArgb(44,44,44):Color.FromArgb(245,245,245);
            if(down){top=accent?Color.FromArgb(32,32,32):Color.FromArgb(225,225,225);bottom=top;} if(!enabled){top=Surface;bottom=Surface;}
            using(var fill=new LinearGradientBrush(rect,top,bottom,90))g.FillPath(fill,path);
            using(var stroke=new Pen(accent?Color.FromArgb(60,60,60):Border))g.DrawPath(stroke,path);
        }
    }
    public static void DrawFileIcon(Graphics g,float x,float y,string kind){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        if(kind=="folder"){using(var b=new SolidBrush(Color.FromArgb(199,157,72))){g.FillRectangle(b,x,y+2,9,4);g.FillRectangle(b,x,y+5,22,15);}using(var b=new SolidBrush(Color.FromArgb(234,196,110)))g.FillRectangle(b,x+1,y+8,20,11);return;}
        Color color=kind=="video"?Color.FromArgb(135,113,164):kind=="image"?Color.FromArgb(93,143,127):kind=="archive"?Color.FromArgb(176,140,83):Color.FromArgb(126,139,152);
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
        var images=new ImageList {ImageSize=new Size(1,38)};images.Images.Add(new Bitmap(1,38));list.SmallImageList=images;
        list.Disposed+=delegate {images.Dispose();};
        list.DrawColumnHeader+=delegate(object s,DrawListViewColumnHeaderEventArgs e) {
            using(var fill=new SolidBrush(Raised))e.Graphics.FillRectangle(fill,e.Bounds);
            using(var font=new Font(list.Font,FontStyle.Bold))TextRenderer.DrawText(e.Graphics,e.Header.Text,font,new Rectangle(e.Bounds.X+12,e.Bounds.Y,e.Bounds.Width-12,e.Bounds.Height),Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        };
        list.DrawItem+=delegate(object s,DrawListViewItemEventArgs e){if(list.View!=View.Details)e.DrawDefault=true;};
        list.DrawSubItem+=delegate(object s,DrawListViewSubItemEventArgs e) {
            Color bg=e.Item.Selected?Selection:e.ItemIndex%2==0?Surface:Color.FromArgb(249,249,249);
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
    protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(BackColor);Theme.PaintButton(e.Graphics,ClientRectangle,hover,down,Accent,Enabled);PaintContent(e.Graphics);}
    protected virtual void PaintContent(Graphics g){TextRenderer.DrawText(g,Text,Font,new Rectangle(8,0,Width-16,Height-2),Enabled?(Accent?Color.White:Theme.Text):Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}

}

class BufferedWallpaperList : ListBox {
    public BufferedWallpaperList(){SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
}
class BufferedDirectoryList : ListView {
    public BufferedDirectoryList(){DoubleBuffered=true;}
}

class SmoothWallpaperList : Control {
    public readonly System.Collections.Generic.List<object> Items=new System.Collections.Generic.List<object>();
    public int ItemHeight=52;
    public event DrawItemEventHandler DrawItem;
    public event System.EventHandler SelectedIndexChanged;
    readonly Timer animation=new Timer {Interval=15};
    float offset,target;int selected=-1,updates;bool dragging;float grab;
    const int TrackWidth=20;
    float Maximum {get{return System.Math.Max(0,Items.Count*ItemHeight-ClientSize.Height);}}
    public int TopIndex {get{return (int)(offset/ItemHeight);}set{offset=target=Clamp(value*ItemHeight);Invalidate();}}
    public int SelectedIndex {get{return selected;}set{int next=value>=0&&value<Items.Count?value:-1;if(next==selected)return;selected=next;if(SelectedIndexChanged!=null)SelectedIndexChanged(this,System.EventArgs.Empty);Invalidate();}}
    public SmoothWallpaperList(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);TabStop=true;AccessibleRole=AccessibleRole.List;animation.Tick+=delegate{offset+=(target-offset)*0.28f;if(System.Math.Abs(target-offset)<0.3f){offset=target;animation.Stop();}Invalidate();};}
    float Clamp(float value){return System.Math.Max(0,System.Math.Min(Maximum,value));}
    public void BeginUpdate(){updates++;}
    public void EndUpdate(){updates=System.Math.Max(0,updates-1);offset=Clamp(offset);target=Clamp(target);Invalidate();}
    RectangleF Thumb {get{float height=System.Math.Max(36,ClientSize.Height*ClientSize.Height/(float)System.Math.Max(ClientSize.Height,Items.Count*ItemHeight));height=System.Math.Min(ClientSize.Height-8,height);return new RectangleF(Width-TrackWidth+4,4+(Maximum==0?0:offset/Maximum*(Height-8-height)),12,height);}}
    protected override void OnPaint(PaintEventArgs e){if(updates>0)return;e.Graphics.Clear(BackColor);e.Graphics.SetClip(new Rectangle(0,0,System.Math.Max(0,Width-TrackWidth),Height));for(int i=(int)(offset/ItemHeight);i<Items.Count&&i*ItemHeight-offset<Height;i++){var bounds=new Rectangle(0,(int)(i*ItemHeight-offset),Width-TrackWidth,ItemHeight);if(DrawItem!=null)DrawItem(this,new DrawItemEventArgs(e.Graphics,Font,bounds,i,i==selected?DrawItemState.Selected:DrawItemState.None));}e.Graphics.ResetClip();e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var brush=new SolidBrush(Theme.Raised))e.Graphics.FillRectangle(brush,Width-TrackWidth,0,TrackWidth,Height);if(Height>12)using(var path=Theme.Round(Thumb,5))using(var brush=new SolidBrush(Maximum>0?System.Drawing.Color.FromArgb(155,155,155):Theme.Border))e.Graphics.FillPath(brush,path);}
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
 protected override void OnPaint(PaintEventArgs e){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var path=Theme.Round(new RectangleF(0,0,Width-1,Height-1),13))using(var fill=new SolidBrush(Color.FromArgb(233,233,233)))e.Graphics.FillPath(fill,path);}
}
class LibraryTabButton : Button {
 public bool Selected;public int Glyph;bool hover,pressed;
 public LibraryTabButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Color.FromArgb(233,233,233);Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.PageTab;}
 protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;var bounds=new RectangleF(1,1,Width-3,Height-4);
  if(Selected){using(var shadow=Theme.Round(new RectangleF(1,3,bounds.Width,bounds.Height),10))using(var b=new SolidBrush(Color.FromArgb(211,211,211)))g.FillPath(b,shadow);}
  if(Selected||hover||pressed)using(var path=Theme.Round(bounds,10)){using(var b=new SolidBrush(pressed?Color.FromArgb(225,225,225):Selected?Theme.Surface:Color.FromArgb(242,242,242)))g.FillPath(b,path);if(Selected)using(var pen=new Pen(Color.FromArgb(220,220,220)))g.DrawPath(pen,path);}
  Color ink=Selected?Theme.Text:Theme.Muted;using(var font=new Font(Font,Selected?FontStyle.Bold:FontStyle.Regular)){int textWidth=TextRenderer.MeasureText(Text,font).Width;float left=(Width-textWidth-28)/2f;float y=(Height-18)/2f;
   using(var pen=new Pen(ink,1.5f)){pen.LineJoin=LineJoin.Round;
    if(Glyph==0){for(int row=0;row<2;row++)for(int col=0;col<2;col++)using(var square=Theme.Round(new RectangleF(left+col*9,y+row*9,6,6),1.4f))g.DrawPath(pen,square);}
    else if(Glyph==1){g.DrawLines(pen,new[]{new PointF(left+8,y),new PointF(left+10.5f,y+5.5f),new PointF(left+16,y+8),new PointF(left+10.5f,y+10.5f),new PointF(left+8,y+16),new PointF(left+5.5f,y+10.5f),new PointF(left,y+8),new PointF(left+5.5f,y+5.5f),new PointF(left+8,y)});}
    else{g.DrawLines(pen,new[]{new PointF(left,y+4),new PointF(left,y+1),new PointF(left+6,y+1),new PointF(left+9,y+4),new PointF(left+17,y+4),new PointF(left+17,y+15),new PointF(left,y+15),new PointF(left,y+4),new PointF(left+17,y+4)});}
   }TextRenderer.DrawText(g,Text,font,new Rectangle((int)left+26,0,Width-(int)left-26,Height-2),ink,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
  }
 }
}
class GearButton : Button {
    bool hover;
    public GearButton(){Size=new Size(32,32);Text="";AccessibleName="设置";AccessibleDescription="打开拾景设置";Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;BackColor=Theme.Background;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
    protected override void OnMouseEnter(System.EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(System.EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;float cx=Width/2f,cy=Height/2f;var points=new PointF[32];for(int i=0;i<32;i++){double angle=(i-0.5)*System.Math.PI/16;float radius=(i%4==0||i%4==3)?7:9;points[i]=new PointF(cx+(float)System.Math.Cos(angle)*radius,cy+(float)System.Math.Sin(angle)*radius);}using(var path=new GraphicsPath(FillMode.Alternate)){path.AddPolygon(points);path.AddEllipse(cx-3.2f,cy-3.2f,6.4f,6.4f);using(var brush=new SolidBrush(hover?Theme.Text:Theme.Muted))g.FillPath(brush,path);}}
}

// Read-only text retains the native selection, copy menu and horizontal scrolling.
class SelectableText : TextBox {
 public SelectableText(){ReadOnly=true;BorderStyle=BorderStyle.None;BackColor=Theme.Background;ForeColor=Theme.Muted;TabStop=true;HideSelection=true;AutoSize=false;Height=24;Cursor=Cursors.IBeam;}
 public override string Text {get{return base.Text;}set{if(base.Text==value)return;int start=SelectionStart,length=SelectionLength;base.Text=value;if(Focused)Select(Math.Min(start,TextLength),Math.Min(length,Math.Max(0,TextLength-start)));}}
 protected override void OnLeave(EventArgs e){Select(0,0);base.OnLeave(e);}
 protected override void OnKeyDown(KeyEventArgs e){if(e.Control&&e.KeyCode==Keys.A){SelectAll();e.SuppressKeyPress=true;return;}base.OnKeyDown(e);}
}
