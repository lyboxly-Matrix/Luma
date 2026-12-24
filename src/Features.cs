// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using WF=System.Windows.Forms;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Player {
    [DllImport("shlwapi.dll",CharSet=CharSet.Unicode)] static extern int StrCmpLogicalW(string a,string b);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int val,int len);
    bool mini,wasPinned,boost,spaceDown,peek,autoStarting;
    double loopA=-1,loopB=-1;
    Rect beforeMini;
    DateTime? sleepAt;
    readonly DispatcherTimer hold=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(360)};
    void InitFeatures(){
        hold.Tick+=delegate{
            hold.Stop();
            if(spaceDown&&loaded&&!paused){
                boost=true;Set("speed",Math.Max(2,prefs.Speed));Toast("临时加速   "+Math.Max(2,prefs.Speed)+"×");
            }
        };
        SourceInitialized+=delegate{RoundCorners();};
        DpiChanged+=delegate{Dispatcher.BeginInvoke(new Action(delegate{Sync();Layout();PositionSubs();}));};
    }
    void RoundCorners(){
        if(H==IntPtr.Zero)return;
        int v=(expanded||full)?1:2;
        try{DwmSetWindowAttribute(H,33,ref v,4);}catch{}
    }
    void ReleaseSpace(bool tap){
        if(!spaceDown)return;
        spaceDown=false;hold.Stop();
        if(boost){boost=false;Set("speed",prefs.Speed);if(tap)Toast("恢复   "+prefs.Speed+"×");}
        else if(tap)Toggle();
    }
    void ReleaseKeys(){
        ReleaseSpace(false);if(peek){peek=false;CaptionMode();}
    }
    void Mini(){
        if(!Playing)return;
        ClosePanel();Wake();
        if(!mini){
            if(full)Fullscreen();
            if(expanded)Maximize();
            beforeMini=Current();wasPinned=Topmost;mini=true;Topmost=true;
            MinWidth=320;MinHeight=180;
            double dpi=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
            var area=WF.Screen.FromHandle(H).WorkingArea;
            double w=Math.Min(440,area.Width/dpi*.48),h=w*9/16;
            BoundsTo(new Rect(area.Right/dpi-w-22,area.Bottom/dpi-h-22,w,h));
        }else{
            mini=false;MinWidth=660;MinHeight=420;Topmost=wasPinned;BoundsTo(beforeMini);
        }
        pin.Content=Icon("pin",18,Topmost?Accent:White);
        Layout();PositionSubs();Sync();
    }
    void Adjacent(int direction,bool automatic=false){
        if(!loaded)return;
        string original=file;
        System.Threading.ThreadPool.QueueUserWorkItem(delegate{
            string next=null;
            try{
                var extensions=new[]{".mp4",".mkv",".webm",".mov",".avi",".m4v",".wmv",".ts",".m2ts",".flv",".mpg",".mpeg",".vob"};
                var names=Directory.GetFiles(Path.GetDirectoryName(original)).Where(x=>extensions.Contains(Path.GetExtension(x).ToLowerInvariant())).ToArray();
                Array.Sort(names,StrCmpLogicalW);
                int i=Array.FindIndex(names,x=>String.Equals(x,original,StringComparison.OrdinalIgnoreCase));
                if(i>=0&&i+direction>=0&&i+direction<names.Length)next=names[i+direction];
            }catch{}
            Dispatcher.BeginInvoke(new Action(delegate{
                if(!loaded||file!=original||quitting||automatic&&!watch.Finished)return;
                if(next==null){Toast(direction>0?"已是最后一个视频":"已是第一个视频");return;}
                autoStarting=automatic;Open(next);
            }));
        });
    }
    void ClearLoop(){
        loopA=loopB=-1;Set("ab-loop-a","no");Set("ab-loop-b","no");
        seek.A=seek.Z=-1;seek.InvalidateVisual();
    }
    void Loop(double a,double b){
        if(a<0||b-a<.08){Toast("没有可循环的字幕");return;}
        loopA=seek.A=a;loopB=seek.Z=b;
        Set("ab-loop-a",a);Set("ab-loop-b",b);seek.InvalidateVisual();
        Seek(a);Set("pause",false);Toast("循环    "+Clock(a)+"  –  "+Clock(b));
    }
    void CycleLoop(){
        if(loopA<0){loopA=seek.A=pos;seek.InvalidateVisual();Toast("起点 A    "+Clock(pos));}
        else if(loopB<0&&pos>loopA+.1)Loop(loopA,pos);
        else{ClearLoop();Toast("已取消循环");}
    }
    void Sleep(int mins){
        sleepAt=mins>0?(DateTime?)DateTime.Now.AddMinutes(mins):null;
        ClosePanel();Toast(mins>0?mins+" 分钟后退出 Luma":"已取消定时退出");
    }
    void SaveFrame(){
        if(!loaded||chip.Text==""){Toast("当前没有视频画面");return;}
        string path=Path.Combine(Path.GetTempPath(),"Luma-"+Guid.NewGuid().ToString("N")+".png");
        Cmd("screenshot-to-file",path,"window");
        var wait=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};int tries=70;
        wait.Tick+=delegate{
            try{
                var img=new BitmapImage();
                using(var stream=File.OpenRead(path)){
                    img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;img.StreamSource=stream;img.EndInit();img.Freeze();
                }
                Clipboard.SetImage(img);Toast("视频画面已复制");wait.Stop();
            }catch{if(--tries<=0){wait.Stop();Toast("截图失败，请重试");}}
            if(!wait.IsEnabled)try{File.Delete(path);}catch{}
        };wait.Start();
    }
    void ToolsPanel(){
        Choice("画中画","P",delegate{Mini();},false,"pip");
        Choice("学习模式","L",delegate{ShowPanel("lines");},false,"subs");
        Choice("复制视频画面","Ctrl + Shift + C",delegate{ClosePanel();SaveFrame();},false,"shot");
        Choice(loopB>0?"取消区间循环":loopA>=0?"设为循环终点":"设为循环起点","B",delegate{ClosePanel();CycleLoop();},false,"repeat");
        Choice("上一个视频","Page Up",delegate{Adjacent(-1);},false,"previous");
        Choice("下一个视频","Page Down",delegate{Adjacent(1);},false,"forward");
        Switch("自动播放下一个视频",prefs.Next,delegate(bool x){prefs.Next=x;});
        Choice("定时退出",sleepAt.HasValue?sleepAt.Value.ToString("HH:mm"):"关闭",delegate{ShowPanel("sleep");},false,"history");
        Choice("画面与播放设置","",delegate{ShowPanel("video");},false,"tune");
        Choice("快捷键","?",delegate{ShowPanel("keys");},false,"keyboard");
    }
    void ExtraKeys(){
        Line("临时加速","按住空格");Line("画中画","P");Line("工具菜单","右键");Line("切换视频","PgUp / PgDn");
        Line("逐帧后退 / 前进",",    .");Line("区间循环 A / B / 关闭","B");Line("学习与字幕列表","L");
        Line("单句循环 / 取消","V");Line("复制当前字幕","Ctrl + C");Line("复制视频画面","Ctrl + Shift + C");
        Line("临时显示隐藏的主字幕","按住 Alt");Line("定位 / 缩放文字字幕","拖动 / 滚轮");
    }
}
