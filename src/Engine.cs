// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Diagnostics;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Windows.Threading;
using Map=System.Collections.Generic.Dictionary<string,object>;

public class Watch {
    public string Main="auto", Second="no", Audio="auto";
    public double Position,Duration,Rate,Delay,Delay2;
    public bool Finished;
    public long Seen;
    public List<string> External=new List<string>();
}
public class Settings {
    public string LastFile="",Font="Microsoft YaHei UI",Color="#FFFFFF";
    public int HdrMode=0,Brightness=0,MainSize=38,SecondSize=32,MainPosition=96,SecondPosition=4;
    public bool Muted,Fullscreen,Reopen=true,Previews=true,Fit=true;
    public double Volume=65, Speed=1;
    public bool Ambient=true,Dynamic=true,Next=false,AutoPair=true,Styled=true,HideMain=false,HomeCover=true;
    public string Font2="Segoe UI",Color2="#F2F6FF";
    public int Outline=2,Outline2=2;
    public bool Backing=false;
    public Dictionary<string,Watch> Tracks=new Dictionary<string,Watch>(StringComparer.OrdinalIgnoreCase);
    public static string FilePath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"luma-settings.json");
    public static Settings Read(){
        try{
            var s=new JavaScriptSerializer{MaxJsonLength=32000000}.Deserialize<Settings>(File.ReadAllText(FilePath));
            s.Tracks=new Dictionary<string,Watch>(s.Tracks,StringComparer.OrdinalIgnoreCase);
            s.HdrMode=Math.Min(2,Math.Max(0,s.HdrMode));
            if(!System.Text.RegularExpressions.Regex.IsMatch(s.Color??"","^#[a-fA-F0-9]{6}$"))s.Color="#FFFFFF";
            if(!System.Text.RegularExpressions.Regex.IsMatch(s.Color2??"","^#[a-fA-F0-9]{6}$"))s.Color2="#F2F6FF";
            foreach(Watch w in s.Tracks.Values)if(w.External==null)w.External=new List<string>();
            return s;
        }catch{return new Settings();}
    }
    // Snapshot on the UI thread, serialize and replace atomically in sequence off-thread.
    static readonly object disk=new object();
    static int revision;
    public void Persist(bool final,Action failed){
        var copy=(Settings)MemberwiseClone();
        copy.Tracks=new Dictionary<string,Watch>(StringComparer.OrdinalIgnoreCase);
        foreach(var kv in Tracks){
            var v=kv.Value;
            copy.Tracks[kv.Key]=new Watch{Main=v.Main,Second=v.Second,Audio=v.Audio,Position=v.Position,Duration=v.Duration,
                Rate=v.Rate,Delay=v.Delay,Delay2=v.Delay2,Seen=v.Seen,Finished=v.Finished,External=new List<string>(v.External)};
        }
        int id=Interlocked.Increment(ref revision);
        WaitCallback write=delegate{
            lock(disk){if(id==revision&&!copy.Save())failed();}
        };
        if(final)write(null);else ThreadPool.QueueUserWorkItem(write);
    }
    bool Save(){
        string tmp=FilePath+"."+Process.GetCurrentProcess().Id+".tmp";
        try{
            File.WriteAllText(tmp,new JavaScriptSerializer{MaxJsonLength=32000000}.Serialize(this));
            if(File.Exists(FilePath))File.Replace(tmp,FilePath,null);else File.Move(tmp,FilePath);
            return true;
        }catch{return false;}
    }
}

sealed class Engine : IDisposable {
    readonly Dispatcher dispatcher;
    readonly JavaScriptSerializer encode=new JavaScriptSerializer();
    readonly Action<Map> receive;
    readonly Action<string> error;
    readonly string name="LumaWpf"+Guid.NewGuid().ToString("N");
    readonly Process process=new Process();
    NamedPipeClientStream pipe;
    StreamWriter writer;
    volatile bool done;
    public bool Ready { get {return !done && writer!=null;} }
    public Engine(Dispatcher ui,Action<Map> onEvent,Action<string> onError){
        dispatcher=ui; receive=onEvent; error=onError;
    }
    void OnUI(Action a){
        if(!done && !dispatcher.HasShutdownStarted)dispatcher.BeginInvoke(new Action(delegate{if(!done)a();}));
    }
    public void Start(IntPtr handle,Action connected,bool worker=false){
        string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"engine\mpv.exe");
        string options="--no-config --idle=yes --keep-open=yes --pause=yes --osc=no --osd-level=0 --input-default-bindings=no "+
          "--input-vo-keyboard=no --input-cursor=no --window-dragging=no --vo=gpu-next --gpu-api=d3d11 --gpu-context=d3d11 "+
          "--hwdec=auto-safe --target-colorspace-hint=auto --tone-mapping=bt.2390 --hdr-compute-peak=yes --dither-depth=auto "+
          "--sub-ass-override=no --secondary-sub-ass-override=no --sub-auto=fuzzy --slang=zh-Hans,zh,chi,eng --alang=zh,eng,jpn --no-terminal --wid="+handle.ToInt64()+" --input-ipc-server="+name;
        if(worker)options="--no-config --idle=yes --keep-open=yes --pause --no-audio --no-sub --no-terminal --no-osc --vo=null --hwdec=no --vd-lavc-threads=2 --vf=scale=320:-2 --input-ipc-server="+name;
        options+=" --script=\""+Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"engine\frames.lua")+"\"";
        process.StartInfo=new ProcessStartInfo(path,options){UseShellExecute=false,CreateNoWindow=true};
        process.Start();
        if(worker)try{process.PriorityClass=ProcessPriorityClass.BelowNormal;}catch{}
        var thread=new Thread(new ThreadStart(delegate{
            try{
                var json=new JavaScriptSerializer{MaxJsonLength=16000000};
                pipe=new NamedPipeClientStream(".",name,PipeDirection.InOut,PipeOptions.Asynchronous);
                for(int n=0;!done;n++){
                    if(process.HasExited || n>=60)throw new IOException();
                    try{pipe.Connect(200);break;}catch(TimeoutException){}
                }
                if(done)return;
                writer=new StreamWriter(pipe,new UTF8Encoding(false)){AutoFlush=true,NewLine="\n"};
                OnUI(delegate{Command("enable_event","client-message");connected();});
                using(var reader=new StreamReader(pipe,Encoding.UTF8)){
                    string line;
                    while(!done && (line=reader.ReadLine())!=null){
                        var e=json.Deserialize<Map>(line);
                        if(e.ContainsKey("event")||e.ContainsKey("request_id")&&Convert.ToInt64(e["request_id"])!=0) OnUI(delegate{receive(e);});
                    }
                }
            }catch(Exception){}
            OnUI(delegate{error("播放内核连接中断，请重新打开视频");});
        })){IsBackground=true,Name="Luma mpv IPC"};
        thread.Start();
    }
    public void Command(params object[] command){Request(0,command);}
    public void Request(int request,params object[] command){
        if(!Ready)return;
        try{
            writer.WriteLine(encode.Serialize(new {command=command,request_id=request}));
        }catch{OnUI(delegate{error("无法连接播放内核");});}
    }
    public void Dispose(){
        if(done)return;
        Command("quit"); done=true;
        try{if(pipe!=null)pipe.Close();}catch{}
        // A short-lived foreground reaper also covers exit while the pipe is still connecting.
        new Thread(new ThreadStart(delegate{
            try{if(!process.WaitForExit(1200))process.Kill();}catch{}
            process.Dispose();
        })){Name="Luma mpv shutdown"}.Start();
    }
}
