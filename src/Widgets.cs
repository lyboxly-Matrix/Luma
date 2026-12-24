// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Reflection;
using System.Windows.Shapes;

partial class Player {
    static readonly Dictionary<string,string> paths=new Dictionary<string,string>{
        {"pip","M3,5 H21 V19 H3 Z M12,11 H19 V17 H12 Z"},
        {"shot","M3,7 H7 L9,4 H15 L17,7 H21 V20 H3 Z M8,13 A4,4 0 1 1 16,13 A4,4 0 1 1 8,13"},
        {"previous","M6,5 V19 M19,5 L9,12 L19,19 Z"},
        {"forward","M18,5 V19 M5,5 L15,12 L5,19 Z"},
        {"more","M5,12 H5.4 M12,12 H12.4 M19,12 H19.4"},
        {"open","M2,18 L2,6 Q2,4 4,4 H9 L12,7 H19 Q21,7 21,9 M2,18 L5,11 H23 L20,19 Q20,20 18,20 H4 Q2,20 2,18 Z"},
        {"play","M6,4 Q6,2 8,3 L21,11 Q22.5,12 21,13 L8,21 Q6,22 6,20 Z"},
        {"pause","M6,4 H10 V20 H6 Z M14,4 H18 V20 H14 Z"},
        {"history","M3,10 A9,9 0 1 1 4,17 M3,4 V10 H9 M12,7 V12 L16,14"},
        {"home","M3,12 H21 M10,5 L3,12 L10,19"},
        {"min","M5,12 H19"},{"max","M5,5 H19 V19 H5 Z"},{"restore","M4,8 H16 V20 H4 Z M8,8 V4 H20 V16 H16"},
        {"close","M5,5 L19,19 M19,5 L5,19"},
        {"subs","M4,4 H20 Q22,4 22,6 V18 Q22,20 20,20 H4 Q2,20 2,18 V6 Q2,4 4,4 Z M6,11 H8 M12,11 H18 M6,15 H12 M16,15 H18"},
        {"full","M3,9 V4 H9 M15,4 H21 V9 M3,15 V20 H9 M15,20 H21 V15"},
        {"exit","M9,4 V9 H3 M15,4 V9 H21 M3,15 H9 V20 M15,20 V15 H21"},
        {"tune","M3,6 H7 M11,6 H21 M3,12 H14 M18,12 H21 M3,18 H8 M12,18 H21 M7,6 A2,2 0 1 0 11,6 A2,2 0 1 0 7,6 M14,12 A2,2 0 1 0 18,12 A2,2 0 1 0 14,12 M8,18 A2,2 0 1 0 12,18 A2,2 0 1 0 8,18"},
        {"sound","M3,9 H7 L12,5 V19 L7,15 H3 Z M16,9 Q19,12 16,15 M19,6 Q25,12 19,18"},
        {"mute","M3,9 H7 L12,5 V19 L7,15 H3 Z M16,9 L22,15 M16,15 L22,9"},
        {"back","M4,9 A9,9 0 1 1 5,18 M4,3 V9 H10"},
        {"next","M20,9 A9,9 0 1 0 19,18 M20,3 V9 H14"},
        {"screen","M4,4 H20 Q22,4 22,6 V16 Q22,18 20,18 H4 Q2,18 2,16 V6 Q2,4 4,4 Z M9,21 H15"},
        {"check","M4,12 L9,17 L20,6"},{"swap","M3,8 H20 L16,4 M21,16 H4 L8,20"},
        {"down","M5,9 L12,16 L19,9"},{"right","M9,5 L16,12 L9,19"},
        {"repeat","M4,10 V8 Q4,5 7,5 H20 L17,2 M20,14 V16 Q20,19 17,19 H4 L7,22 M20,5 L17,8 M4,19 L7,16"},
        {"keyboard","M2,5 H22 V19 H2 Z M6,9 H6.4 M10,9 H10.4 M14,9 H14.4 M18,9 H18.4 M6,12 H6.4 M10,12 H10.4 M14,12 H14.4 M18,12 H18.4 M8,15.5 H16"},
        {"pin","M8,3 H16 M9,3 L8,10 Q5,11 5,15 H19 Q19,11 16,10 L15,3 M12,15 V22"},
        {"plus","M12,4 V20 M4,12 H20"}
    };
    const string White="#F4F7FF", Soft="#BCC4DB", Muted="#96A3C0", Accent="#81E6FF", Ink="#10152B";
    static SolidColorBrush B(string s){
        var b=(SolidColorBrush)new BrushConverter().ConvertFromString(s); b.Freeze(); return b;
    }
    static LinearGradientBrush Gradient(string a,string b,double angle){
        return new LinearGradientBrush(B(a).Color,B(b).Color,angle);
    }
    static TextBlock T(string s,double size=14,string color=White,bool bold=false){
        return new TextBlock{Text=s,FontFamily=new FontFamily("Segoe UI, Microsoft YaHei UI"),FontSize=size,
            VerticalAlignment=VerticalAlignment.Center,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            TextTrimming=TextTrimming.CharacterEllipsis};
    }
    new static TItem Margin<TItem>(TItem e,double l,double t=0,double r=0,double b=0) where TItem:FrameworkElement {
        e.Margin=new Thickness(l,t,r,b);return e;
    }
    static StackPanel Row(params UIElement[] items){
        var s=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        foreach(var i in items)s.Children.Add(i);return s;
    }
    static Grid Pair(FrameworkElement left,FrameworkElement right){
        var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        Grid.SetColumn(right,1);g.Children.Add(left);g.Children.Add(right);return g;
    }
    static Image Pic(string file,double size=double.NaN){
        var b=new BitmapImage();
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(file)){
            b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=s;b.EndInit();b.Freeze();
        }
        var image=new Image{Source=b,Width=size,Height=size,Stretch=Stretch.Uniform};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);return image;
    }
    new static FrameworkElement Icon(string id,double size=20,string color=White){
        var g=new Grid{Width=24,Height=24};
        bool fill=id=="play"||id=="pause";
        g.Children.Add(new Path{Data=Geometry.Parse(paths[id]),Stroke=fill?null:B(color),Fill=fill?B(color):null,
            StrokeThickness=id=="more"?3.2:1.75,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round});
        if(id=="back"||id=="next"){
            var n=Margin(T("10",9.6,color,true),0,1);n.HorizontalAlignment=HorizontalAlignment.Center;g.Children.Add(n);
        }
        return new Viewbox{Width=size,Height=size,Child=g};
    }
    static void Animate(Animatable a,DependencyProperty p,double v,int ms){
        a.BeginAnimation(p,new DoubleAnimation(v,TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation?ms:0)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
    }
    static void Fade(UIElement a,double v,int ms){
        a.BeginAnimation(OpacityProperty,new DoubleAnimation(v,TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation?ms:0)));
    }
    static DropShadowEffect Shadow(double blur=30,double depth=6,double opacity=.34){
        return new DropShadowEffect{BlurRadius=blur,ShadowDepth=depth,Direction=270,Color=Colors.Black,Opacity=opacity};
    }
    static Border Glass(double radius){
        return new Border{Background=Gradient("#F524293F","#F5111526",80),CornerRadius=new CornerRadius(radius),
           BorderBrush=Gradient("#55E4EEFF","#1DABC6FF",65),BorderThickness=new Thickness(1),Effect=Shadow()};
    }
    static Button Btn(object content,string hint,Action click,double width=40,double height=36,string bg="#00FFFFFF",double radius=10,string hover="#22FFFFFF"){
        var b=new Button{Width=width,Height=height,Content=content,Cursor=Cursors.Hand,Focusable=false,
            Background=B(bg),RenderTransformOrigin=new Point(.5,.5),RenderTransform=new ScaleTransform(1,1)};
        if(hint!=""){
            b.ToolTip=new ToolTip{Content=T(hint,12),Background=B("#FA202439"),BorderThickness=new Thickness(1),BorderBrush=B("#404558"),Padding=new Thickness(10,6,10,6)};
            ToolTipService.SetInitialShowDelay(b,480);
        }
        var root=new FrameworkElementFactory(typeof(Border));
        root.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));
        root.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
        var inside=new FrameworkElementFactory(typeof(ContentPresenter));
        inside.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
        inside.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);
        root.AppendChild(inside);
        var tpl=new ControlTemplate(typeof(Button)){VisualTree=root};
        var trig=new Trigger{Property=IsMouseOverProperty,Value=true};trig.Setters.Add(new Setter(BackgroundProperty,B(hover)));tpl.Triggers.Add(trig);
        b.ClearValue(BackgroundProperty);
        var style=new Style(typeof(Button));style.Setters.Add(new Setter(BackgroundProperty,B(bg)));b.Style=style;b.Template=tpl;
        Action<double> scale=delegate(double v){
            Animate((ScaleTransform)b.RenderTransform,ScaleTransform.ScaleXProperty,v,112);
            Animate((ScaleTransform)b.RenderTransform,ScaleTransform.ScaleYProperty,v,112);
        };
        b.MouseEnter+=delegate{scale(1.035);};b.MouseLeave+=delegate{scale(1);};
        b.PreviewMouseLeftButtonDown+=delegate{scale(.92);};b.PreviewMouseLeftButtonUp+=delegate{scale(1);};
        b.Click+=delegate{click();};
        return b;
    }
    static Button I(string id,string hint,Action action,double size=20){
        return Btn(Icon(id,size),hint,action);
    }

    class Rail : FrameworkElement {
        public double Min,Max,Value;
        public Brush Tint;
        public double A=-1,Z=-1;
        public bool Scrub;
        public Action<double> Changed;
        public Action<double,double> Hover;
        public bool Dragging {get{return IsMouseCaptured;}}
        public Rail(double min,double max,double value,Action<double> change,bool scrub=false){
            Min=min;Max=max;Value=value;Changed=change;Scrub=scrub;Height=scrub?24:22;Cursor=Cursors.Hand;
            MouseEnter+=delegate{InvalidateVisual();};
            MouseLeave+=delegate{InvalidateVisual();if(Hover!=null)Hover(-1,0);};
            MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){CaptureMouse();Update(e);e.Handled=true;};
            MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){if(Dragging){Update(e);ReleaseMouseCapture();if(Scrub)Changed(Value);}e.Handled=true;};
            MouseMove+=delegate(object o,MouseEventArgs e){Update(e);};
        }
        void Update(MouseEventArgs e){
            double x=Math.Max(0,Math.Min(ActualWidth,e.GetPosition(this).X));
            double val=Min+(Max-Min)*x/Math.Max(1,ActualWidth);
            if(Hover!=null)Hover(val,x);
            if(Dragging){Set(val);if(!Scrub)Changed(val);}
        }
        public void Set(double v){Value=v;InvalidateVisual();}
        protected override void OnRender(DrawingContext dc){
            double w=ActualWidth,y=ActualHeight/2,h=IsMouseOver?5:3.5;
            double x=w*Math.Max(0,Math.Min(1,(Value-Min)/Math.Max(.0001,Max-Min)));
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,w,ActualHeight));
            dc.DrawRoundedRectangle(B("#38DBE5FF"),null,new Rect(0,y-h/2,w,h),h/2,h/2);
            if(A>=0&&Z>A&&Max>0)dc.DrawRoundedRectangle(B("#47FFD472"),null,new Rect(w*A/Max,y-5,w*(Z-A)/Max,10),3,3);
            dc.DrawRoundedRectangle(Tint??Gradient("#50E8FC","#AA88FF",0),null,new Rect(0,y-h/2,x,h),h/2,h/2);
            if(Max>0)foreach(var v in new[]{A,Z})if(v>=0&&v<=Max)dc.DrawRoundedRectangle(B("#FFE595"),null,new Rect(w*v/Max-1,y-6,3,12),1,1);
            double r=Dragging||IsMouseOver?6:4.2;
            if(IsMouseOver)dc.DrawEllipse(B("#3388DBFF"),null,new Point(x,y),10,10);
            dc.DrawEllipse(Brushes.White,null,new Point(x,y),r,r);
        }
    }
}
