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
    public static Bitmap Draw(Image source,int size) {
        // Supersample the rounded alpha edge, preserving the supplied artwork.
        int canvas=Math.Max(1024,size*4);
        using(var large=new Bitmap(canvas,canvas,PixelFormat.Format32bppArgb)) {
            using(var g=Graphics.FromImage(large)) {
                g.Clear(Color.Transparent);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                using(var tile=Round(0,0,canvas,canvas,canvas*0.32f)) {
                    g.SetClip(tile);
                    float scale=Math.Max((float)canvas/source.Width,(float)canvas/source.Height);
                    g.DrawImage(source,(canvas-source.Width*scale)/2,(canvas-source.Height*scale)/2,source.Width*scale,source.Height*scale);
                }
            }
            var result=new Bitmap(size,size,PixelFormat.Format32bppArgb);
            using(var g=Graphics.FromImage(result)) {
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.DrawImage(large,new Rectangle(0,0,size,size),0,0,canvas,canvas,GraphicsUnit.Pixel);
            }
            return result;
        }
    }
    public static void Main(string[] args) {
        string root=args[0]; var sizes=new[]{16,20,24,32,40,48,64,96,128,256};var images=new List<byte[]>();
        using(var source=Image.FromFile(Path.Combine(root,"Icon-source.png"))) {
            foreach(int size in sizes)using(var b=Draw(source,size))using(var ms=new MemoryStream()){b.Save(ms,ImageFormat.Png);images.Add(ms.ToArray());}
            using(var preview=Draw(source,512))preview.Save(Path.Combine(root,"Shijing-icon.png"),ImageFormat.Png);
        }
        using(var w=new BinaryWriter(File.Create(Path.Combine(root,"Shijing.ico")))) {
            w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)sizes.Length);int offset=6+sizes.Length*16;
            for(int i=0;i<sizes.Length;i++){w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)(sizes[i]==256?0:sizes[i]));w.Write((byte)0);w.Write((byte)0);w.Write((ushort)1);w.Write((ushort)32);w.Write(images[i].Length);w.Write(offset);offset+=images[i].Length;}
            foreach(var bytes in images)w.Write(bytes);
        }
    }
}
