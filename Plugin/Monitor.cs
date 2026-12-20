// GPL-3.0. Draw from the same travel fractions used by the native slot pattern.
using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace ShiftLab {
 public sealed partial class Host {
    Window floating;
    sealed class Diagram : FrameworkElement {
        readonly Host h;
        static readonly Brush ink=Paint(16,31,47), rail=Paint(189,207,221), soft=Paint(143,166,187),
           aqua=Paint(65,236,202),red=Paint(255,102,121),blue=Paint(96,166,255),well=Paint(40,61,80);
        static Brush Paint(byte r,byte g,byte b){var p=new SolidColorBrush(Color.FromRgb(r,g,b));p.Freeze();return p;}
        public Diagram(Host host){h=host;Width=420;Height=358;}
        protected override void OnRender(DrawingContext d){
            void Line(double x,double y,double a,double b,Brush color,double thick=1){
                d.DrawLine(new Pen(color,thick),new Point(x,y),new Point(a,b));
            }
            void Label(string text,double x,double y,Brush color,double size=12){
                var f=new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
                   new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal),
                   size,color,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                d.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
            }
            d.DrawRoundedRectangle(ink,null,new Rect(0,0,420,358),10,10);
            var setup=h.settings;if(setup==null)return;
            var o=setup.o;var s=h.lastSample;if(s!=null&&s.layout!=o.layout)s=null;var t=h.telemetry;
            bool active=h.worker!=null&&h.worker.IsAlive&&s!=null;
            double start=35+(1-o.width*.01)*o.position*2.25,width=225*o.width*.01;
            
            double mid=169;
            double Y(double normalized)=>mid+115*normalized;
            double top=Y(-o.depth*.01),bottom=Y(o.depth*.01);
            bool seq=o.layout==Layout.Seq;
            bool fresh=t!=null&&t.Fresh(h.clock.Elapsed.Ticks);
            if(seq){
                int limit=s!=null&&active?s.sample.limit:fresh?t.Limit(h.clock.Elapsed.Ticks):0;
                Label("SEQUENTIAL",90,18,soft,13);
                Label(active?"LIVE":"LAST / IDLE",350,20,active?aqua:soft);
                Line(147,top,147,bottom,rail,6);
                int threshold=32767*o.depth*(100-o.size)/10000;
                Label($"Reset {o.reset}%",53,334,Brushes.Goldenrod,11);
                foreach(int sign in new[]{-1,1}){
                    double boundary=Y(sign*(threshold*o.reset/100)/32767.0);
                    Line(100,boundary,194,boundary,Brushes.Goldenrod,2);
                    double y=Y(sign*threshold/32767.0);
                    Line(105,y,189,y,limit==sign?red:blue,3);
                    Label(limit==sign?"BLOCKED":sign<0?"−  DOWN":"+  UP",147,sign<0?top-18:bottom+18,limit==sign?red:rail,14);
                }
                Label("GAME GEAR",349,55,soft);
                Label(!fresh||t.gear==99?"—":t.gear<0?"R":t.gear==0?"N":t.gear.ToString(),349,108,rail,48);
                Label(s==null||!active||s.sample.phase!=0?"—":s.sample.gear>0?"UP":s.sample.gear<0?"DOWN":s.sample.ready==1?"READY":"RETURN",147,334,s!=null&&s.sample.ready==1?Brushes.LightGreen:aqua,14);
            }else{
            double near=Y(-o.channel*.01),far=Y(o.channel*.01);
            {
                d.DrawRectangle(new SolidColorBrush(Color.FromArgb(28,255,196,85)),null,new Rect(start,near,width,far-near));
                Line(start,near,start+width,near,Brushes.Goldenrod);
                Line(start,far,start+width,far,Brushes.Goldenrod);
            }
            var pattern=Layout.All[o.layout];
            int lockState=Layout.HasLock(o.layout)&&active&&s.sample.phase==0?s.sample.limit:0;
            if(lockState!=0)Label(lockState==1?"R LOCKED":"R PENDING",349,155,lockState==1?red:Brushes.Orange,13);
            Label("H  /  "+pattern.Name,84,18,soft,13);
            Label(active?"LIVE":"LAST / IDLE",350,20,active?aqua:soft);
            int columns=pattern.Slots.Length/2;
            double spacing=width/(columns-1);
            for(int i=0;i<pattern.Slots.Length;i++){
                char slot=pattern.Slots[i];
                if(slot=='X')continue;
                double x=start+(i/2)*spacing;
                bool forward=i%2==0;
                Line(x,mid,x,forward?top:bottom,slot=='R'&&lockState==1?red:rail,5);
                Label(slot=='R'&&o.layout==Layout.Shared?"R/6":slot.ToString(),x,forward?top-16:bottom+16,
                    slot=='R'?(lockState==1?red:Brushes.Orange):rail,15);
            }
            Line(start,mid,start+width,mid,rail,5);
            if(pattern.Wall!=0){
                double edge=pattern.Wall<0?start:start+width;
                double x=edge-pattern.Wall*spacing*.4;
                Line(x,mid-12,x,mid+12,Brushes.Orange,3);
                Line(x-pattern.Wall*5,mid-8,x-pattern.Wall*5,mid+8,Brushes.Orange,2);
            }
            {
                foreach(int dir in new[]{-1,1}){
                    double yy=Y(dir*Math.Max(o.zone,o.channel)*.01);
                    Line(start,yy,start+width,yy,red,1.7);
                    yy=Y(dir*o.depth*.01*(1-o.size*.01));
                    Line(start,yy,start+width,yy,blue,1.7);
                }
            }
            }
            if(!seq&&active&&s.sample.gear!=0&&s.sample.exitTenths>0&&s.sample.phase==0){
                string slots=Layout.All[o.layout].Slots;
                int id=slots.IndexOf(s.sample.gear<0?'R':(char)('0'+s.sample.gear));
                if(id>=0){
                    double x=start+(id/2)*width/(slots.Length/2-1);
                    double edge=Y((id%2==0?-1:1)*o.depth*.01*(1-s.sample.exitTenths*.001));
                    Line(x-13,edge,x+13,edge,aqua,4);
                }
            }
            if(s!=null){
                var p=new Point(35+225*s.sample.x/65535.0,169+115*(s.sample.y/32767.5-1));
                d.DrawEllipse(ink,new Pen(active?aqua:soft,4),p,9,9);
                d.DrawEllipse(active?aqua:soft,null,p,3,3);
            }
            if(!seq){
            Label("GEAR",349,56,soft);
            int gear=s?.mapped??0;
            Label(s==null?"—":s.sample.phase!=0?"…":gear==-1?"R":gear==0?(s.sample.gear==-1&&o.layout==Layout.Shared?"R/6":s.sample.neutral!=0?"N":"·"):gear.ToString(),349,112,
                active?aqua:soft,gear==0&&s?.sample.gear==-1?38:66);
            }
            void Meter(double x,string name,double raw,bool clutch){
                double v=raw>=0&&raw<=100?raw:0;
                d.DrawRoundedRectangle(well,null,new Rect(x-10,175,20,105),4,4);
                d.DrawRectangle(fresh?aqua:soft,null,new Rect(x-10,280-1.05*v,20,1.05*v));
                if(clutch&&!seq)Line(x-15,280-1.05*setup.bite,x+15,280-1.05*setup.bite,red,2);
                Label(name,x,295,soft,11);Label(fresh&&raw>=0&&raw<=100?$"{v:0}%":"—",x,313,rail,13);
            }
            Meter(317,"Clutch",t==null?0:t.clutch,true);
            Meter(381,"Throttle",t?.throttle??0,false);
            if(!seq){
            Label($"Neutral {o.channel}%",52,335,Brushes.Goldenrod,11);
            Label($"Grind {Math.Max(o.zone,o.channel)}%",141,335,red,11);
            Label($"Detent  {o.size}%",224,335,blue,11);
            Label($"Bite  {setup.bite}%",349,335,soft);
            }
        }
    }
    void CloseMonitor(){
        var w=floating;
        if(w!=null&&!w.Dispatcher.HasShutdownStarted)w.Dispatcher.BeginInvoke(new Action(()=>w.Close()));
    }
    void ShowMonitor(){
        if(floating!=null){floating.Activate();return;}
        var map=new Diagram(this);
        var dock=new DockPanel{Background=new SolidColorBrush(Color.FromRgb(16,31,47))};
        var stop=new Button{Content="STOP output",Background=Brushes.Firebrick,Foreground=Brushes.White,Padding=new Thickness(8)};
        stop.Click+=(s,e)=>Stop();
        DockPanel.SetDock(stop,Dock.Bottom);dock.Children.Add(stop);
        var text=new TextBlock{Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(10),FontSize=12};
        DockPanel.SetDock(text,Dock.Bottom);dock.Children.Add(text);
        dock.Children.Add(new Viewbox{Child=map});
        var w=new Window{Title="ShiftLab  •  AB9 monitor",Content=dock,Width=prefs.Get("monitorW",450,330,8000),Height=prefs.Get("monitorH",595,475,8000),MinWidth=330,MinHeight=475,Topmost=true};
        int left=prefs.Get("monitorX",int.MinValue,-64000,64000),top=prefs.Get("monitorY",int.MinValue,-64000,64000);
        if(left!=int.MinValue&&top!=int.MinValue&&left+w.Width>SystemParameters.VirtualScreenLeft+80&&
           left<SystemParameters.VirtualScreenLeft+SystemParameters.VirtualScreenWidth-80&&top>=SystemParameters.VirtualScreenTop&&
           top<SystemParameters.VirtualScreenTop+SystemParameters.VirtualScreenHeight-60){
            w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=left;w.Top=top;
        }
        void Remember(){
            if(ended||!w.IsLoaded||w.WindowState!=WindowState.Normal||double.IsNaN(w.Left)||double.IsNaN(w.Top))return;
            prefs.Set("monitorX",(int)Math.Round(w.Left));prefs.Set("monitorY",(int)Math.Round(w.Top));
            prefs.Set("monitorW",(int)Math.Round(w.ActualWidth));prefs.Set("monitorH",(int)Math.Round(w.ActualHeight));
        }
        w.LocationChanged+=(s,e)=>Remember();w.SizeChanged+=(s,e)=>Remember();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
        long nextText=0;
        timer.Tick+=(s,e)=>{
            map.InvalidateVisual();
            var textTime=clock.ElapsedMilliseconds;
            if(textTime>=nextText||blocked||resetNeeded){nextText=textTime+200;text.Text=CompactStatus();}
        };
        bool exitingWindow=false;
        var main=Application.Current?.MainWindow;
        System.ComponentModel.CancelEventHandler exiting=(s,e)=>exitingWindow=!e.Cancel;
        if(main!=null)main.Closing+=exiting;
        w.Closed+=(s,e)=>{
            timer.Stop();floating=null;if(main!=null)main.Closing-=exiting;
            if(!ended&&!w.Dispatcher.HasShutdownStarted&&!exitingWindow&&Application.Current?.MainWindow?.IsLoaded==true)prefs.Set("pinned",0);
            if(!ended&&(!readOnly||autoPending))Stop();
        };
        w.Show();floating=w;prefs.Set("pinned",1);timer.Start();
    }
 }
}
