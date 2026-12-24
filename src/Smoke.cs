#if TEST
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
partial class Player {
    void Shot(string filename){
        ui.UpdateLayout();
        var bmp=new RenderTargetBitmap((int)ui.ActualWidth,(int)ui.ActualHeight,96,96,PixelFormats.Pbgra32);
        bmp.Render(ui);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var f=File.Create(filename+".png"))png.Save(f);
    }
    async Task Frame(string tag){
        string path=System.IO.Path.GetFullPath(tag+DateTime.UtcNow.Ticks+"-mpv.png");
        Cmd("screenshot-to-file",path,"window");
        for(int i=0;i<30&&!File.Exists(path);i++)await Task.Delay(80);
        for(int i=0;i<60;i++){
            await Task.Delay(90);
            try{using(var input=File.OpenRead(path)){if(input.Length>1000)break;}}catch(IOException){}
        }
        if(!File.Exists(path)){Console.WriteLine("No mpv screenshot");return;}
        var frame=new BitmapImage();
        using(var stream=File.OpenRead(path)){
            frame.BeginInit();frame.CacheOption=BitmapCacheOption.OnLoad;frame.StreamSource=stream;frame.EndInit();frame.Freeze();
        }
        var scale=PresentationSource.FromVisual(ui).CompositionTarget.TransformToDevice.M11;
        Console.WriteLine("video={0}x{1} ui={2}x{3} scale={4}",frame.PixelWidth,frame.PixelHeight,ui.ActualWidth,ui.ActualHeight,scale);
        var layer=new RenderTargetBitmap((int)ui.ActualWidth,(int)ui.ActualHeight,96,96,PixelFormats.Pbgra32);
        layer.Render(ui);
        var render=new DrawingVisual();
        using(var dc=render.RenderOpen()){
            dc.DrawImage(frame,new Rect(0,0,ActualWidth,ActualHeight));
            dc.DrawImage(layer,new Rect((ActualWidth-ui.ActualWidth)/2,(ActualHeight-ui.ActualHeight)/2,ui.ActualWidth,ui.ActualHeight));
        }
        var bmp=new RenderTargetBitmap((int)ActualWidth,(int)ActualHeight,96,96,PixelFormats.Pbgra32);
        bmp.Render(render);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var f=File.Create(tag+".png"))png.Save(f);
    }
    // Test input: a black 720p video with white Chinese and yellow English on
    // one ASS track, plus a plain white SRT track. Use a separate working directory.
    async Task StyleTest(string sample){
        prefs.Styled=false;prefs.AutoPair=false;prefs.Color="#FFE58B";prefs.MainSize=76;
        prefs.MainPosition=30;prefs.Reopen=false;prefs.Tracks.Clear();
        Open(sample);
        for(int i=0;i<60&&!loaded;i++)await Task.Delay(150);
        if(!loaded)throw new Exception("Test video did not load");
        Set("pause",true);Seek(4);Select("main","1");Select("second","no");
        await Task.Delay(500);await Frame("native");
        prefs.Styled=true;SubStyle();await Task.Delay(340);
        if(!styled[0]||!cues[0].IsVisible)throw new Exception("Custom caption missing");
        await Frame("custom");
        prefs.Styled=false;SubStyle();ClosePanel();await Task.Delay(500);ShowPanel("subs");
        await Task.Delay(300);await Frame("restored");
        if(styled[0]||cues[0].IsVisible||prefs.Color!="#FFE58B")throw new Exception("Color preference or visibility changed");
        Select("main","2");await Task.Delay(510);await Frame("plain");
        Console.WriteLine("Style toggles OK");
    }
    async void Smoke(string[] args){
        try{
            if(args.Length==2&&args[0]=="--styles"){await StyleTest(args[1]);return;}
            await Task.Delay(640);
            var me=System.Diagnostics.Process.GetCurrentProcess();var cpu=me.TotalProcessorTime;
            await Task.Delay(1500);me.Refresh();Console.WriteLine("Idle working set {0:F1} MiB, CPU {1:F2}% at {2} threads",me.WorkingSet64/1048576d,(me.TotalProcessorTime-cpu).TotalMilliseconds/15/Environment.ProcessorCount,Environment.ProcessorCount);
            Console.WriteLine("Idle private MiB "+me.PrivateMemorySize64/1048576d);Shot("home");
            Open(args[0]);
            for(int i=0;i<60&&!loaded;i++)await Task.Delay(200);
            if(!loaded)throw new Exception("Could not load. "+note.Text);
            await Task.Delay(1050);
            Console.WriteLine("duration={0}, pos={1}, src={2}, out={3}, tracks={4}, selected={5} {6}, paused={7}",duration,pos,source,target,tracks.Count,sid,second,paused);
            if(!paused)Toggle();
            if(sid!="1"||second!="2"||!styled[0]||!styled[1]||copy[0]==""||copy[1]=="")throw new Exception("caption mode");
            Console.WriteLine("text mode dual OK, palette="+(frost.Background!=null));
            Select("main","1");Select("second","2");Seek(5);
            await Task.Delay(1000);Shot("subs");await Frame("subscreen");ClosePanel();await Task.Delay(380);Shot("controls");await Frame("playing");
            Console.WriteLine("seek={0}, selected={1} {2}, label={3}, paused={4}",pos,sid,second,Label(second),paused);
            Preview(5,seek.ActualWidth/4);await Task.Delay(1500);
            Console.WriteLine("preview="+thumbnail.Visibility+" window="+ActualWidth+" x "+ActualHeight);
            if(thumbnail.Visibility!=Visibility.Visible)throw new Exception("preview failed");
            Shot("hover");Preview(-1,0);
            var activeWorker=worker;Preview(9,390);await Task.Delay(1000);
            if(worker!=activeWorker||!frames.ContainsKey(9)||!frames.ContainsKey(5))throw new Exception("thumbnail reuse");
            Preview(-1,0);Preview(5,220);await Task.Delay(350);Console.WriteLine("cache="+frames.Count+" hit="+thumbnail.Visibility);Preview(-1,0);
            ShowPanel("lines");await Task.Delay(450);Shot("lines");await Frame("study");Console.WriteLine("lines "+lines.Count+" start="+lineStart+" end="+lineEnd);
            if(lines.Count==0)throw new Exception("transcript");
            ClosePanel();Mini();await Task.Delay(500);await Frame("mini");
            if(ActualWidth>500||!Topmost)throw new Exception("mini");Mini();await Task.Delay(240);
            ShowPanel("tools");await Task.Delay(340);Shot("tools");ShowPanel("more");await Task.Delay(240);Shot("more");ClosePanel();
            Sleep(15);Sleep(0);
            if(sleepAt.HasValue)throw new Exception("sleep cancel");
            RepeatLine();await Task.Delay(600);
            if(loopB<=loopA||paused)throw new Exception("repeat");
            ClearLoop();Set("pause",true);Seek(5);await Task.Delay(450);
            if(loopA>=0||!paused)throw new Exception("cancel repeat");
            prefs.HideMain=true;CaptionMode();if(cues[0].IsVisible)throw new Exception("hide");
            peek=true;CaptionMode();if(!cues[0].IsVisible)throw new Exception("peek");peek=false;prefs.HideMain=false;CaptionMode();
            Console.WriteLine("PiP, sleep, repeat, peek OK");
            ShowPanel("video");await Task.Delay(380);Shot("video");
            ClosePanel();Fullscreen();await Task.Delay(400);Console.WriteLine("full {0} x {1}, glass {2} x {3}",ActualWidth,ActualHeight,glass.ActualWidth,glass.ActualHeight);
            Fullscreen();Save();Home();await Task.Delay(1350);Shot("welcome");ShowPanel("history");await Task.Delay(380);Shot("history");
            Open(args[0]);await Task.Delay(2200);
            Console.WriteLine("resume={0}, selected={1} {2}, paused={3}",pos,sid,second,paused);
            if(!loaded||!paused||Math.Abs(pos-5)>.3||sid!="1"||second!="2")throw new Exception("resume failed");
            Swap();await Task.Delay(500);if(sid!="2"||second!="1")throw new Exception("swap failed");Swap();
            prefs.HdrMode=2;ColorMode();await Task.Delay(440);Console.WriteLine("SDR output "+target);
            prefs.HdrMode=0;ColorMode();Width=665;Height=428;await Task.Delay(420);Shot("small");
            ShowPanel("subs");await Task.Delay(300);Shot("smallsubs");ClosePanel();
            if(args.Length>1){
                AddSub(args[1]);await Task.Delay(800);Console.WriteLine("external sub "+sid+" count "+tracks.Count);
                if(tracks.Count<4)throw new Exception("external failed");
            }
            if(args.Length>2){
                Width=980;Height=590;Open(args[2]);await Task.Delay(1500);
                Console.WriteLine("HDR test: {0} -> {1}, audio {2}, hw {3}, time {4}",source,target,aid,hw,pos);
                if(!loaded||!source.Contains("2020")||aid=="no")throw new Exception("HDR test failed");
                prefs.HdrMode=2;ColorMode();await Task.Delay(700);Console.WriteLine("SDR mapping: "+target);
                prefs.HdrMode=0;ColorMode();Open(args[0]);await Task.Delay(1300);
                Console.WriteLine("reopened external: {0} {1} {2}",sid,second,pos);
                if(sid!="3"||second!="2")throw new Exception("external restore failed");
            }
            if(args.Length>3){
                prefs.Next=true;Open(args[3]);await Task.Delay(1200);
                Seek(duration-.6);Set("pause",false);await Task.Delay(2300);
                Console.WriteLine("next "+Path.GetFileName(file)+" pause="+paused);
                if(!file.EndsWith("Episode 10.mkv")||paused)throw new Exception("next");
                Speed(1.25,false);spaceDown=true;hold.Start();await Task.Delay(580);
                if(!boost)throw new Exception("hold");ReleaseSpace(true);
                if(boost||prefs.Speed!=1.25)throw new Exception("release");
                watch.Delay=.4;watch.Delay2=-.2;Save();
                Open(args[0]);await Task.Delay(620);Open(Path.Combine(Path.GetDirectoryName(args[3]),"Episode 10.mkv"));await Task.Delay(950);
                if(watch.Delay!=.4||watch.Delay2!=-.2||prefs.Speed!=1.25)throw new Exception("per-file settings");
                Console.WriteLine("auto-next, boost, per-file settings OK");
                Open(args[2]);Open(args[0]);await Task.Delay(1800);
                if(!loaded||file!=args[0]||Math.Abs(pos-5)>.4||second!="2")throw new Exception("rapid switching");
                Console.WriteLine("rapid switching OK");
            }
            Console.WriteLine("PASS");
        }catch(Exception e){Environment.ExitCode=1;Console.WriteLine("FAIL "+e);}
        finally{Close();}
    }
}
#endif
