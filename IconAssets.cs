using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
public static class IconAssets {
    static GraphicsPath Round(float x,float y,float w,float h,float r) {
        var p=new GraphicsPath(); p.AddArc(x,y,r,r,180,90);p.AddArc(x+w-r,y,r,r,270,90);p.AddArc(x+w-r,y+h-r,r,r,0,90);p.AddArc(x,y+h-r,r,r,90,90);p.CloseFigure();return p;
    }
    public static Bitmap Draw(int size) {
        var b=new Bitmap(size,size,PixelFormat.Format32bppArgb);
        using(var g=Graphics.FromImage(b)) {
            g.SmoothingMode=SmoothingMode.AntiAlias; g.ScaleTransform(size/256f,size/256f);
            using(var tile=Round(8,8,240,240,62))using(var bg=new LinearGradientBrush(new Point(20,0),new Point(230,256),Color.FromArgb(24,52,69),Color.FromArgb(9,22,39)))g.FillPath(bg,tile);
            using(var frame=Round(43,52,170,149,28))using(var pen=new Pen(Color.FromArgb(117,235,209),9))g.DrawPath(pen,frame);
            using(var sun=new SolidBrush(Color.FromArgb(255,216,143)))g.FillEllipse(sun,159,75,25,25);
            using(var mountain=new LinearGradientBrush(new Point(0,110),new Point(0,200),Color.FromArgb(100,231,197),Color.FromArgb(31,128,150))) {
                g.FillPolygon(mountain,new[]{new PointF(48,174),new PointF(96,114),new PointF(137,163),new PointF(163,135),new PointF(208,181),new PointF(208,192),new PointF(48,192)});
            }
            using(var play=new SolidBrush(Color.FromArgb(244,255,251)))g.FillPolygon(play,new[]{new PointF(109,143),new PointF(109,178),new PointF(139,160)});
        }
        return b;
    }
    public static void Main(string[] args) {
        string root=args[0]; var sizes=new[]{16,24,32,48,64,128,256};var images=new List<byte[]>();
        foreach(int size in sizes)using(var b=Draw(size))using(var ms=new MemoryStream()){b.Save(ms,ImageFormat.Png);images.Add(ms.ToArray());if(size==256)b.Save(Path.Combine(root,"Shijing-icon.png"),ImageFormat.Png);}
        using(var w=new BinaryWriter(File.Create(Path.Combine(root,"Shijing.ico")))) {
            w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)sizes.Length);int offset=6+sizes.Length*16;
            for(int i=0;i<sizes.Length;i++){w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)0);w.Write((byte)0);w.Write((ushort)1);w.Write((ushort)32);w.Write(images[i].Length);w.Write(offset);offset+=images[i].Length;}
            foreach(var bytes in images)w.Write(bytes);
        }
    }
}
