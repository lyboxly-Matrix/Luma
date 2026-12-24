// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Map=System.Collections.Generic.Dictionary<string,object>;
using WF=System.Windows.Forms;

partial class Player:Window{
    Settings prefs=Settings.Read();
    Grid root=new Grid(),ui=new Grid{Background=B("#01000000")},home=new Grid(),top=new Grid(),deck=new Grid();
    WindowsFormsHost host=new WindowsFormsHost{Visibility=Visibility.Collapsed};
    WF.Panel video;
    string loadingPath;
    bool connecting;
    Window glass;
    Engine engine;
    Button play,sound,fullButton,maxButton,pin,speed,history;
    StackPanel movieTitle;
    Rail seek,volume;
    Border notice,drawer,bubble,drop;
    TextBlock name=T("",14,White,true),time=T("00:00",13,White,true),length=T("00:00",13,Soft),note=T(""),tip=T("",12),chip=T("",11,Accent,true);
    DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
    DateTime motion=DateTime.Now,lastSave=DateTime.Now,hideNote,changeAt;
    bool paused=true,loaded,full,expanded,hidden,dirty,quitting,saveError;
    bool Playing {get{return engine!=null;}}
    string file="",pending="",sid="no",second="no",aid="auto",hw="–",source="–",target="–",panel="";
    Watch watch;
    double pos,duration;
    List<Map> tracks=new List<Map>();
    Rect previous,normal;
    Point? press;
    DispatcherTimer click=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(235)};
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Bounds rect);
    [StructLayout(LayoutKind.Sequential)]struct Bounds{public int L,T,R,B;}
    IntPtr H {get{return new WindowInteropHelper(this).Handle;}}
    [STAThread]public static void Main(string[] args){
        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        #if TEST
        Settings.FilePath=System.IO.Path.Combine(Environment.CurrentDirectory,"test-settings.json");
        #endif
        var p=new Player();
        app.MainWindow=p;
        p.Loaded+=delegate{
            #if TEST
            p.Smoke(args);
            #else
            var f=args.Length>0?args[0]:p.prefs.Reopen?p.prefs.LastFile:"";
            if(File.Exists(f))p.Open(f);
            else if(args.Length>0)p.Toast("找不到指定的视频文件");
            #endif
        };
        app.Run(p);
    }
    Player(){
        WindowStyle=WindowStyle.None;Background=Brushes.Black;Title="Luma";
        var area=SystemParameters.WorkArea;
        Width=Math.Min(1080,area.Width*.86);Height=Math.Min(655,area.Height*.87);
        MinWidth=660;MinHeight=420;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(6),
            CornerRadius=new CornerRadius(0),GlassFrameThickness=new Thickness(0),UseAeroCaptionButtons=false});
        UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        Content=root;root.Children.Add(ui);
        BuildHome(); InitCaptions(); BuildTop(); BuildDeck(); BuildExtras(); InitFeatures();
        Input(this);
        SizeChanged+=delegate{Sync();Layout();PositionSubs();};LocationChanged+=delegate{Sync();};
        StateChanged+=delegate{Sync();};
        timer.Interval=TimeSpan.FromMilliseconds(480);
        timer.Tick+=delegate{Tick();};timer.Start();
        click.Tick+=delegate{click.Stop();if(loaded)Toggle();};
        Closing+=delegate{quitting=true;timer.Stop();StopWorker(true);Save();if(engine!=null)engine.Dispose();};
    }
    void BuildHome(){
        var sky=Pic("sky.jpg");sky.Stretch=Stretch.UniformToFill;home.Children.Add(sky);
        var shade=new RadialGradientBrush(B("#74101630").Color,Colors.Transparent){RadiusX=.38,RadiusY=.54};
        home.Children.Add(new Border{Background=shade});
        var center=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,0,18)};
        var word=new FormattedText("Luma",System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal),60,Brushes.White,1.0);
        var lettering=new System.Windows.Shapes.Path{Data=word.BuildGeometry(new Point()),Stretch=Stretch.Uniform,
            Fill=Gradient("#FFFFFF","#D9E5FF",90),Width=149,Height=54};
        var logo=Row(Pic("mark.png",76),Margin(lettering,10,0));
        logo.HorizontalAlignment=HorizontalAlignment.Center;logo.Effect=Shadow(35,5,.36);
        center.Children.Add(logo);
        var lift=new TranslateTransform(0,12);center.RenderTransform=lift;center.Opacity=0;
        home.Loaded+=delegate{Animate(lift,TranslateTransform.YProperty,0,350);Fade(center,1,290);};
        var shortcut=new Border{Child=T("Ctrl  O",11,"#525973",true),Padding=new Thickness(6,2,6,2),Background=B("#130B1834"),CornerRadius=new CornerRadius(5)};
        var open=Btn(Row(Icon("open",21,Ink),Margin(T("打开视频",15,Ink,true),10,0,19),shortcut),"选择本地视频",Pick,208,51,"#F5F9FF",16,"#D8F7FF");
        open.Effect=Shadow(32,8,.35);center.Children.Add(Margin(open,0,36));
        var drag=Margin(T("或将视频拖到这里",13,"#DBE3F8"),0,15);drag.HorizontalAlignment=HorizontalAlignment.Center;
        center.Children.Add(drag);home.Children.Add(center);
        var hot=Btn(Row(Icon("keyboard",17,Soft),Margin(T("快捷键",12,Soft),7)),"查看键盘操作   ?",delegate{Panel("keys");},94,32);
        hot.HorizontalAlignment=HorizontalAlignment.Right;hot.VerticalAlignment=VerticalAlignment.Bottom;home.Children.Add(Margin(hot,0,0,18,16));
        ui.Children.Add(home);InitWelcome(sky);
    }
    void BuildTop(){
        top.VerticalAlignment=VerticalAlignment.Top;top.Height=90;
        deck.RenderTransform=new TranslateTransform();top.RenderTransform=new TranslateTransform();
        top.Background=Gradient("#AD060919","#00060919",90);
        var back=I("home","返回首页",Home);
        var left=Row(back,Margin(Pic("mark.png",25),8,0,9),name,Margin(chip,12));
        movieTitle=left;left.HorizontalAlignment=HorizontalAlignment.Left;
        history=Btn(Row(Icon("history",18),Margin(T("历史记录",13),8)),"最近播放   Ctrl+H",delegate{Panel("history");},106,36,"#12FFFFFF",12);
        history.HorizontalAlignment=HorizontalAlignment.Left;
        var start=new Grid();start.Children.Add(left);start.Children.Add(history);left.Visibility=Visibility.Collapsed;
        pin=I("pin","窗口置顶",delegate{Topmost=!Topmost;pin.Content=Icon("pin",18,Topmost?Accent:White);},18);
        maxButton=I("max","最大化 / 还原",Maximize,17);
        var end=Row(I("open","打开视频   Ctrl+O",Pick,19),pin,I("tune","播放设置",delegate{Panel("video");},19),
            Margin(new Border{Width=1,Height=16,Background=B("#35FFFFFF")},9,0,9),I("min","最小化",delegate{WindowState=WindowState.Minimized;},17),
            maxButton,Btn(Icon("close",18),"关闭",Close,40,36,"#00FFFFFF",9,"#DF384E"));
        var bar=Pair(start,end);bar.VerticalAlignment=VerticalAlignment.Top;top.Children.Add(Margin(bar,17,12,12));
        ui.Children.Add(top);
    }
    void BuildDeck(){
        deck.VerticalAlignment=VerticalAlignment.Bottom;deck.Height=154;deck.Visibility=Visibility.Collapsed;
        deck.Background=Gradient("#00060B1A","#97060B1A",90);
        tray=Glass(23);tray.MaxWidth=910;tray.Height=103;tray.VerticalAlignment=VerticalAlignment.Bottom;
        var stack=stackBox=new StackPanel{Margin=new Thickness(21,8,21,10)};
        seek=new Rail(0,1,0,Seek,true);

        stack.Children.Add(seek);
        sound=I("sound","静音   M",Mute);
        volume=new Rail(0,100,prefs.Volume,SetVolume){Width=75};
        var a=leftTools=Row(Row(sound,Margin(volume,3,0,10)),time,Margin(T("/",12,Muted),8,0,8),length);
        a.HorizontalAlignment=HorizontalAlignment.Left;
        play=Btn(Icon("play",25,Ink),"播放 / 暂停   空格",Toggle,48,48,"#F5FAFF",24,"#AFF1FF");
        var mid=transport=Row(I("back","后退 10 秒   ←",delegate{Skip(-10);},24),Margin(play,13,0,13),I("next","前进 10 秒   →",delegate{Skip(10);},24));
        mid.HorizontalAlignment=HorizontalAlignment.Center;
        speed=Btn(T("1×",14,White,true),"播放速度",delegate{Panel("speed");},58);
        fullButton=I("full","全屏   F",Fullscreen,21);
        var right=rightTools=Row(speed,I("subs","双字幕   S",delegate{Panel("subs");},22),
            I("pip","画中画   P",Mini),I("more","播放工具   右键",delegate{Panel("tools");}),fullButton);
        right.HorizontalAlignment=HorizontalAlignment.Right;
        controls=new Grid{Height=57};controls.Children.Add(a);controls.Children.Add(mid);controls.Children.Add(right);
        exitMini=I("exit","退出画中画   P",Mini);exitMini.HorizontalAlignment=HorizontalAlignment.Right;controls.Children.Add(exitMini);
        stack.Children.Add(controls);PinVolume();FrostTray(stack);deck.Children.Add(Margin(tray,21,0,21,21));ui.Children.Add(deck);InitPreview();
    }
    void BuildExtras(){
        notice=Glass(14);notice.Child=note;notice.Padding=new Thickness(19,11,19,11);
        notice.HorizontalAlignment=HorizontalAlignment.Center;notice.VerticalAlignment=VerticalAlignment.Center;notice.Visibility=Visibility.Collapsed;
        drawer=Glass(21);drawer.Width=340;drawer.HorizontalAlignment=HorizontalAlignment.Right;
        drawer.VerticalAlignment=VerticalAlignment.Center;drawer.Margin=new Thickness(16);drawer.Visibility=Visibility.Collapsed;
        drop=new Border{Background=B("#DD0B1125"),BorderBrush=B(Accent),BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(22),Margin=new Thickness(15),Visibility=Visibility.Collapsed,IsHitTestVisible=false};
        var txt=T("松开以载入视频或字幕",22,White,true);txt.HorizontalAlignment=HorizontalAlignment.Center;drop.Child=txt;
        ui.Children.Add(drawer);ui.Children.Add(notice);ui.Children.Add(drop);
    }
    void Layout(){
        DeckLayout();volume.Visibility=ActualWidth<858?Visibility.Collapsed:Visibility.Visible;
        name.MaxWidth=Math.Max(98,ActualWidth-550);
        drawer.MaxHeight=Math.Max(280,ActualHeight-52);
    }
    void Sync(){
        if(glass==null||!glass.IsLoaded||WindowState==WindowState.Minimized)return;
        Bounds r;GetWindowRect(H,out r);int d=full||expanded?0:(int)Math.Ceiling(6*PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11);
        SetWindowPos(new WindowInteropHelper(glass).Handle,IntPtr.Zero,r.L+d,r.T+d,r.R-r.L-2*d,r.B-r.T-2*d,0x14);
    }
    void Overlay(bool show){
        timer.Interval=TimeSpan.FromMilliseconds(show?150:480);
        home.Visibility=history.Visibility=show?Visibility.Collapsed:Visibility.Visible;
        deck.Visibility=movieTitle.Visibility=show?Visibility.Visible:Visibility.Collapsed;
        if(show){
            root.Children.Remove(ui);
            glass=new Window{Owner=this,ShowInTaskbar=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
                AllowsTransparency=true,Background=Brushes.Transparent,Content=ui,Left=Left,Top=Top,Width=Width,Height=Height,
                UseLayoutRounding=true,Title="Luma · 控制层"};
            Input(glass);glass.Loaded+=delegate{Sync();};
            glass.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs e){
                if(!quitting&&glass!=null){e.Cancel=true;Dispatcher.BeginInvoke(new Action(Close));}
            };
            glass.Show();Sync();
        }else if(glass!=null){
            var old=glass;glass=null;old.Content=null;old.Close();root.Children.Add(ui);Activate();
        }
        Wake();Layout();
    }
    void ResizeToScreen(bool entire){
        var s=WF.Screen.FromHandle(H);var b=entire?s.Bounds:s.WorkingArea;
        SetWindowPos(H,IntPtr.Zero,b.X,b.Y,b.Width,b.Height,0x14);Sync();
    }
    void BoundsTo(Rect r){Left=r.Left;Top=r.Top;Width=r.Width;Height=r.Height;Sync();}
    Rect Current(){return new Rect(Left,Top,ActualWidth,ActualHeight);}
    void Maximize(){
        if(full){Fullscreen();return;}
        expanded=!expanded;RoundCorners();
        if(expanded){normal=Current();ResizeToScreen(false);}else BoundsTo(normal);
        maxButton.Content=Icon(expanded?"restore":"max",17);
    }
    void Fullscreen(){
        if(mini)Mini();
        full=!full;RoundCorners();
        if(full){previous=Current();ResizeToScreen(true);}else BoundsTo(previous);
        fullButton.Content=Icon(full?"exit":"full",21);
        if(Playing){prefs.Fullscreen=full;dirty=true;}Wake();
    }
    void Wake(){
        motion=DateTime.Now;
        if(!hidden)return;
        hidden=false;seek.Set(pos);ui.Cursor=null;top.IsHitTestVisible=deck.IsHitTestVisible=true;
        Animate((TranslateTransform)deck.RenderTransform,TranslateTransform.YProperty,0,200);
        Animate((TranslateTransform)top.RenderTransform,TranslateTransform.YProperty,0,180);
        Fade(top,1,160);Fade(deck,1,160);PositionSubs();
    }
    void Tick(){
        FrameTick();if(quitting)return;
        var now=DateTime.Now;
        if(now>hideNote&&notice.Visibility==Visibility.Visible){Fade(notice,0,180);if(now>hideNote.AddMilliseconds(210))notice.Visibility=Visibility.Collapsed;}
        if(!hidden && Playing && loaded && (!paused||full||mini||!prefs.Styled) && panel=="" && (now-motion).TotalSeconds>2.45
           && !deck.IsMouseOver && !top.IsMouseOver && !seek.Dragging && !volume.Dragging){
            hidden=true;ui.Cursor=Cursors.None;top.IsHitTestVisible=deck.IsHitTestVisible=false;
            Animate((TranslateTransform)deck.RenderTransform,TranslateTransform.YProperty,12,220);
            Animate((TranslateTransform)top.RenderTransform,TranslateTransform.YProperty,-6,220);
            Fade(top,0,220);Fade(deck,0,220);PositionSubs();
        }
        if((dirty&&(now-changeAt).TotalSeconds>.55)||(loaded&&!paused&&(now-lastSave).TotalSeconds>5))Save();
    }
    void Toast(string s){
        note.Text=s;notice.Visibility=Visibility.Visible;hideNote=DateTime.Now.AddSeconds(1.35);Fade(notice,1,100);
    }
    static bool Interactive(DependencyObject d){
        while(d!=null){
            if(d is Caption || d is Button || d is Rail || d is ScrollViewer)return true;
            d=VisualTreeHelper.GetParent(d);
        }
        return false;
    }
    void Input(Window w){
        w.AllowDrop=true;
        w.PreviewDragOver+=delegate(object o,DragEventArgs e){
            bool ok=e.Data.GetDataPresent(DataFormats.FileDrop);e.Effects=ok?DragDropEffects.Copy:DragDropEffects.None;
            drop.Visibility=ok?Visibility.Visible:Visibility.Collapsed;e.Handled=true;
        };
        w.DragLeave+=delegate{drop.Visibility=Visibility.Collapsed;};
        w.Drop+=delegate(object o,DragEventArgs e){
            drop.Visibility=Visibility.Collapsed;
            var files=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(files!=null&&files.Length>0)Open(files[0]);
        };
        w.PreviewKeyDown+=KeyPress;
        w.Deactivated+=delegate{ReleaseKeys();};
        w.PreviewKeyUp+=delegate(object o,KeyEventArgs e){
            var k=e.Key==Key.System?e.SystemKey:e.Key;
            if(k==Key.Space&&spaceDown){ReleaseSpace(true);e.Handled=true;}
            if((k==Key.LeftAlt||k==Key.RightAlt)&&peek){peek=false;CaptionMode();e.Handled=true;}
        };
        w.PreviewMouseDown+=delegate(object o,MouseButtonEventArgs e){
            Wake();if(panel!=""&&!drawer.IsMouseOver){ClosePanel();e.Handled=true;return;}
            if(loaded&&e.ChangedButton==MouseButton.Middle){Fullscreen();e.Handled=true;return;}
            if(loaded&&(e.ChangedButton==MouseButton.XButton1||e.ChangedButton==MouseButton.XButton2)){Adjacent(e.ChangedButton==MouseButton.XButton1?-1:1);e.Handled=true;return;}
            if(e.ChangedButton==MouseButton.Right){Panel(loaded?"tools":"video");e.Handled=true;return;}
            if(e.ChangedButton!=MouseButton.Left||drawer.IsMouseOver||Interactive(e.OriginalSource as DependencyObject))return;
            if(e.ClickCount==2){
                click.Stop();press=null;
                if(Playing)Fullscreen();else Maximize();
            }else press=e.GetPosition(ui);
        };
        w.PreviewMouseMove+=delegate(object o,MouseEventArgs e){
            Wake();
            if(e.LeftButton==MouseButtonState.Released)press=null;
            if(press.HasValue&&(e.GetPosition(ui)-press.Value).Length>4&&!full&&!expanded){
                press=null;try{DragMove();if(glass!=null)glass.Activate();}catch(InvalidOperationException){}
            }
        };
        w.PreviewMouseLeftButtonUp+=delegate{
            if(press.HasValue&&Playing&&!top.IsMouseOver&&!deck.IsMouseOver){click.Stop();click.Start();}
            press=null;
        };
        w.PreviewMouseWheel+=delegate(object o,MouseWheelEventArgs e){
            if(panel==""&&Playing&&!captions.IsMouseOver){SetVolume(prefs.Volume+Math.Sign(e.Delta)*4);Toast("音量    "+prefs.Volume+"%");e.Handled=true;}
        };
    }
    void KeyPress(object o,KeyEventArgs e){
        Wake();bool ctrl=Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        if(loaded&&prefs.HideMain&&(e.SystemKey==Key.LeftAlt||e.SystemKey==Key.RightAlt||e.Key==Key.LeftAlt||e.Key==Key.RightAlt)){
            if(!peek){peek=true;CaptionMode();}e.Handled=true;return;
        }
        if(e.Key==Key.Escape){
            if(panel!="")ClosePanel();else if(mini)Mini();else if(full)Fullscreen();else if(Playing)Home();
        }else if(ctrl&&e.Key==Key.O)Pick();
        else if(ctrl&&e.Key==Key.H)Panel("history");
        else if(e.Key==Key.OemQuestion)Panel("keys");
        else if(!Playing)return;
        else switch(e.Key){
            case Key.Space:if(!e.IsRepeat&&loaded){spaceDown=true;hold.Start();}break;
            case Key.P:if(!e.IsRepeat)Mini();break;
            case Key.B:if(!e.IsRepeat)CycleLoop();break;
            case Key.L:Panel("lines");break;
            case Key.V:if(!e.IsRepeat)RepeatLine();break;
            case Key.C:if(ctrl){if(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))SaveFrame();else CopyLine(copy[0]+"\n"+copy[1]);}break;
            case Key.PageUp:case Key.PageDown:if(!e.IsRepeat)Adjacent(e.Key==Key.PageUp?-1:1);break;
            case Key.OemComma:Cmd("frame-back-step");break;
            case Key.OemPeriod:Cmd("frame-step");break;
            case Key.F:case Key.Enter:if(!e.IsRepeat)Fullscreen();break;
            case Key.M:Mute();break;
            case Key.Left:case Key.Right:int sign=e.Key==Key.Left?-1:1;
                if(ctrl)Cmd("sub-seek",sign);else Skip(sign*10);break;
            case Key.Up:case Key.Down:SetVolume(prefs.Volume+(e.Key==Key.Up?4:-4));Toast("音量    "+prefs.Volume+"%");break;
            case Key.S:Panel("subs");break;
            case Key.R:Cmd("sub-seek",0);Toast("重听本句");break;
            case Key.Tab:Swap();break;
            case Key.OemOpenBrackets:case Key.OemCloseBrackets:
                Speed(prefs.Speed+(e.Key==Key.OemOpenBrackets?-.25:.25));break;
            default:return;
        }
        e.Handled=true;
    }
    void Pick(){
        ClosePanel();
        var d=new Microsoft.Win32.OpenFileDialog{Title="打开视频",Filter="媒体文件|*.mp4;*.mkv;*.webm;*.mov;*.avi;*.m4v;*.wmv;*.ts;*.m2ts;*.flv;*.mpg;*.mpeg;*.vob;*.mp3;*.flac;*.wav;*.m4a|所有文件|*.*"};
        if(d.ShowDialog(glass??this)==true)Open(d.FileName);
    }
    void Open(string path){
        if(!File.Exists(path)){Toast("文件不存在或已移动");return;}
        path=System.IO.Path.GetFullPath(path);ClosePanel();
        if(new[]{".srt",".vtt",".ssa",".ass",".sup",".sub",".idx"}.Contains(System.IO.Path.GetExtension(path).ToLowerInvariant())){
            AddSub(path);return;
        }
        if(loaded)Save();
        click.Stop();ReleaseKeys();ClearLoop();StopWorker(true);ClearArt();paired=false;lines.Clear();
        lineStart=lineEnd=-1;copy[0]=copy[1]="";styled[0]=styled[1]=false;PaintText();
        Preview(-1,0);pending=path;loaded=false;fitPending=true;watch=null;tracks.Clear();pos=duration=0;sid=second="no";aid="auto";hw=source=target="–";chip.Text="";
        time.Text=length.Text="00:00";seek.Set(0);name.Text=System.IO.Path.GetFileNameWithoutExtension(path);
        Title=name.Text+"  ·  Luma";Wake();
        if(Playing){if(engine.Ready&&!connecting&&loadingPath==null)LoadPending();return;}
        if(video==null){
            video=new WF.Panel{BackColor=System.Drawing.Color.Black};
            host.Child=video;root.Children.Insert(0,host);
        }
        host.Visibility=Visibility.Visible;root.UpdateLayout();
        connecting=true;
        engine=new Engine(Dispatcher,Receive,delegate(string s){Home();Toast(s);});
        Overlay(true);
        try{
            engine.Start(video.Handle,delegate{
                int id=0;
                foreach(string p in new[]{"time-pos","duration","pause","track-list","sid","secondary-sid","aid","video-params","video-target-params","hwdec-current","eof-reached","sub-text","secondary-sub-text","sub-start","sub-end"})
                    Cmd("observe_property",++id,p);
                connecting=false;Apply();LoadPending();
            });
        }catch{Home();Toast("启动失败，请检查 engine/mpv.exe");}
    }
    void LoadPending(){
        loadingPath=pending;
        Set("pause",true);Set("aid","auto");Set("sid","auto");Set("secondary-sid","no");
        Cmd("loadfile",pending,"replace");
    }
    void Home(){
        if(!Playing)return;
        if(mini)Mini();ReleaseKeys();ClearArt();StopWorker(true);copy[0]=copy[1]="";PaintText();
        Preview(-1,0);ClosePanel();Save();if(full)Fullscreen();loaded=false;watch=null;
        loadingPath=null;connecting=false;autoStarting=false;
        engine.Dispose();engine=null;host.Visibility=Visibility.Collapsed;
        Overlay(false);Title="Luma";file=pending="";prefs.LastFile="";Save();ShowRecent();
    }
    void Cmd(params object[] command){if(engine!=null)engine.Command(command);}
    void Set(string key,object v){Cmd("set_property",key,v);}
    void Apply(){
        SetVolume(prefs.Volume,false);Set("mute",prefs.Muted);SoundIcon();Speed(prefs.Speed,false);
        ColorMode();SubStyle();
    }
    void ColorMode(){
        int h=prefs.HdrMode;
        Set("target-colorspace-hint",h==1?"yes":h==2?"no":"auto");
        Set("target-prim",h==2?"bt.709":h==1?"bt.2020":"auto");
        Set("target-trc",h==2?"bt.1886":h==1?"pq":"auto");
        Set("brightness",prefs.Brightness);Changed();
    }
    // Custom text is drawn by WPF only. Native tracks must never inherit the WPF palette.
    void SubStyle(){
        CaptionMode();Changed();
    }
    void PositionSubs(){
        PaintText();
    }
    void Changed(){dirty=true;changeAt=DateTime.Now;}
    void Save(){
        if(loaded&&watch!=null){watch.Position=pos;watch.Duration=duration;watch.Main=sid;watch.Second=second;watch.Audio=aid;watch.Rate=prefs.Speed;}
        lastSave=DateTime.Now;dirty=false;
        prefs.Persist(quitting,delegate{if(!quitting)Dispatcher.BeginInvoke(new Action(delegate{if(!saveError){Toast("无法保存进度，请放在可写目录");saveError=true;}}));});
    }
    void Toggle(){
        if(!loaded)return;
        if(paused&&duration>0&&pos>=duration-.22)Seek(0);
        Set("pause",!paused);Wake();
    }
    void Skip(int s){Seek(pos+s);Toast((s>0?"+":"−")+" 10 秒");}
    void Seek(double v){if(loaded){watch.Finished=false;sampleDue=DateTime.MinValue;Cmd("seek",Math.Max(0,Math.Min(duration,v)),"absolute+exact");}}
    void Mute(){prefs.Muted=!prefs.Muted;Set("mute",prefs.Muted);SoundIcon();Changed();}
    void SoundIcon(){sound.Content=Icon(prefs.Muted||prefs.Volume==0?"mute":"sound");}
    void SetVolume(double v){SetVolume(v,true);}
    void SetVolume(double v,bool unmute){
        prefs.Volume=Math.Max(0,Math.Min(100,Math.Round(v)));volume.Set(prefs.Volume);Set("volume",prefs.Volume);
        if(unmute&&prefs.Muted)Mute();SoundIcon();Changed();
    }
    void Speed(double v,bool toast=true){
        prefs.Speed=Math.Max(.25,Math.Min(3,v));Set("speed",prefs.Speed);
        var label=prefs.Speed.ToString("0.##")+"×";speed.Content=T(label,14,White,true);if(toast)Toast(label);Changed();
    }
    static string Clock(double t){
        int n=(int)Math.Max(0,t);
        return (n>=3600?(n/3600)+":":"")+(n/60%60).ToString("00")+":"+(n%60).ToString("00");
    }
    static string Get(Map d,string k){return d!=null&&d.ContainsKey(k)?Convert.ToString(d[k]):"";}
    void Receive(Map e){
        string ev=Get(e,"event");
        if(ev=="client-message"){FrameMessage(Message(e));return;}
        if(panel=="lines"&&Get(e,"request_id")==transcriptRequest.ToString()){
            if(e.ContainsKey("data")&&e["data"] is IEnumerable)foreach(object line in (IEnumerable)e["data"]){
                var item=line as Map;if(item!=null&&item.ContainsKey("start")&&item.ContainsKey("text"))lines.Add(item);
            }
            RenderLines();return;
        }
        if((ev=="file-loaded"||ev=="end-file"&&Get(e,"reason")=="error")&&loadingPath!=null){
            bool more=loadingPath!=pending;loadingPath=null;
            if(more){tracks.Clear();copy[0]=copy[1]="";LoadPending();return;}
        }
        if(ev=="end-file"&&Get(e,"reason")=="error"){Home();Toast("无法播放该文件，请检查视频格式");return;}
        if(ev=="file-loaded"){
            file=pending;bool resume=prefs.Tracks.TryGetValue(file,out watch);
            if(!resume){watch=new Watch();prefs.Tracks[file]=watch;}
            prefs.LastFile=file;watch.Seen=DateTime.UtcNow.Ticks;paired=resume;
            if(watch.Finished){watch.Position=0;watch.Finished=false;resume=false;}
            if(watch.Rate>0)Speed(watch.Rate,false);
            Set("sub-delay",watch.Delay);Set("secondary-sub-delay",watch.Delay2);
            if(watch.External!=null)foreach(var sub in watch.External)if(File.Exists(sub))Cmd("sub-add",sub,"auto");
            if(paired){
                sid=watch.Main;second=watch.Second;aid=watch.Audio;
                Set("sid",sid);Set("secondary-sid",second);Set("aid",aid);
                pos=watch.Position;time.Text=Clock(pos);
                if(pos>0)Cmd("seek",pos,"absolute+exact");
            }
            loaded=true;SuggestPair();CaptionMode();Set("pause",resume&&!autoStarting);autoStarting=false;
            if(prefs.Fullscreen&&!full)Fullscreen();
            if(resume&&pos>0)Toast("继续观看    "+Clock(pos));
            Wake();Changed();return;
        }
        if(ev!="property-change")return;
        string prop=Get(e,"name");
        if(prop=="sub-text"||prop=="secondary-sub-text"){copy[prop=="sub-text"?0:1]=Get(e,"data");PaintText();return;}
        if(prop=="sub-start"||prop=="sub-end"){
            double n=e.ContainsKey("data")&&e["data"]!=null?Convert.ToDouble(e["data"]):-1;
            if(prop=="sub-start")lineStart=n;else lineEnd=n;return;
        }
        if(!e.ContainsKey("data")||e["data"]==null)return;
        var d=e["data"];var m=d as Map;string key=Get(e,"name");
        string value=d is bool?((bool)d?"yes":"no"):d.ToString();
        switch(key){
            case "pause":
                paused=(bool)d;PlayGlyph();
                if(paused&&loaded){Wake();Changed();}break;
            case "duration":duration=Convert.ToDouble(d);length.Text=Clock(duration);seek.Max=Math.Max(1,duration);break;
            case "time-pos":
                double nextPos=Convert.ToDouble(d);if((int)pos!=(int)nextPos||nextPos==0)time.Text=Clock(nextPos);
                pos=nextPos;if(!seek.Dragging&&!hidden&&Math.Abs(seek.Value-pos)>.045)seek.Set(pos);
                if(loaded&&pos<duration-.5)watch.Finished=false;break;
            case "eof-reached":if(value=="yes"&&loaded&&duration>0&&!watch.Finished){pos=duration;watch.Finished=true;Wake();Changed();if(prefs.Next)Adjacent(1,true);}break;
            case "track-list":
                tracks.Clear();foreach(object track in (IEnumerable)d)if(track is Map)tracks.Add((Map)track);SuggestPair();CaptionMode();
                break;
            case "sid":sid=value;CaptionMode();break;
            case "secondary-sid":second=value;CaptionMode();break;
            case "aid":aid=value;break;
            case "video-params":
                FitVideo(m);source=Get(m,"primaries")+"  /  "+Get(m,"gamma");chip.Text=Get(m,"w")+" × "+Get(m,"h");break;
            case "video-target-params":target=Get(m,"primaries")+"  /  "+Get(m,"gamma");break;
            case "hwdec-current":hw=value=="no"?"软件解码":value;break;
        }
    }
}
