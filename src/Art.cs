// SPDX-License-Identifier: GPL-2.0-or-later
// Generates the home wallpaper and multi-resolution application icon at build time.
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class Art {
    const int W=1920,H=1080;
    static Random rng=new Random(14);
    static double[] rgb=new double[W*H*3];
    static void Add(int x,int y,double r,double g,double b,double power) {
        if(x<0||x>=W||y<0||y>=H)return;
        int i=(y*W+x)*3;
        rgb[i]+=r*power;rgb[i+1]+=g*power;rgb[i+2]+=b*power;
    }
    static double Bell(double x){return Math.Exp(-x*x);}
    static void Wallpaper(){
        // Fine threads moving through three overlapping sheets of light.
        for(int x=0;x<W;x++){
            double u=(double)x/W;
            for(int y=0;y<H;y++){
                double v=(double)y/H;
                Add(x,y,35,32,89,Bell((u-.35)/.48)*Bell((v-.52)/.48));
                Add(x,y,26,70,100,Bell((u-1)/.32)*Bell((v-.42)/.43));
                Add(x,y,52,15,104,Bell((u-.03)/.32)*Bell((v-.65)/.49));
            }
        }
        for(int k=0;k<3;k++)for(int j=0;j<1100;j++){
            double t=(j+rng.NextDouble())/1100.0;
            double power=(.085+rng.NextDouble()*.16)*(1+3.1*Bell((t-.05)/.05)+2.2*Bell((t-.9)/.09));
            if(j%53==0) power*=6;
            for(int x=0;x<W;x++){
                double u=(double)x/W;
                double h=k==0?.62+.19*Math.Sin(u*5.2-.44+t*1.65)-.26*t+.1*Math.Sin(u*10+t*3):
                    k==1?.68+.19*Math.Cos(u*5.5+3.12-t*1.5)-.12*t+.09*Math.Sin(8*u-1.6+t*3):
                    .67+.17*Math.Sin(u*4.6-.61+t*.34)-.15*t-.36*Bell((u-1.04+t*.03)/.24)+.082*Math.Cos(10*u+3*t);
                h+=.0006*Math.Sin(t*70+u*5);
                double l=(.36+.64*Bell((t-.35)/.49))*(1-.83*Bell((u-.5)/.235));
                double a=k==0?1-u:k==1?.65:1.55*u;
                double y=h*H;
                double c=Bell((u-.96)/.34);
                double r= k==1?111:100-80*c,g=k==1?68:87+133*c,b=255;
                for(int p=-1;p<=2;p++)Add(x,(int)y+p,r,g,b,.36*power*a*l*Bell(((int)y+p-y)/1.24));
                Add(x,(int)(y+36*(rng.NextDouble()+rng.NextDouble()-1)),r,g,b,.8*power*a*l);
            }
        }
        for(int j=0;j<880;j++){
            int x=rng.Next(W),y=rng.Next(H);
            double a=rng.NextDouble()*.55,rad=.36+rng.NextDouble()*1.14;
            for(int m=-5;m<=5;m++)for(int n=-5;n<=5;n++)
                Add(x+m,y+n,152,196,255,a*(Math.Exp(-(m*m+n*n)/(rad*rad))+.1*Math.Exp(-(m*m+n*n)/12.0)));
        }
        byte[] bytes=new byte[W*H*3];
        for(int i=0;i<bytes.Length;i++){
            double v=(i/3/W)/(double)H;
            double f=.4+.6*Math.Sin(v*Math.PI);
            double light=(1-Math.Exp(-rgb[i]/240))*f;
            bytes[i]=(byte)Math.Min(255,(i%3==0?7:i%3==1?10:21)+243*light+(rng.NextDouble()-.5)*3);
        }
        Save(BitmapSource.Create(W,H,96,96,PixelFormats.Rgb24,null,bytes,W*3),"sky.jpg");
    }
    static byte[] Save(BitmapSource src,string file){
        BitmapEncoder encoder=file=="sky.jpg"?(BitmapEncoder)new JpegBitmapEncoder{QualityLevel=94}:new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(src));
        using(var s=new MemoryStream()){
            encoder.Save(s);var b=s.ToArray();if(file!=null)File.WriteAllBytes(file,b);return b;
        }
    }
    static void Layer(DrawingContext dc,string path,string from,string to,double angle){
        dc.DrawGeometry(new LinearGradientBrush((Color)ColorConverter.ConvertFromString(from),(Color)ColorConverter.ConvertFromString(to),angle),null,Geometry.Parse(path));
    }
    static byte[] Logo(int size){
        var v=new DrawingVisual();
        using(var d=v.RenderOpen()){
            d.PushTransform(new ScaleTransform(size/100.0,size/100.0));
            Layer(d,"M12,23 Q12,3 30,10 L86,41 Q99,50 86,59 L30,90 Q12,98 12,77 Z","#8D8AFE","#5853F6",70);
            Layer(d,"M12,23 Q12,3 30,10 L86,41 Q99,50 86,59 L59,74 L26,32 Q19,21 12,23","#84FFF2","#4888FF",40);
            Layer(d,"M12,77 C12,64 46,58 67,39 Q73,33 68,31 L86,41 Q99,50 86,59 L30,90 Q12,98 12,77","#EF9BFF","#8C60FF",0);
            Layer(d,"M36,35 Q36,29 42,32 L68,47 Q73,50 68,53 L42,68 Q36,71 36,65 Z","#FFFFFF","#DDFFFF",90);
            d.Pop();
        }
        var bmp=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);
        bmp.Render(v);return Save(bmp,size==256?"mark.png":null);
    }
    [STAThread] static void Main(){
        Wallpaper();
        int[] sizes={16,24,32,48,64,128,256};
        byte[][] data=Array.ConvertAll(sizes,Logo);
        using(var b=new BinaryWriter(File.Create("Luma.ico"))){
            b.Write((short)0);b.Write((short)1);b.Write((short)sizes.Length);
            int off=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++){
                b.Write((byte)sizes[i]);b.Write((byte)sizes[i]);b.Write((short)0);
                b.Write((short)1);b.Write((short)32);b.Write(data[i].Length);b.Write(off);
                off+=data[i].Length;
            }
            foreach(var bytes in data)b.Write(bytes);
        }
    }
}

