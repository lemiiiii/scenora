using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
class HeartButton : SoftButton {
    bool liked,negative;
    public bool Negative {get{return negative;}set{negative=value;Liked=liked;}}
    public bool Liked { get { return liked; } set { liked=value; Text=negative?(liked?"已不喜欢":"不喜欢"):(liked?"已喜欢":"喜欢"); AccessibleName=negative?(liked?"已不喜欢，点击取消屏蔽随机":"不喜欢，点击排除随机抽选"):(liked?"已喜欢，点击取消喜欢":"未喜欢，点击喜欢"); Invalidate(); } }
    public HeartButton() { Width=112; Liked=false; }
    protected override void PaintContent(Graphics g) {
        float x=0,y=0;
        Color color=Enabled?(negative?Theme.Text:Color.FromArgb(215,58,76)):Theme.Muted;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=new GraphicsPath()) {
            path.AddBezier(x+9,y+17,x+6,y+14,x,y+9,x,y+5);
            path.AddBezier(x,y+5,x,y-1,x+7,y-2,x+9,y+3);
            path.AddBezier(x+9,y+3,x+12,y-2,x+18,y-1,x+18,y+5);
            path.AddBezier(x+18,y+5,x+18,y+9,x+12,y+14,x+9,y+17);path.CloseFigure();
            using(var transform=new Matrix(0.78f,0,0,0.78f,21,(Height-15)/2f-1))path.Transform(transform);
            if(liked)using(var brush=new SolidBrush(color))g.FillPath(brush,path);
            using(var pen=new Pen(color,1.4f))g.DrawPath(pen,path);
            if(negative){float cy=Height/2f;using(var gap=new Pen(Theme.Surface,3.8f))g.DrawLine(gap,22,cy+7,35,cy-7);using(var slash=new Pen(color,1.4f))g.DrawLine(slash,22,cy+7,35,cy-7);}
        }
        TextRenderer.DrawText(g,Text,Font,new Rectangle(44,0,Width-50,Height-2),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
    }
}
