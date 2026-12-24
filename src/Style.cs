// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;

partial class Player {
    Border resumeTile=new Border(),aura=new Border{IsHitTestVisible=false},frost=new Border{IsHitTestVisible=false};
    Border tray;
    StackPanel leftTools,rightTools,transport;
    Grid controls;
    Button exitMini;
    TranslateTransform drift=new TranslateTransform();
    DateTime sampleDue;
    int sampleId;
    bool sampling;
    void Switch(string label,bool value,Action<bool> apply){
        var knob=new Border{Width=15,Height=15,Background=Brushes.White,CornerRadius=new CornerRadius(8),
            HorizontalAlignment=HorizontalAlignment.Left,Effect=Shadow(4,1)};
        var slide=new TranslateTransform(value?15:0,0);knob.RenderTransform=slide;
        var track=new SolidColorBrush(B(value?"#5278EA":"#525D75").Color);
        var shell=new Border{Width=36,Height=21,Background=track,CornerRadius=new CornerRadius(11),Padding=new Thickness(3),Child=knob};
        var row=Pair(T(label,13,White),shell);row.Width=268;
        var btn=Btn(row,"",delegate{
            value=!value;Animate(slide,TranslateTransform.XProperty,value?15:0,152);
            track.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(B(value?"#5278EA":"#525D75").Color,TimeSpan.FromMilliseconds(160)));
            apply(value);Changed();
        },294,39,"#0EFFFFFF",10);
        list.Children.Add(Margin(btn,0,1,0,2));
    }
    void InitWelcome(Image sky){
        home.ClipToBounds=true;
        var transform=new TransformGroup();transform.Children.Add(new ScaleTransform(1.045,1.045));transform.Children.Add(drift);
        sky.RenderTransformOrigin=new Point(.5,.5);sky.RenderTransform=transform;
        home.MouseMove+=delegate(object sender,System.Windows.Input.MouseEventArgs e){
            if(!SystemParameters.ClientAreaAnimation||panel!="")return;
            var point=e.GetPosition(home);
            Animate(drift,TranslateTransform.XProperty,(.5-point.X/ActualWidth)*13,340);
            Animate(drift,TranslateTransform.YProperty,(.5-point.Y/ActualHeight)*10,340);
        };
        resumeTile.HorizontalAlignment=HorizontalAlignment.Center;resumeTile.VerticalAlignment=VerticalAlignment.Bottom;
        resumeTile.Margin=new Thickness(0,0,0,28);home.Children.Add(resumeTile);ShowRecent();
    }
    void ShowRecent(){
        resumeTile.Child=null;
        if(!prefs.HomeCover||Playing)return;
        var item=prefs.Tracks.OrderByDescending(x=>x.Value.Seen).FirstOrDefault();
        if(item.Value==null)return;
        var v=item.Value;var path=item.Key;
        var cover=new Border{Width=96,Height=54,CornerRadius=new CornerRadius(10),Background=B("#452B3459"),Child=Icon("play",20)};
        var texts=new StackPanel{Width=205,VerticalAlignment=VerticalAlignment.Center};
        texts.Children.Add(T(Path.GetFileNameWithoutExtension(path),14,White,true));
        texts.Children.Add(Margin(Pair(T(v.Finished?"重新播放":"继续观看",12,Accent),T(Clock(v.Position)+"  /  "+Clock(v.Duration),12,Soft)),0,3,0,6));
        texts.Children.Add(new Border{Height=2,Background=B("#28FFFFFF"),Child=new Border{HorizontalAlignment=HorizontalAlignment.Left,
            Width=205*Math.Max(0,Math.Min(1,v.Position/Math.Max(1,v.Duration))),Background=Gradient(Accent,"#AC94FF",0)}});
        var shell=Glass(18);
        shell.Child=Btn(Row(cover,Margin(texts,15,0,17),Icon("right",16,Soft)),path,delegate{Open(path);},376,79,"#09FFFFFF",18);
        resumeTile.Child=shell;
        if(prefs.Previews&&!(prefs.Reopen&&path==prefs.LastFile)&&!path.StartsWith(@"\\")&&File.Exists(path)){
            GetFrame(path,(int)Math.Max(0,Math.Min(v.Position,v.Duration-1)),delegate(BitmapSource frame){
                if(Playing||!prefs.HomeCover)return;
                cover.Background=new ImageBrush(frame){Stretch=Stretch.UniformToFill};cover.Child=null;
                StopWorker();
            });
        }
    }
    void FrostTray(StackPanel content){
        var layers=new Grid();
        frost.Effect=new BlurEffect{Radius=14,RenderingBias=RenderingBias.Performance};
        var clip=new Border{Child=frost};
        clip.SizeChanged+=delegate{clip.Clip=new RectangleGeometry(new Rect(0,0,clip.ActualWidth,clip.ActualHeight),22,22);};
        layers.Children.Add(clip);layers.Children.Add(new Border{CornerRadius=new CornerRadius(22),Background=Gradient("#B2141931","#DA0C1021",90)});
        layers.Children.Add(content);tray.Child=layers;
        tray.Background=Gradient("#BB38415B","#9913192E",78);
        tray.BorderBrush=Gradient("#7AE8F8FF","#2497A7F2",72);
        tray.Effect=Shadow(28,6,.47);
        aura.HorizontalAlignment=HorizontalAlignment.Center;aura.VerticalAlignment=VerticalAlignment.Bottom;
        aura.Height=160;aura.MaxWidth=1080;aura.Margin=new Thickness(0,0,0,-12);
        deck.Children.Insert(0,aura);
    }
    void ClearArt(){
        sampleId++;sampling=false;sampleDue=DateTime.MinValue;
        aura.Background=null;frost.Background=null;seek.Tint=null;seek.InvalidateVisual();
    }
    void FrameTick(){
        var n=DateTime.UtcNow;
        if(worker!=null&&((decoding&&n-requested>TimeSpan.FromSeconds(5))||(!decoding&&n-used>TimeSpan.FromSeconds(14))))StopWorker();
        if(sleepAt.HasValue&&DateTime.Now>=sleepAt.Value){sleepAt=null;Close();return;}
        if(!loaded||mini||hidden||WindowState==WindowState.Minimized||chip.Text==""||(!prefs.Ambient&&!prefs.Dynamic)||n<sampleDue)return;
        if(paused&&sampling)return;
        if(sampling&&n<sampleDue.AddSeconds(4))return;
        if(paused&&frost.Background!=null&&sampleDue!=DateTime.MinValue)return;
        sampling=true;sampleDue=n.AddSeconds(4);
        Cmd("script-message-to","frames","luma-sample",(++sampleId).ToString());
    }
    void FrameMessage(string[] args){
        if(args.Length<2||args[1]!=sampleId.ToString())return;
        sampling=false;
        if(args[0]!="luma-palette"||args.Length!=5)return;
        var sample=Pixels(args);if(sample==null)return;
        byte[] rgb=new byte[sample.PixelWidth*sample.PixelHeight*3];sample.CopyPixels(rgb,sample.PixelWidth*3,0);
        double r=0,g=0,b=0,n=0;
        for(int i=0;i<rgb.Length;i+=3){
            double weight=1+(Math.Max(rgb[i],Math.Max(rgb[i+1],rgb[i+2]))-Math.Min(rgb[i],Math.Min(rgb[i+1],rgb[i+2])))/24.0;
            r+=rgb[i+2]*weight;g+=rgb[i+1]*weight;b+=rgb[i]*weight;n+=weight;
        }
        double high=Math.Max(30,Math.Max(r,Math.Max(g,b))/n);
        Color color=Color.FromRgb((byte)(45+200*r/n/high),(byte)(45+200*g/n/high),(byte)(45+200*b/n/high));
        if(prefs.Ambient){
            frost.Background=new ImageBrush(sample){Stretch=Stretch.Fill,Viewbox=new Rect(.08,.75,.84,.21),ViewboxUnits=BrushMappingMode.RelativeToBoundingBox};
            var tone=Color.FromArgb((byte)Math.Min(104,high*.95),color.R,color.G,color.B);
            aura.Background=new RadialGradientBrush(tone,Colors.Transparent){RadiusX=.56,RadiusY=.52};
            aura.Opacity=.5;Fade(aura,1,600);
        }
        if(prefs.Dynamic){
            seek.Tint=new LinearGradientBrush(Color.FromRgb(101,235,255),Color.FromRgb((byte)(95+color.R*.58),(byte)(95+color.G*.58),(byte)(95+color.B*.58)),0);
            seek.InvalidateVisual();
        }
    }
    void PinVolume(){
        var box=(FrameworkElement)volume.Parent;
        volume.LostMouseCapture+=delegate{if(!box.IsMouseOver){volume.BeginAnimation(WidthProperty,new DoubleAnimation(0,TimeSpan.FromMilliseconds(170)));Fade(volume,0,130);}};
        volume.Width=0;volume.Opacity=0;
        box.MouseEnter+=delegate{
            if(mini||ActualWidth<858)return;
            volume.BeginAnimation(WidthProperty,new DoubleAnimation(73,TimeSpan.FromMilliseconds(180)));Fade(volume,1,140);
        };
        box.MouseLeave+=delegate{
            if(!volume.Dragging){volume.BeginAnimation(WidthProperty,new DoubleAnimation(0,TimeSpan.FromMilliseconds(200)));Fade(volume,0,145);}
        };
    }
    void DeckLayout(){
        if(tray==null||exitMini==null)return;
        resumeTile.Visibility=ActualHeight>=520?Visibility.Visible:Visibility.Collapsed;
        top.Visibility=mini?Visibility.Collapsed:Visibility.Visible;
        exitMini.Visibility=mini?Visibility.Visible:Visibility.Collapsed;
        rightTools.Children[2].Visibility=ActualWidth<740?Visibility.Collapsed:Visibility.Visible;
        rightTools.Visibility=leftTools.Visibility=mini?Visibility.Collapsed:Visibility.Visible;
        stackBox.Margin=mini?new Thickness(9,0,9,0):new Thickness(21,8,21,10);
        tray.Margin=mini?new Thickness(8,0,8,7):new Thickness(21,0,21,21);
        tray.Height=mini?50:103;
        seek.Visibility=mini?Visibility.Collapsed:Visibility.Visible;
        controls.Height=mini?46:57;
        transport.LayoutTransform=new ScaleTransform(mini?.78:1,mini?.78:1);
        deck.Height=mini?65:154;deck.Background=mini?Brushes.Transparent:(Brush)Gradient("#00060B1A","#97060B1A",90);
        aura.Visibility=mini?Visibility.Hidden:Visibility.Visible;
        drawer.Width=Math.Min(340,Math.Max(270,ActualWidth-34));
    }
    StackPanel stackBox;
    void PlayGlyph(){
        var icon=Icon(paused?"play":"pause",25,Ink);icon.RenderTransformOrigin=new Point(.5,.5);
        var scale=new ScaleTransform(.64,.64);icon.RenderTransform=scale;icon.Opacity=.3;play.Content=icon;
        Animate(scale,ScaleTransform.ScaleXProperty,1,180);Animate(scale,ScaleTransform.ScaleYProperty,1,180);Fade(icon,1,150);
    }
}
