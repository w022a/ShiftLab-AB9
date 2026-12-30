// GPL-3.0. Draw from the same travel fractions used by the native slot pattern.
using System;
using static ShiftLab.DesignerGeometry;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace ShiftLab {
 public sealed partial class Host {
    sealed class Diagram : FrameworkElement {
        readonly Host h;
        static readonly FontFamily GearFont=new FontFamily(new Uri("pack://application:,,,/"),
            "/ShiftLab;component/Fonts/BarlowCondensed_700Bold.ttf#Barlow Condensed, Segoe UI");
        static readonly Brush ink=Paint(16,31,47), rail=Paint(189,207,221), soft=Paint(143,166,187),
           aqua=Paint(65,236,202),red=Paint(255,102,121),blue=Paint(96,166,255),well=Paint(40,61,80);
        static Brush Paint(byte r,byte g,byte b){var p=new SolidColorBrush(Color.FromRgb(r,g,b));p.Freeze();return p;}
        public Diagram(Host host){h=host;Width=816;Height=510;}
        public string FocusId="";
        protected override void OnRender(DrawingContext d){
            void Line(double x,double y,double a,double b,Brush color,double thick=1){
                d.DrawLine(new Pen(color,thick),new Point(x,y),new Point(a,b));
            }
            void Label(string text,double x,double y,Brush color,double size=12,FontFamily family=null){
                var f=new FormattedText(text,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
                   new Typeface(family??Display,FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
                   size,color,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                d.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
            }
            var setup=h.settings;if(setup==null)return;
            var o=setup.o;var s=h.lastSample;if(s!=null&&s.layout!=o.layout)s=null;var t=h.telemetry;
            bool active=h.connected&&s!=null,seq=o.layout==Layout.Seq;
            bool fresh=t!=null&&t.Fresh(h.clock.Elapsed.Ticks);
            double pulse=.5+.5*Math.Sin(h.clock.ElapsedMilliseconds*.005);
            string id=FocusId;
            bool Hit(params string[] ids)=>Array.IndexOf(ids,id)>=0;

            double mid=seq?Mid:HMid; const double span=TrackWidth;
            double Y(double v)=>mid+v*164;
            double left=TrackLeft+(1-o.width*.01)*span*o.position*.01,w=span*o.width*.01;
            double top=Y(-o.depth*.01),bottom=Y(o.depth*.01);
            var pattern=Layout.All[o.layout];
            int limit=active&&s.sample.phase==0?s.sample.limit:0;
            void Arrow(double x,double y,double a,double b,Brush color){
                var dir=new Vector(a-x,b-y);if(dir.Length<1)return;
                dir.Normalize();
                Line(x,y,a,b,color,2.5);
                foreach(int sign in new[]{-1,1})Line(a,b,a-dir.X*8+sign*dir.Y*5,b-dir.Y*8-sign*dir.X*5,color,2.5);
            }
            string depthKey=seq?"seqThrow":"depth";
            double depthAxis=seq?ThrowX:DepthX;
            void Stops(double x,double y,double a,double b,bool across){
                bool lit=id==(across?(y==PositionY?"width":"gateWidth"):depthKey);
                d.PushOpacity(lit?.95:.4);
                Line(x,y,a,b,lit?Cyan:soft,2);
                d.Pop();
                double sw=across?7:21,sh=across?21:7;
                d.PushOpacity(lit?1:.73);
                void Stop(double cx,double cy)=>d.DrawRoundedRectangle(Cyan,lit?new Pen(Brushes.White,1):null,
                    new Rect(cx-sw/2,cy-sh/2,sw,sh),3,3);
                Stop(x,y);Stop(a,b);d.Pop();
            }
            if(o.depth<100){
                var extension=new Pen(soft,1.6){DashStyle=DashStyles.Dot};
                d.PushOpacity(id==depthKey?.9:.55);
                d.DrawLine(extension,new Point(depthAxis,mid-Stroke(100)),new Point(depthAxis,top));
                d.DrawLine(extension,new Point(depthAxis,bottom),new Point(depthAxis,mid+Stroke(100)));
                d.Pop();
            }
            Stops(depthAxis,top,depthAxis,bottom,false);
            if(seq){
                double shiftDistance=Shift(o.depth,o.size),resetDistance=Reset(o.depth,o.size,o.reset);
                for(int i=0;i<6;i++)
                    d.DrawRoundedRectangle(null,new Pen(i==0?Cyan:mesh,i==0?2:1),new Rect(SeqX-26+i*4,top,52-i*8,bottom-top),8,8);
                if(!active&&fresh)limit=t.Limit(h.clock.Elapsed.Ticks);
                foreach(int sign in new[]{-1,1}){
                    double reset=mid+sign*resetDistance,shift=mid+sign*shiftDistance;
                    var shiftInk=limit==sign?red:blue;
                    Line(SeqX-85,reset,SeqX+85,reset,Amber,id=="seqReset"?3:1.5);
                    Line(SeqX-75,shift,SeqX+75,shift,shiftInk,id=="seqSize"?4:2);
                    var leader=new Pen(sign<0?shiftInk:Amber,1.4){DashStyle=DashStyles.Dot};
                    double y=sign<0?shift:reset;
                    d.DrawLine(leader,new Point(SeqX+(sign<0?75:85),y),new Point(PointX,y));
                    Label(limit==sign?(sign<0?"REVERSE LIMIT":"TOP GEAR"):sign<0?"−   DOWN":"+   UP",
                        SeqX,sign<0?top-26:bottom+26,limit==sign?red:rail,19);
                }
                Label(!active||s.sample.phase!=0?"—":s.sample.gear>0?"UP":s.sample.gear<0?"DOWN":s.sample.ready==1?"READY":"RETURN",SeqX,bottom+50,rail,17);
            }else{
                double band=164*o.channel*.01,det=164*o.depth*.01*(1-o.size*.01),grind=164*Math.Max(o.channel,o.zone)*.01;
                int columns=pattern.Slots.Length/2;
                double dx=w/(columns-1),half=HalfSlot(o.width,columns,o.gateWidth);
                double second=SecondGate(pattern,o.width,o.position);
                Stops(second-half,GateY(o.depth),second+half,GateY(o.depth),true);
                bool locked=Layout.HasLock(o.layout)&&limit==1;
                if(Layout.HasLock(o.layout)&&limit!=0)Label(locked?"R LOCKED":"R PENDING",581,104,locked?red:Brushes.Orange,15);
                bool previewLock=Layout.HasLock(o.layout)&&Hit("reverseLock","reverseSpeed");
                bool redGate=previewLock||locked;
                // Trace the two edges in opposite directions, skipping closed slots.
                for(int layer=0;layer<3;layer++){
                    double inset=layer*Math.Min(5,half/5),r=half-inset;
                    double b=band*(1-layer*.18);
                    var path=new StreamGeometry();
                    using(var c=path.Open()){
                        c.BeginFigure(new Point(left-r,mid-b),true,true);
                        void Edge(double x,double y)=>c.LineTo(new Point(x,y),true,false);
                        foreach(int sign in new[]{-1,1}){
                            double channel=mid+sign*b,end=sign<0?top+inset:bottom-inset;
                            for(int j=0;j<columns;j++){
                                int col=sign<0?j:columns-1-j;
                                if(pattern.Slots[col*2+(sign<0?0:1)]=='X')continue;
                                double x=left+dx*col,dir=-sign;
                                int Face(int neighbour){
                                    int pair=Math.Max(col,neighbour);
                                    if(neighbour<0||neighbour>=columns||(pattern.Wall<0&&pair==1)||(pattern.Wall>0&&pair==columns-1))return 1;
                                    int row=sign<0?0:1;
                                    return char.IsDigit(pattern.Slots[2*col+row])&&char.IsDigit(pattern.Slots[2*neighbour+row])?o.shape:1;
                                }
                                void Corner(int shape,double edge,bool entering){
                                    double cut=shape==1?Math.Min((dx-2*r)*.4,10):
                                        shape==0?0:(dx-2*half)*(shape==2?.30:.45);
                                    double reach=shape>=2?Math.Min(cut*Range*2/TrackWidth,Math.Max(0,det-band)):cut;
                                    if(shape==3&&active&&s.sample.phase==0&&s.sample.sourceSlot>=0&&s.sample.crossPercent>50){
                                        int straight=s.sample.sourceSlot^1,row=sign<0?0:1;
                                        int neighbour=col+(entering?sign:-sign);
                                        double shift=(dx-2*half)*(s.sample.crossPercent*.01-.5);
                                        if(2*col+row==straight)cut-=shift;
                                        else if(2*neighbour+row==straight)cut+=shift;
                                    }
                                    double outside=edge+(entering?-dir:dir)*cut,inside=channel+sign*reach;
                                    Edge(entering?outside:edge,entering?channel:inside);
                                    var endPoint=new Point(entering?edge:outside,entering?inside:channel);
                                    if(shape==1)c.QuadraticBezierTo(new Point(edge,channel),endPoint,true,false);
                                    else if(cut>0)Edge(endPoint.X,endPoint.Y);
                                }
                                double enter=x-dir*r,exit=x+dir*r;
                                if(j>0)Corner(Face(col+sign),enter,true);
                                Edge(enter,end);Edge(exit,end);
                                if(j<columns-1)Corner(Face(col-sign),exit,false);
                            }
                            Edge(sign<0?left+w+r:left-r,channel);
                            Edge(sign<0?left+w+r:left-r,mid-sign*b);
                        }
                    }
                    path.Freeze();
                    if(layer==0&&redGate){
                        int reverse=pattern.Slots.IndexOf('R');
                        double rx=left+dx*(reverse/2);
                        double start=reverse%2==0?top:mid+band;
                        // Clip to the actual slot entrance, including curved and chamfered edges.
                        d.PushClip(path);
                        d.PushOpacity(locked?.52:.25+.32*pulse);
                        d.DrawRectangle(red,null,new Rect(rx-dx*.5,start,dx,mid-top-band));
                        d.Pop();d.Pop();
                    }
                    if(layer==0)d.DrawGeometry(null,new Pen(glow,9),path);
                    d.DrawGeometry(null,new Pen(layer==0?Cyan:mesh,layer==0?2:1),path);
                }
                bool showGrind=Hit("grind","grindRpm","zone","push","bite");
                bool hold=Hit("size","detent","resistance","torque","retention","load");
                for(int j=0;j<pattern.Slots.Length;j++){
                    char slot=pattern.Slots[j];if(slot=='X')continue;
                    double x=left+j/2*dx,sign=j%2==0?-1:1,end=sign<0?top:bottom;
                    Label(slot=='R'&&o.layout==Layout.Shared?"R/6":slot.ToString(),x,end+sign*20,slot=='R'?(redGate?red:Brushes.Orange):rail,20);
                    if(!hold&&!showGrind)d.PushOpacity(.32);
                    Line(x-half,mid+sign*det,x+half,mid+sign*det,blue,hold?4:1.5);
                    if(setup.o.grind>0||showGrind)Line(x-half,mid+sign*grind,x+half,mid+sign*grind,red,showGrind?4:1);
                    if(!hold&&!showGrind)d.Pop();
                    if(slot=='R'&&id=="speed")Line(x,mid,x,end,Brushes.Orange,2+4*pulse);
                    if(hold){
                        double y=mid+sign*det;
                        if(Hit("retention","torque","load")){
                            double holdLength=8+o.retention*.18+(id=="load"?o.load*.13:0);
                            Arrow(x,y-sign*holdLength,x,y+sign*5,Green);
                        }
                        else if(id!="resistance")Arrow(x,y,x,y+sign*(9+o.detent*.12+pulse*5),Green);
                        if(id=="resistance")Arrow(x+7,y,x+7,y-sign*(9+o.resistance*.12+pulse*5),red);
                    }
                    if(showGrind){
                        double y=mid+sign*grind;
                        for(int n=0;n<6;n++)Line(x-15+5*n,y-sign*(n%2)*7,x-10+5*n,y-sign*(1-n%2)*7,Brushes.Orange,1+3*pulse);
                    }
                    if(active&&s.sample.phase==0&&s.sample.exitTenths>0&&s.sample.gear!=0&&slot==(s.sample.gear<0?'R':(char)('0'+s.sample.gear))){
                        double y=Y(sign*o.depth*.01*(1-s.sample.exitTenths*.001));Line(x-half,y,x+half,y,aqua,4);
                    }
                }
                foreach(int sign in new[]{-1,1}){
                    double y=mid+sign*band;
                    Line(left-half,y,left+w+half,y,Brushes.Goldenrod,id=="channel"?2:1);
                    if(id=="channel")Arrow(Centre(o.width,o.position),y,Centre(o.width,o.position),y+sign*(6+12*pulse),Brushes.Goldenrod);
                }
                if(pattern.Wall!=0){
                    double x=(pattern.Wall<0?left:left+w)-pattern.Wall*dx*.4;
                    Line(x,mid-18,x,mid+18,Brushes.Orange,3);
                    Line(x-pattern.Wall*6,mid-13,x-pattern.Wall*6,mid+13,Brushes.Orange,2);
                }
                void Measure(double x,double y,double a,double b,string key){
                    var color=key=="channel"?Brushes.Goldenrod:id==key?Cyan:soft;
                    d.PushOpacity(key=="channel"||id==key?1:.4);
                    Arrow(x,y,a,b,color);Arrow(a,b,x,y,color);
                    d.Pop();
                }
                double first=OuterEdge(o.width,o.position,columns,-1,o.gateWidth);
                double last=OuterEdge(o.width,o.position,columns,1,o.gateWidth);
                if(o.width<100){
                    var extension=new Pen(soft,1.6){DashStyle=DashStyles.Dot};
                    d.PushOpacity(Hit("position","width")?.9:.55);
                    d.DrawLine(extension,new Point(OuterEdge(100,50,columns,-1,o.gateWidth),PositionY),new Point(first,PositionY));
                    d.DrawLine(extension,new Point(last,PositionY),new Point(OuterEdge(100,50,columns,1,o.gateWidth),PositionY));
                    d.Pop();
                }
                Stops(first,PositionY,last,PositionY,true);
                // Stop before the gate numbers and never cross the gearbox interior.
                double axis=Centre(o.width,o.position);
                var dotted=new Pen(soft,1.25){DashStyle=DashStyles.Dot};
                d.PushOpacity(o.width==100 ? .2 : id=="position" ? .62 : .36);
                double gap=columns%2==0?5:34;
                d.DrawLine(dotted,new Point(axis,PositionY+2),new Point(axis,top-gap));
                if(bottom+gap<mid+199)d.DrawLine(dotted,new Point(axis,bottom+gap),new Point(axis,mid+199));
                d.Pop();
                void Leader(double from,double y,double to,Brush color,bool focus){
                    var pen=new Pen(color,focus?2:1.3);
                    if(!focus)pen.DashStyle=DashStyles.Dot;
                    d.PushOpacity(focus?1:.45);d.DrawLine(pen,new Point(from,y),new Point(to,y));d.Pop();
                }
                double upper=left+w-(pattern.Slots[pattern.Slots.Length-2]=='X'?dx:0);
                double lower=left+w-(pattern.Slots[pattern.Slots.Length-1]=='X'?dx:0);
                Leader(upper+half,mid-det,ZoneX,blue,id=="size");
                Leader(lower+half,mid+1.64*o.zone,ZoneX,red,id=="zone");
                var neutralGuide=new Pen(Brushes.Goldenrod,id=="channel"?2:1.4){DashStyle=DashStyles.Dot};
                d.PushOpacity(id=="channel"?1:.7);
                d.DrawLine(neutralGuide,new Point(left+w+half,mid),new Point(ZoneX,mid));
                d.Pop();
                if(id=="channel")Measure(490,mid-band,490,mid+band,"channel");
                double home=Home(o,o.bias),origin=Home(o,0);
                if(id=="width"||id=="position"){
                    if(id=="width")Line(left,mid,left+w,mid,Amber,2);
                    Arrow(left-7,mid,left-18-8*pulse,mid,Cyan);
                    Arrow(left+w+7,mid,left+w+18+8*pulse,mid,Cyan);
                }else if(id=="depth"){
                    Line(origin,top,origin,bottom,Amber,2);
                    Arrow(home,top+35,home,top+22-12*pulse,Cyan);
                    Arrow(home,bottom-35,home,bottom-22+12*pulse,Cyan);
                }else if(Hit("centre","longitudinal")){
                    bool vertical=id=="longitudinal";
                    foreach(int sign in new[]{-1,1}){
                        double off=sign*(25+10*pulse);
                        double tip=sign*15;
                        Arrow(home+(vertical?0:off),mid+(vertical?off:0),home+(vertical?0:tip),mid+(vertical?tip:0),aqua);
                    }
                }
                bool editing=id=="xTrim";
                if(Math.Abs(home-origin)>.01){
                    d.PushOpacity(editing?.85:.48);
                    d.DrawEllipse(null,dotted,new Point(origin,mid),14,14);
                    d.DrawLine(new Pen(Cyan,1.4){DashStyle=DashStyles.Dot},new Point(origin,mid),new Point(home,mid));
                    d.Pop();
                }
                d.DrawEllipse(null,new Pen(Cyan,editing?3:2),new Point(home,mid),14,14);
                if(editing)foreach(int sign in new[]{-1,1}){
                    double tip=home+sign*24;
                    Line(tip,mid,tip-sign*4,mid-5,Cyan,2);
                    Line(tip,mid,tip-sign*4,mid+5,Cyan,2);
                }
                int gear=s?.mapped??0;
                d.DrawRoundedRectangle(Night,new Pen(mesh,1),new Rect(526,4,112,86),7,7);
                string gearText=!active?"—":s.sample.phase!=0?"…":gear==-1?"R":gear==0?(s.sample.gear==-1&&o.layout==Layout.Shared?"R/6":s.sample.neutral!=0?"N":"—"):gear.ToString();
                Label(gearText,582,47,Amber,gearText=="R/6"?40:64,GearFont);
            }
            var lever=active?new Point((seq?SeqX:TrackCentre)+span*(s.sample.x/65535.0-.5),Y(s.sample.y/32767.5-1))
                            :new Point(seq?SeqX:Home(o,o.bias),mid);
            if(Hit("rpm","hz")){
                // Animate only the preview. The solid marker stays at the measured position.
                double seconds=h.clock.ElapsedMilliseconds*.001;
                double phase=seconds*2*Math.PI*(1+setup.frequency*.022);
                double amplitude=1+o.rpm*.055;
                var echo=new Point(lever.X+amplitude*Math.Sin(phase),lever.Y);
                d.PushOpacity(.55+.4*pulse);
                d.DrawEllipse(null,new Pen(Amber,2){DashStyle=DashStyles.Dot},lever,23,23);
                d.DrawEllipse(null,new Pen(Amber,1.6),echo,15,15);
                d.Pop();
            }
            if(active){
                var p=lever;
                if(seq){d.DrawEllipse(glow,new Pen(glow,7),p,15,15);d.DrawEllipse(Cyan,new Pen(Brushes.White,3),p,11,11);}
                else d.DrawEllipse(Amber,new Pen(Brushes.White,2),p,8,8);
            }
            if(seq)return;
            void Meter(double x,string name,double raw,bool clutch){
                bool valid=raw>=0&&raw<=100;
                double v=valid?raw:0;
                Brush fill=clutch&&v<setup.bite&&!seq?Amber:aqua;
                Label(name,x,232,rail,13);
                if(!clutch&&id=="load")d.DrawRoundedRectangle(null,new Pen(Amber,1+pulse*2),new Rect(x-18,248,36,168),6,6);
                d.DrawRoundedRectangle(ink,new Pen(mesh,1.5),new Rect(x-14,252,28,160),5,5);
                for(int j=0;j<25;j++){
                    double y=406-(j+1)*6;
                    d.DrawRectangle(well,null,new Rect(x-10,y,20,5));
                    double part=Math.Min(1,Math.Max(0,v*.25-j));
                    if(part>0){
                        d.DrawRectangle(fill,null,new Rect(x-10,y+5-5*part,20,5*part));
                        Line(x-9,y+5-5*part,x+9,y+5-5*part,Brushes.LightCyan,.65);
                    }
                }
                for(int j=0;j<=10;j++)Line(x+15,406-15*j,x+(j%5==0?22:19),406-15*j,soft);
                Label(valid?$"{v:0}%":"—",x,434,valid?fill:soft,18);
            }
            d.DrawRoundedRectangle(Night,new Pen(mesh,1),new Rect(ColumnX,4,ColumnWidth,261),6,6);
            d.PushTransform(new TranslateTransform(0,-181));
            var pair=AxisSnapshot.Select(h.axisSample,t,h.clock.Elapsed.Ticks);
            Meter(687,"CLUTCH",pair.clutch,true);Meter(767,"THROTTLE",pair.throttle,false);d.Pop();
            Line(ColumnX+6,33,ColumnX+ColumnWidth-6,33,mesh);
        }
        static readonly Brush mesh=Paint(7,100,115),glow=Paint(4,60,74);
    }
    static FrameworkElement BiteHandle(Canvas stage,Slider model,Guide guide){
        var grip=new Canvas{Width=80,Height=32,Background=Brushes.Transparent};
        var value=Dimension(model,"Clutch bite","%",true,true);value.Width=40;value.FontSize=13;value.Height=17;
        value.Foreground=Cyan;
        Place(grip,value,38,15);
        var drag=new System.Windows.Controls.Primitives.Thumb{Width=36,Height=28,Cursor=System.Windows.Input.Cursors.SizeNS,
            Template=Template("Thumb","<Grid Background='Transparent'><Border Height='5' Background='#FFAA35' CornerRadius='2'/><Ellipse Width='10' Height='10' Fill='#FFAA35' Stroke='White' HorizontalAlignment='Right'/></Grid>")};
        System.Windows.Automation.AutomationProperties.SetName(drag,"Drag clutch threshold vertically");
        Place(grip,new TextBlock{Text="BITE",Foreground=Brushes.White,FontFamily=Display,FontWeight=FontWeights.Bold,FontSize=12,Width=40,TextAlignment=TextAlignment.Center},38,0);
        Place(grip,drag,0,2);Place(stage,grip,669,0);
        void Sync(){Canvas.SetTop(grip,209-model.Value*1.5);drag.IsEnabled=model.IsEnabled;grip.Opacity=model.IsEnabled?1:.4;}
        model.ValueChanged+=(s,e)=>Sync();model.IsEnabledChanged+=(s,e)=>Sync();Sync();
        double grab=0;
        drag.DragStarted+=(s,e)=>grab=System.Windows.Input.Mouse.GetPosition(stage).Y-(225-model.Value*1.5);
        drag.DragDelta+=(s,e)=>{
            if(model.IsEnabled)model.Value=Math.Max(1,Math.Min(100,Math.Round((225+grab-System.Windows.Input.Mouse.GetPosition(stage).Y)/1.5)));
        };
        guide.Watch(grip,"bite","Clutch bite",model);return grip;
    }
 }
}
