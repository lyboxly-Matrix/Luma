// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Linq;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;

partial class Player {
    sealed class Caption:FrameworkElement {
        Geometry letters;
        Brush ink;
        Pen stroke;
        bool pad;
        string signature;
        public void Update(string content,double size,string font,string color,int edge,bool backing,double limit){
            var k=String.Join("|",content,size,font,color,edge,backing,limit);
            if(k==signature)return;signature=k;
            var text=new FormattedText(content,System.Globalization.CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,
                new Typeface(new FontFamily(font+", Microsoft YaHei UI, Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal),
                size,Brushes.White,1.0);
            text.MaxTextWidth=limit;text.TextAlignment=TextAlignment.Center;
            text.MaxLineCount=5;text.Trimming=TextTrimming.CharacterEllipsis;
            letters=text.BuildGeometry(new Point(0,5));ink=B(color);pad=backing;
            Width=Math.Ceiling(text.Width)+24;Height=Math.Ceiling(text.Height)+12;
            var translate=new TranslateTransform((Width-limit)/2,0);
            letters.Transform=translate;letters.Freeze();
            stroke=edge>0?new Pen(B("#F0090910"),edge*size/16){LineJoin=PenLineJoin.Round}:null;
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc){
            var bounds=new Rect(0,0,ActualWidth,ActualHeight);
            dc.DrawRoundedRectangle(pad?B("#A6000000"):Brushes.Transparent,IsMouseOver?new Pen(B("#AF8FE6FF"),1):null,bounds,8,8);
            if(letters!=null){
                dc.PushTransform(new TranslateTransform(0,1.3));dc.DrawGeometry(B("#7F000000"),null,letters);dc.Pop();
                dc.DrawGeometry(null,stroke,letters);dc.DrawGeometry(ink,null,letters);
            }
        }
    }
    Canvas captions=new Canvas{ClipToBounds=true};
    Caption[] cues={new Caption(),new Caption()};
    string[] copy={"",""};
    double lineStart=-1,lineEnd=-1;
    bool[] styled={false,false};
    bool editSecond;
    bool paired;
    int page,transcriptRequest=2000;
    List<Map> lines=new List<Map>();
    void InitCaptions(){
        for(int i=0;i<2;i++){
            int index=i;
            var cue=cues[i];cue.Visibility=Visibility.Collapsed;cue.Cursor=Cursors.SizeNS;
            captions.Children.Add(cue);
            cue.MouseEnter+=delegate{cue.InvalidateVisual();};cue.MouseLeave+=delegate{cue.InvalidateVisual();};
            double y=0,start=0;
            cue.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
                e.Handled=true;
                if(e.ClickCount==2){CopyLine(copy[index]);return;}
                y=e.GetPosition(captions).Y;start=Canvas.GetTop(cue);cue.CaptureMouse();
            };
            cue.MouseMove+=delegate(object o,MouseEventArgs e){
                if(!cue.IsMouseCaptured)return;
                double range=Math.Max(1,captions.ActualHeight-cue.Height);
                int n=(int)Math.Round(100*Math.Min(1,Math.Max(0,(start+e.GetPosition(captions).Y-y)/range)));
                if(index==0)prefs.MainPosition=n;else prefs.SecondPosition=n;
                PaintText();Changed();
            };
            cue.MouseLeftButtonUp+=delegate{cue.ReleaseMouseCapture();};
            cue.MouseWheel+=delegate(object o,MouseWheelEventArgs e){
                int v=Math.Sign(e.Delta)*2;
                if(index==0)prefs.MainSize=Math.Max(12,Math.Min(88,prefs.MainSize+v));
                else prefs.SecondSize=Math.Max(12,Math.Min(88,prefs.SecondSize+v));
                PaintText();Changed();e.Handled=true;
            };
        }
        ui.Children.Add(captions);captions.SizeChanged+=delegate{PaintText();};
    }
    bool IsText(string id){
        var t=tracks.Find(x=>Get(x,"type")=="sub"&&Get(x,"id")==id);
        if(t==null)return false;
        string c=Get(t,"codec").ToLowerInvariant();
        return new[]{"srt","subrip","ass","ssa","webvtt","mov_text","text","microdvd","sami","vtt","utf8"}.Contains(c);
    }
    void CaptionMode(){
        if(!loaded)return;
        styled[0]=prefs.Styled&&IsText(sid);styled[1]=prefs.Styled&&IsText(second);
        Set("sub-visibility",!styled[0]&&(!prefs.HideMain||peek));Set("secondary-sub-visibility",!styled[1]);
        PaintText();
    }
    void PaintText(){
        if(captions.ActualWidth<=1)return;
        double w=captions.ActualWidth,h=captions.ActualHeight;
        for(int i=0;i<2;i++){
            var c=cues[i];bool a=i==0;
            bool show=loaded&&styled[i]&&!String.IsNullOrWhiteSpace(copy[i])&&(!a||!prefs.HideMain||peek);
            c.Visibility=show?Visibility.Visible:Visibility.Collapsed;
            if(!show)continue;
            double size=Math.Max(mini?11:14,(a?prefs.MainSize:prefs.SecondSize)*Math.Min(1.6,h/800));
            double width=panel!=""&&w>780?w-370:w;
            c.Update(copy[i],size,a?prefs.Font:prefs.Font2,a?prefs.Color:prefs.Color2,a?prefs.Outline:prefs.Outline2,prefs.Backing,Math.Max(80,width*.93-24));
            double y=(h-c.Height)*(a?prefs.MainPosition:prefs.SecondPosition)/100;
            if(!hidden&&panel==""&&!c.IsMouseCaptured)y=Math.Max(mini?4:54,Math.Min(h-c.Height-(mini?56:130),y));
            Canvas.SetLeft(c,(width-c.Width)/2);Canvas.SetTop(c,Math.Max(0,y));
        }
    }
    void SuggestPair(){
        if(!loaded||!prefs.AutoPair||paired||tracks.Count==0)return;
        Func<string[],Map> find=langs=>tracks.FirstOrDefault(x=>Get(x,"type")=="sub"&&langs.Contains(Get(x,"lang").ToLowerInvariant().Split('-')[0]));
        var cn=find(new[]{"chi","zho","zh","cmn"});var en=find(new[]{"eng","en"});
        if(cn!=null&&en!=null){paired=true;sid=Get(cn,"id");second=Get(en,"id");SetTracks();}
    }
    void CopyLine(string s){
        if(String.IsNullOrWhiteSpace(s)){Toast("此处没有文字字幕");return;}
        try{Clipboard.SetText(s.Trim());Toast("字幕已复制");}catch{Toast("剪贴板忙，请重试");}
    }
    void RepeatLine(){
        if(loopA>=0){ClearLoop();Toast("已取消循环");return;}
        if(lineStart<0||lineEnd<=lineStart||watch==null){Toast("当前没有可循环的主字幕");return;}
        Loop(Math.Max(0,lineStart+watch.Delay),lineEnd+watch.Delay);
    }
    void Transcript(){
        Choice(loopA>=0?"取消循环":"循环当前句","V",delegate{ClosePanel();RepeatLine();},false,"repeat");
        Choice("复制当前双语字幕","Ctrl + C",delegate{CopyLine(copy[0]+"\n"+copy[1]);},false,"subs");
        Switch("隐藏主字幕，按住 Alt 查看",prefs.HideMain,delegate(bool x){prefs.HideMain=x;CaptionMode();});
        Choice("字幕轨道与样式","S",delegate{ShowPanel("subs");},false,"tune");
        Section("主字幕    ·    点击跳转");
        var targetList=list;
        var hint=T("正在读取字幕…",13,Soft);list.Children.Add(hint);
        lines.Clear();page=-1;
        if(!loaded){hint.Text="请先打开视频";return;}
        engine.Request(++transcriptRequest,"get_property","sub-lines");
        transcriptBody=targetList;
    }
    StackPanel transcriptBody;
    void RenderLines(){
        if(panel!="lines"||list!=transcriptBody)return;
        while(list.Children.Count>5)list.Children.RemoveAt(5);
        if(lines.Count==0){list.Children.Add(T("未读取到文字，请选择主字幕后再试",13,Soft));return;}
        int here=lines.FindLastIndex(x=>Convert.ToDouble(x["start"])<=pos-watch.Delay+.03);
        if(page<0)page=Math.Max(0,here)/40;
        Action<int> turn=delegate(int step){page+=step;RenderLines();};
        var nav=Row(Btn(Icon("home",16),"上一页",delegate{if(page>0)turn(-1);},36,30),
            T("  "+(page+1)+" / "+((lines.Count+39)/40)+"     共 "+lines.Count+" 句  ",12,Soft),
            Btn(Icon("right",16),"下一页",delegate{if((page+1)*40<lines.Count)turn(1);},36,30));
        nav.HorizontalAlignment=HorizontalAlignment.Center;list.Children.Add(nav);
        for(int i=page*40;i<Math.Min(lines.Count,(page+1)*40);i++){
            var item=lines[i];double t=Convert.ToDouble(item["start"])+watch.Delay;
            string txt=Get(item,"text").Replace("\\N"," ").Replace("\n"," ");
            var label=T(txt,13,i==here?Accent:White);label.Width=201;label.TextWrapping=TextWrapping.Wrap;label.MaxHeight=54;
            var row=Row(Margin(T(Clock(t),12,Muted),0,0,12),label);
            var btn=Btn(row,txt,delegate{Seek(t);Set("pause",false);},294,60,i==here?"#284ED8EE":"#0CFFFFFF",10);
            list.Children.Add(Margin(btn,0,1,0,2));if(i==here)btn.Loaded+=delegate{btn.BringIntoView();};
        }
    }
    void DelayBar(){
        bool alt=editSecond;
        var value=T("",13,Accent,true);
        Action<int> update=delegate(int d){
            double v=alt?watch.Delay2:watch.Delay;
            v=d==0?0:Math.Round(v+d/10.0,1);
            if(alt)watch.Delay2=v;else watch.Delay=v;
            Set(alt?"secondary-sub-delay":"sub-delay",v);Changed();
            value.Text=v.ToString("+0.0;-0.0;0.0")+" s";
        };
        value.Text=(alt?watch.Delay2:watch.Delay).ToString("+0.0;-0.0;0.0")+" s";
        list.Children.Add(Margin(Pair(T("时间校准",13,Soft),Row(
            Btn(T("−",17),"提前 0.1 秒",delegate{update(-1);},36,30,"#14FFFFFF"),
            Btn(value,"重置",delegate{update(0);},80,30),
            Btn(T("+",17),"延后 0.1 秒",delegate{update(1);},36,30,"#14FFFFFF"))),3,8,3,7));
    }
    void SubtitlePanel(){
        bool alt=editSecond;
        if(loaded){
            Choice("主字幕",Label(sid),delegate{ShowPanel("main");});
            Choice("副字幕",Label(second),delegate{ShowPanel("second");});
            var action=Row(Btn(Row(Icon("swap",16,Soft),Margin(T("交换",12),6)),"Tab",Swap,92,32,"#14FFFFFF"),
                Margin(Btn(Row(Icon("plus",16,Soft),Margin(T("载入",12),6)),"选择外挂字幕",PickSub,92,32,"#14FFFFFF"),8,0,8),
                Btn(Row(Icon("subs",16,Soft),Margin(T("学习",12),6)),"L",delegate{ShowPanel("lines");},92,32,"#14FFFFFF"));
            list.Children.Add(Margin(action,2,4,0,10));
        }
        var tabs=Row();
        for(int j=0;j<2;j++){
            bool other=j==1;tabs.Children.Add(Btn(T(other?"副字幕":"主字幕",13,alt==other?Accent:Soft,true),"",delegate{editSecond=other;ShowPanel("subs");},145,34,alt==other?"#2943CFEA":"#10FFFFFF"));
        }
        list.Children.Add(Margin(tabs,2,4,0,4));
        if(loaded)DelayBar();
        Switch("自定义文字样式",prefs.Styled,delegate(bool x){prefs.Styled=x;SubStyle();ShowPanel("subs");});
        if(!prefs.Styled)return;
        int size=alt?prefs.SecondSize:prefs.MainSize;
        string color=alt?prefs.Color2:prefs.Color,font=alt?prefs.Font2:prefs.Font;
        preview=T(alt?"Under the stars":"在星光下，我们又见面了。",Math.Min(28,Math.Max(12,size*.45)),color,true);
        preview.HorizontalAlignment=HorizontalAlignment.Center;preview.FontFamily=new FontFamily(font);
        list.Children.Add(Margin(new Border{Height=48,Child=preview,CornerRadius=new CornerRadius(10),Background=Gradient("#171B35","#334B71",15)},2,5,2,0));
        Range("字号",12,88,size,delegate(int n){if(alt)prefs.SecondSize=n;else prefs.MainSize=n;PaintText();Changed();});
        Range("垂直位置",0,100,alt?prefs.SecondPosition:prefs.MainPosition,delegate(int n){if(alt)prefs.SecondPosition=n;else prefs.MainPosition=n;PositionSubs();Changed();},"%");
        Range("描边",0,5,alt?prefs.Outline2:prefs.Outline,delegate(int n){if(alt)prefs.Outline2=n;else prefs.Outline=n;PaintText();Changed();});
        Choice("字体",font,delegate{ShowPanel("font");});
        var colors=Row();
        foreach(string hex in new[]{"#FFFFFF","#FFE58B","#9CFAE9","#99DEFF","#E0B8FF","#FFADBB"}){
            string c=hex;
            var dot=new Border{Background=B(c),Width=22,Height=22,CornerRadius=new CornerRadius(11)};
            if(color==c)dot.Child=Icon("check",15,Ink);
            colors.Children.Add(Btn(dot,c,delegate{if(alt)prefs.Color2=c;else prefs.Color=c;SubStyle();ShowPanel("subs");},35,35));
        }
        list.Children.Add(Margin(Pair(T("颜色",13,Soft),colors),3,3));
        Switch("字幕背景",prefs.Backing,delegate(bool x){prefs.Backing=x;PaintText();});
        Switch("新视频自动配对中英字幕",prefs.AutoPair,delegate(bool x){prefs.AutoPair=x;});
        Choice("恢复默认样式","",delegate{
            prefs.MainSize=38;prefs.SecondSize=32;prefs.MainPosition=96;prefs.SecondPosition=4;
            prefs.Outline=prefs.Outline2=2;prefs.Color=prefs.Color2="#FFFFFF";prefs.Font="Microsoft YaHei UI";prefs.Font2="Segoe UI";prefs.Backing=false;
            SubStyle();ShowPanel("subs");
        });
    }
}
