// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Player {
    StackPanel list;
    int historyPage;
    TextBlock preview;
    void ClosePanel(){
        bool wasOpen=panel!="";
        panel="";drawer.Visibility=Visibility.Collapsed;Wake();
        if(wasOpen){top.IsHitTestVisible=deck.IsHitTestVisible=true;Fade(top,1,170);Fade(deck,1,170);PositionSubs();}
    }
    void Section(string title){list.Children.Add(Margin(T(title,12,Muted,true),2,17,0,8));}
    void Line(string title,string v){
        list.Children.Add(Margin(Pair(T(title,13,Soft),T(v,13,White,true)),3,6,3,6));
    }
    void Choice(string name,string value,Action action,bool selected=false,string icon=null){
        var t=T(name,13,selected?Accent:White,true);t.MaxWidth=value==""?239:160;
        var left=Row();if(icon!=null)left.Children.Add(Margin(Icon(icon,17,selected?Accent:Soft),0,0,10));left.Children.Add(t);
        var right=Row();if(value!=""){var v=T(value,12,Soft);v.MaxWidth=125;right.Children.Add(v);}
        if(selected||value!="")right.Children.Add(Margin(Icon(selected?"check":"right",15,selected?Accent:Muted),6));
        var row=Pair(left,right);row.Width=268;
        list.Children.Add(Margin(Btn(row,"",action,294,39,selected?"#2240CFEE":"#0EFFFFFF",10),0,1,0,2));
    }
    void Range(string text,int min,int max,int current,Action<int> update,string suffix=""){
        var display=T(current+suffix,12,Accent,true);
        list.Children.Add(Margin(Pair(T(text,13,Soft),display),3,9,3,1));
        var rail=new Rail(min,max,current,delegate(double v){
            int n=(int)Math.Round(v);display.Text=n+suffix;update(n);if(preview!=null&&text.Contains("字号"))preview.FontSize=Math.Min(30,Math.Max(12,n*.48));
        });
        list.Children.Add(Margin(rail,5,0,5));
    }
    void Panel(string id){if(panel==id)ClosePanel();else ShowPanel(id);}
    void ShowPanel(string id){
        bool first=panel=="";
        if(mini)Mini();
        panel=id;Preview(-1,0);Wake();
        if(first){
            top.IsHitTestVisible=deck.IsHitTestVisible=false;
            Fade(top,0,120);Fade(deck,0,120);PositionSubs();
        }
        var body=new DockPanel{Margin=new Thickness(19,15,19,17)};
        string title="播放设置",parent="";
        switch(id){
            case "tools":title="播放工具";break;
            case "lines":title="学习模式";break;
            case "sleep":title="定时退出";parent="tools";break;
            case "more":title="外观与偏好";parent="video";break;
            case "history":title="历史记录";break;
            case "keys":title="快捷键";break;
            case "speed":title="播放速度";break;
            case "subs":title="双字幕";break;
            case "main":title="主字幕";parent="subs";break;
            case "second":title="副字幕";parent="subs";break;
            case "audio":title="音轨";parent="video";break;
            case "font":title="字幕字体";parent="subs";break;
            case "hdr":title="HDR 输出";parent="video";break;
        }
        var heading=Row();
        if(parent!="")heading.Children.Add(I("home","返回",delegate{ShowPanel(parent);},18));
        heading.Children.Add(Margin(T(title,18,White,true),4));
        var header=Margin(Pair(heading,I("close","关闭   Esc",ClosePanel,17)),0,0,0,8);
        DockPanel.SetDock(header,Dock.Top);body.Children.Add(header);
        list=new StackPanel();
        var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        // Keep the content full width. A narrow, proportional indicator marks overflow.
        var marker=new Border{Width=3,CornerRadius=new CornerRadius(1.5),Background=B("#687F92BA"),
            HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,
            IsHitTestVisible=false,Visibility=Visibility.Collapsed};
        var viewport=new Grid();viewport.Children.Add(scroll);viewport.Children.Add(marker);
        scroll.ScrollChanged+=delegate{
            double h=scroll.ViewportHeight;
            if(scroll.ScrollableHeight<1||h<1){marker.Visibility=Visibility.Collapsed;return;}
            marker.Visibility=Visibility.Visible;marker.Height=Math.Max(22,h*h/scroll.ExtentHeight);
            marker.Margin=new Thickness(0,(h-marker.Height)*scroll.VerticalOffset/scroll.ScrollableHeight,0,0);
        };
        body.Children.Add(viewport);drawer.Child=body;drawer.Visibility=Visibility.Visible;
        if(first){
            var tr=new TranslateTransform(18,0);drawer.RenderTransform=tr;
            Animate(tr,TranslateTransform.XProperty,0,200);drawer.Opacity=0;Fade(drawer,1,160);
        }
        string[] modes={"自动适配","HDR10 输出","SDR · BT.2390"};
        switch(id){
            case "video":
                Choice("HDR 模式",modes[prefs.HdrMode],delegate{ShowPanel("hdr");},false,"screen");
                Range("画面亮度",-50,50,prefs.Brightness,delegate(int n){prefs.Brightness=n;Set("brightness",n);Changed();});
                Choice("双字幕","设置",delegate{ShowPanel("subs");},false,"subs");
                if(loaded)Choice("音轨",Label(aid,"audio"),delegate{ShowPanel("audio");},false,"sound");
                Choice("外观与偏好","设置",delegate{ShowPanel("more");},false,"tune");
                if(loaded)Choice("播放工具","更多",delegate{ShowPanel("tools");},false,"more");
                Choice("历史记录","查看",delegate{ShowPanel("history");},false,"history");
                Choice("快捷键","?",delegate{ShowPanel("keys");},false,"keyboard");
                if(loaded){
                    Section("播放信息");Line("分辨率",chip.Text);Line("解码",hw);Line("片源",source);Line("输出",target);
                }
                break;
            case "lines":Transcript();break;
            case "tools":ToolsPanel();break;
            case "sleep":
                Choice("关闭定时","",delegate{Sleep(0);},!sleepAt.HasValue);
                foreach(int m in new[]{15,30,45,60,90,120}){int mins=m;Choice(mins+" 分钟后","",delegate{Sleep(mins);});}
                break;
            case "more":
                Section("外观");
                Switch("环境光与画面磨砂效果",prefs.Ambient,delegate(bool x){prefs.Ambient=x;ClearArt();});
                Switch("进度条跟随画面色调",prefs.Dynamic,delegate(bool x){prefs.Dynamic=x;ClearArt();});
                Switch("首页显示最近观看",prefs.HomeCover,delegate(bool x){prefs.HomeCover=x;ShowRecent();});
                Section("播放");
                Switch("启动时恢复上次视频",prefs.Reopen,delegate(bool x){prefs.Reopen=x;});
                Switch("按视频比例调整窗口",prefs.Fit,delegate(bool x){prefs.Fit=x;});
                Switch("悬停预览视频帧",prefs.Previews,delegate(bool x){prefs.Previews=x;if(!x)StopWorker(true);});
                Switch("自动播放下一个视频",prefs.Next,delegate(bool x){prefs.Next=x;});
                Switch("新视频自动配对中英字幕",prefs.AutoPair,delegate(bool x){prefs.AutoPair=x;});
                break;
            case "hdr":
                for(int i=0;i<3;i++){int j=i;Choice(modes[j],"",delegate{prefs.HdrMode=j;ColorMode();ShowPanel("video");},prefs.HdrMode==i);}
                var help=Margin(T("HDR10 输出需要支持 HDR 的显示器，并在 Windows 中开启 HDR。普通屏幕推荐自动适配或 SDR。",12,Soft),4,14,4,6);
                help.TextWrapping=TextWrapping.Wrap;help.LineHeight=21;list.Children.Add(help);break;
            case "history":
                var recent=prefs.Tracks.OrderByDescending(x=>x.Value.Seen).ToList();
                if(recent.Count>30){
                    historyPage=Math.Min(historyPage,(recent.Count-1)/30);
                    var nav=Row(Btn(Icon("home",16),"上一页",delegate{if(historyPage>0){historyPage--;ShowPanel("history");}},38,34),
                        T("  "+(historyPage+1)+" / "+((recent.Count+29)/30)+"    共 "+recent.Count+" 条  ",12,Soft),
                        Btn(Icon("right",16),"下一页",delegate{if((historyPage+1)*30<recent.Count){historyPage++;ShowPanel("history");}},38,34));
                    nav.HorizontalAlignment=HorizontalAlignment.Center;list.Children.Add(nav);
                }else historyPage=0;
                if(recent.Count==0)list.Children.Add(Margin(T("播放过的视频会出现在这里",13,Soft),4,15,0,24));
                foreach(var item in recent.Skip(historyPage*30).Take(30)){
                    string path=item.Key;var info=item.Value;
                    var text=T(System.IO.Path.GetFileNameWithoutExtension(path),14,White,true);
                    var rows=new StackPanel{Width=263};
                    rows.Children.Add(text);
                    rows.Children.Add(Margin(Pair(T(Clock(info.Position)+"   /   "+Clock(info.Duration),12,Soft),T(info.Finished?"重新播放":"继续播放",12,Accent)),0,4,0,7));
                    double frac=info.Duration>0?Math.Min(1,Math.Max(0,info.Position/info.Duration)):0;
                    rows.Children.Add(new Border{Background=B("#2CFFFFFF"),Height=2,Child=new Border{Width=263*frac,Background=Gradient(Accent,"#887EFF",0),HorizontalAlignment=HorizontalAlignment.Left}});
                    list.Children.Add(Margin(Btn(rows,path,delegate{Open(path);},294,75,"#0EFFFFFF",12),0,2,0,4));
                }
                if(recent.Count>0)Choice("清除历史记录","",delegate{
                    if(MessageBox.Show(glass??this,"清除保存的观看进度和字幕选择？当前视频在退出时会重新记录。","Luma",MessageBoxButton.OKCancel,MessageBoxImage.Question)==MessageBoxResult.OK){
                        prefs.Tracks.Clear();prefs.LastFile="";
                        if(loaded){prefs.Tracks[file]=watch;prefs.LastFile=file;}Save();StopWorker(true);ShowRecent();ShowPanel("history");
                    }
                });break;
            case "speed":
                foreach(double rate in new[]{.5,.75,1,1.25,1.5,1.75,2,2.5,3}){
                    double v=rate;Choice(v+"×","",delegate{Speed(v);ClosePanel();},v==prefs.Speed);
                }break;
            case "subs":SubtitlePanel();break;
            case "main":case "second":case "audio":
                string kind=id=="audio"?"audio":"sub";
                string active=id=="main"?sid:id=="second"?second:aid;
                Choice("关闭","",delegate{Select(id,"no");},active=="no");
                foreach(var item in tracks.Where(x=>Get(x,"type")==kind)){
                    string key=Get(item,"id");
                    Choice(Label(key,kind),"",delegate{Select(id,key);},key==active);
                }
                if(kind=="sub")Choice("载入外挂字幕","",PickSub,false,"plus");
                break;
            case "font":
                foreach(string font in new[]{"Microsoft YaHei UI","Microsoft YaHei","SimSun","SimHei","KaiTi","Segoe UI","Arial"}){
                    string f=font;Choice(f,"",delegate{if(editSecond)prefs.Font2=f;else prefs.Font=f;SubStyle();ShowPanel("subs");},(editSecond?prefs.Font2:prefs.Font)==f);
                }break;
            case "keys":
                Line("打开视频","Ctrl + O");Line("历史记录","Ctrl + H");Line("播放 / 暂停","空格");
                Line("快退 / 快进 10 秒","←    →");Line("音量","↑    ↓  /  滚轮");Line("静音","M");
                Line("全屏","F  /  Enter  /  双击");Line("播放速度","[    ]");Line("双字幕","S");
                Line("交换字幕","Tab");Line("跳到上句 / 下句","Ctrl + ←  /  →");Line("重听当前字幕","R");
                ExtraKeys();Line("退出面板 / 全屏 / 返回","Esc");break;
        }
    }
    string Label(string key,string kind="sub"){
        if(key=="no")return "关闭";
        var t=tracks.FirstOrDefault(x=>Get(x,"type")==kind&&Get(x,"id")==key);
        if(t==null)return "自动";
        string text=Get(t,"lang")+"  "+Get(t,"title");
        return key+"  "+(text.Trim()==""?Get(t,"codec"):text.Trim());
    }
    void Select(string slot,string value){
        if(slot=="audio"){aid=value;Set("aid",value);ShowPanel("video");}
        else{
            if(slot=="main"){if(value==second&&value!="no")second=sid;sid=value;}
            else{if(value==sid&&value!="no")sid=second;second=value;}
            SetTracks();ShowPanel("subs");
        }
        Changed();
    }
    void SetTracks(){
        paired=true;Set("secondary-sid","no");Set("sid",sid);Set("secondary-sid",second);CaptionMode();Changed();
    }
    void Swap(){
        if(!loaded)return;
        string tmp=sid;sid=second;second=tmp;SetTracks();
        if(panel=="subs")ShowPanel("subs");else Toast("已交换主副字幕");
    }
    void PickSub(){
        var d=new Microsoft.Win32.OpenFileDialog{Title="载入字幕",Filter="字幕文件|*.srt;*.ass;*.ssa;*.vtt;*.sub;*.sup;*.idx"};
        if(d.ShowDialog(glass??this)==true)AddSub(d.FileName);
    }
    void AddSub(string path){
        if(!loaded){Toast("请先打开视频");return;}
        var currentWatch=watch;
        if(!watch.External.Contains(path))watch.External.Add(path);
        string slot=panel=="second"||panel=="subs"&&editSecond?"secondary-sid":"sid";
        Cmd("sub-add",path,"auto");
        var wait=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(160)};
        int retries=12;
        wait.Tick+=delegate{
            if(watch!=currentWatch){wait.Stop();return;}
            Map found=tracks.LastOrDefault(x=>Get(x,"type")=="sub"&&String.Equals(Get(x,"external-filename").Replace('/','\\'),path,StringComparison.OrdinalIgnoreCase));
            if(found==null&&--retries>0)return;
            wait.Stop();
            if(found!=null){Select(slot=="sid"?"main":"second",Get(found,"id"));ClosePanel();Toast("已载入字幕");}
            else Toast("请检查字幕文件或从字幕列表中选择");
        };wait.Start();
    }
}
