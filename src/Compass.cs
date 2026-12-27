// Optional build step for the Windows launcher icon. Draws the same compass as the title bar.
using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

internal static class Compass {
    static byte[] Render(int size) {
        using(var image=new Bitmap(size,size,PixelFormat.Format32bppArgb))
        using(var g=Graphics.FromImage(image))
        using(var night=new SolidBrush(Color.FromArgb(20,39,43)))
        using(var gilt=new SolidBrush(Color.FromArgb(237,195,124)))
        using(var patina=new SolidBrush(Color.FromArgb(128,161,144)))
        using(var ochre=new Pen(gilt,size<48?5:2))
        using(var axis=new Pen(patina,2))
        using(var bytes=new MemoryStream()) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(size/128f,size/128f);
            g.FillEllipse(night,2,2,124,124);
            g.DrawEllipse(ochre,5,5,118,118);
            g.TranslateTransform(64,64);
            if(size>=48)g.DrawEllipse(axis,-43,-43,86,86);
            for(int n=0;n<8;n++) {
                int tip=(n&1)==0?-55:-32;
                g.FillPolygon(gilt,new[]{new Point(0,tip),new Point(-10,-8),new Point(0,0)});
                g.FillPolygon(patina,new[]{new Point(0,tip),new Point(10,-8),new Point(0,0)});
                g.RotateTransform(45);
            }
            g.FillEllipse(night,-8,-8,16,16);
            g.FillEllipse(gilt,-5,-5,10,10);
            image.Save(bytes,ImageFormat.Png);
            return bytes.ToArray();
        }
    }
    public static void Main(string[] args) {
        int[] sizes={16,24,32,48,64,128,256};
        using(var w=new BinaryWriter(File.Open(args[0],FileMode.CreateNew,FileAccess.Write))){
            w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
            int offset=6+sizes.Length*16;
            var encoded=new List<byte[]>();
            foreach(int size in sizes){
                var b=Render(size);encoded.Add(b);
                w.Write((byte)size);w.Write((byte)size);w.Write((short)0);w.Write((short)1);w.Write((short)32);
                w.Write(b.Length);w.Write(offset);offset+=b.Length;
            }
            foreach(var b in encoded)w.Write(b);
        }
    }
}
