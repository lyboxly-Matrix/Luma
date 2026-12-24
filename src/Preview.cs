// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WF=System.Windows.Forms;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Player {
    readonly DispatcherTimer hoverDelay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
    int hovered=-1;
    bool decoding,fitPending;
    readonly Border thumbnail=new Border{Width=176,Height=99,CornerRadius=new CornerRadius(10),Visibility=Visibility.Collapsed};
    void InitPreview(){
        var view=new StackPanel();
        view.Children.Add(thumbnail);tip.HorizontalAlignment=HorizontalAlignment.Center;view.Children.Add(tip);
        bubble=Glass(13);bubble.Child=view;bubble.Padding=new Thickness(5,5,5,6);
        bubble.VerticalAlignment=VerticalAlignment.Bottom;bubble.HorizontalAlignment=HorizontalAlignment.Left;
        bubble.Visibility=Visibility.Hidden;bubble.IsHitTestVisible=false;bubble.MinWidth=72;
        ui.Children.Add(bubble);seek.Hover=Preview;hoverDelay.Tick+=delegate{StartPreview();};
    }
    void Preview(double value,double x){
        if(mini||!loaded||value<0||panel!=""||duration<=0){
            hovered=-1;hoverDelay.Stop();bubble.Visibility=Visibility.Hidden;
            thumbnail.Visibility=Visibility.Collapsed;thumbnail.Background=null;return;
        }
        int next=(int)Math.Min(value,Math.Max(0,duration-.3));
        if(next!=hovered){
            hovered=next;hoverDelay.Stop();thumbnail.Visibility=Visibility.Collapsed;
            if(prefs.Previews&&chip.Text!="")hoverDelay.Start();
        }
        bubble.Visibility=Visibility.Visible;tip.Text=Clock(value);
        double cx=seek.TranslatePoint(new Point(x,0),ui).X;
        double width=thumbnail.Visibility==Visibility.Visible?188:72;
        bubble.Margin=new Thickness(Math.Max(6,Math.Min(ui.ActualWidth-width-6,cx-width/2)),0,0,133);
    }
    Engine worker;
    string workerPath="";
    bool workerLoaded;
    int serial,requestId;
    Action<BitmapSource> displayFrame;
    DateTime used,requested;
    readonly System.Collections.Generic.Dictionary<int,BitmapSource> frames=new System.Collections.Generic.Dictionary<int,BitmapSource>();
    readonly System.Collections.Generic.Queue<int> order=new System.Collections.Generic.Queue<int>();
    static int Nibble(char c){return c<='9'?c-'0':c-'a'+10;}
    static BitmapSource Pixels(string[] a){
        int w=int.Parse(a[2]),h=int.Parse(a[3]);
        string hex=a[4];
        if(w<1||w>320||h<1||h>320||hex.Length!=w*h*6)return null;
        byte[] rgb=new byte[w*h*3];
        for(int i=0;i<rgb.Length;i++)rgb[i]=(byte)(Nibble(hex[i*2])*16+Nibble(hex[i*2+1]));
        var bmp=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr24,null,rgb,w*3);bmp.Freeze();return bmp;
    }
    static string[] Message(Map e){
        if(!e.ContainsKey("args"))return new string[0];
        var args=new System.Collections.Generic.List<string>();
        foreach(object a in (System.Collections.IEnumerable)e["args"])args.Add(Convert.ToString(a));
        return args.ToArray();
    }
    void StopWorker(bool clear=false){
        if(worker!=null)worker.Dispose();
        worker=null;workerLoaded=false;decoding=false;displayFrame=null;serial++;
        if(clear){frames.Clear();order.Clear();workerPath="";}
    }
    void WorkerEvent(Map e){
        string type=Get(e,"event");
        if(type=="file-loaded"){workerLoaded=true;SendSeek();return;}
        if(type=="end-file"&&Get(e,"reason")=="error"){StopWorker();return;}
        if(type!="client-message")return;
        var a=Message(e);
        if(a.Length<2||a[1]!=serial.ToString())return;
        if(a[0]=="luma-miss"){StopWorker();return;}
        if(a[0]!="luma-thumb"||a.Length!=5)return;
        var img=Pixels(a);decoding=false;
        if(img==null)return;
        if(!frames.ContainsKey(requestId))order.Enqueue(requestId);
        frames[requestId]=img;
        while(order.Count>30)frames.Remove(order.Dequeue());
        var cb=displayFrame;displayFrame=null;
        if(cb!=null)cb(img);
    }
    void SendSeek(){
        worker.Command("script-message","luma-seek",serial.ToString(),requestId.ToString());
    }
    void GetFrame(string path,int sec,Action<BitmapSource> cb){
        if(path!=workerPath){StopWorker(true);workerPath=path;}
        used=DateTime.UtcNow;
        BitmapSource hit;
        if(frames.TryGetValue(sec,out hit)){cb(hit);return;}
        requested=used;decoding=true;displayFrame=cb;requestId=sec;serial++;
        if(workerLoaded){SendSeek();return;}
        if(worker!=null)return;
        worker=new Engine(Dispatcher,WorkerEvent,delegate{StopWorker();});
        try{worker.Start(IntPtr.Zero,delegate{worker.Command("loadfile",path,"replace");},true);}catch{StopWorker();}
    }
    void StartPreview(){
        if(decoding)return;
        hoverDelay.Stop();
        if(hovered<0||!loaded)return;
        int sec=hovered;string videoPath=file;
        GetFrame(file,sec,delegate(BitmapSource img){
            if(sec!=hovered||file!=videoPath||!loaded||panel!="")return;
            thumbnail.Background=new ImageBrush(img){Stretch=Stretch.Uniform};
            thumbnail.Visibility=Visibility.Visible;
            double x=seek.TranslatePoint(new Point(0,0),ui).X+seek.ActualWidth*sec/Math.Max(1,duration);
            bubble.Margin=new Thickness(Math.Max(6,Math.Min(ui.ActualWidth-194,x-94)),0,0,133);
            thumbnail.Opacity=0;Fade(thumbnail,1,125);
        });
    }
    void FitVideo(Map m){
        if(!fitPending||!Playing||!loaded||mini||full||expanded||!prefs.Fit)return;
        double w,h;
        if(!double.TryParse(Get(m,"dw"),out w)||!double.TryParse(Get(m,"dh"),out h)||w<=0||h<=0)return;
        fitPending=false;
        var area=WF.Screen.FromHandle(H).WorkingArea;
        double scale=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
        double width=Math.Max(MinWidth,Math.Min(ActualWidth,area.Width*.93/scale));
        double height=Math.Max(MinHeight,Math.Min(width*h/w,area.Height*.91/scale));
        width=Math.Max(MinWidth,Math.Min(width,height*w/h));
        double x=Math.Max(area.Left/scale,Math.Min(Left+(ActualWidth-width)/2,area.Right/scale-width));
        double y=Math.Max(area.Top/scale,Math.Min(Top+(ActualHeight-height)/2,area.Bottom/scale-height));
        BoundsTo(new Rect(x,y,width,height));
    }
}
