// GPL-3.0. Visual explanations only. No hardware calls, extra polling or media playback.
using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
namespace ShiftLab {
 public sealed partial class Host {
    sealed class Illustration:FrameworkElement {
        readonly Host h;
        public string Key="";
        public int PreviewShape;
        readonly BitmapSource[] pieces=new BitmapSource[7];
        static BitmapSource Load(string resource){
            using(var stream=typeof(Host).Assembly.GetManifestResourceStream("ShiftLab."+resource+".png"))
                return BitmapFrame.Create(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
        }
        static BitmapSource Cut(BitmapSource source,int x,int y,int width,int height,bool matte=false){
            var cut=new CroppedBitmap(source,new Int32Rect(x,y,width,height));
            if(!matte){cut.Freeze();return cut;}
            // Remove black from the original luminous line art once at startup.
            var img=new FormatConvertedBitmap(cut,PixelFormats.Bgra32,null,0);
            var pixels=new byte[4*width*height];img.CopyPixels(pixels,4*width,0);
            for(int i=0;i<pixels.Length;i+=4)
                pixels[i+3]=Math.Max(pixels[i],Math.Max(pixels[i+1],pixels[i+2]));
            var result=BitmapSource.Create(width,height,96,96,PixelFormats.Pbgra32,null,pixels,width*4);
            result.Freeze();return result;
        }
        public Illustration(Host host){
            h=host;ClipToBounds=true;
            pieces[6]=Load("Detent");var sheet=Load("Parts");
            pieces[0]=Cut(sheet,70,0,885,383);pieces[1]=Cut(sheet,1205,48,866,301);
            pieces[2]=Cut(sheet,246,420,602,275);pieces[3]=Cut(sheet,1120,468,1038,171);
            var old=Load("Mechanisms");int w=old.PixelWidth,k=old.PixelHeight;
            pieces[4]=Cut(old,0,0,w/2,k,true);pieces[5]=Cut(old,w/2,0,w-w/2,k,true);
        }
        protected override void OnRender(DrawingContext d){
            var a=h.settings;if(a==null)return;
            var o=a.o;double t=h.clock.Elapsed.TotalSeconds;
            double wave=Math.Sin(t*3),speed=Math.Abs(Math.Cos(t*3)),pulse=(1+wave)*.5;
            void Part(int i,double x,double y,double width,double height)=>d.DrawImage(pieces[i],new Rect(x,y,width,height));
            void Line(double x,double y,double u,double v,Brush b,double weight=2)=>d.DrawLine(new Pen(b,weight),new Point(x,y),new Point(u,v));
            void Glow(double x,double y,double u,double v,double strength){
                d.PushOpacity(.12+.86*Math.Min(1,strength));Line(x,y,u,v,Amber,2.5);
                d.PushOpacity(.23);Line(x,y,u,v,Amber,8);d.Pop();d.Pop();
            }
            switch(Key){
                case "shapeOverview":{
                    for(int i=0;i<4;i++){
                        double centre=45+90*i;
                        bool selected=o.shape==i;
                        var ink=selected?Cyan:Brushes.LightSteelBlue;
                        if(selected)d.DrawRoundedRectangle(Slate,new Pen(Cyan,1.4),new Rect(centre-42,23,84,124),6,6);
                        foreach(int side in new[]{-1,1}){
                            double x=centre+side*14,reach=i==0?0:i==2?12:20;
                            double cut=i==3&&side<0?5:reach;
                            Line(x,45,x,101-reach,ink,2);
                            Line(x+side*cut,101,centre+side*36,101,ink,2);
                            if(i==1){
                                var curve=new StreamGeometry();
                                using(var c=curve.Open()){
                                    c.BeginFigure(new Point(x,101-reach),false,false);
                                    c.QuadraticBezierTo(new Point(x,101),new Point(x+side*cut,101),true,false);
                                }
                                d.DrawGeometry(null,new Pen(ink,2),curve);
                            }else if(i>1)Line(x,101-reach,x+side*cut,101,ink,2);
                        }
                        var label=new FormattedText(SettingHelp.ShapeNames[i].ToUpperInvariant(),CultureInfo.InvariantCulture,
                            FlowDirection.LeftToRight,new Typeface(Display,FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),15,ink,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                        d.DrawText(label,new Point(centre-label.Width/2,116));
                    }
                    return;
                }
                case "longitudinal":{
                    Line(52,42,308,42,Cyan,2);Line(52,138,308,138,Cyan,2);
                    for(int x=58;x<308;x+=10)Line(x,90,x+4,90,Brushes.SlateGray,1);
                    double phase=t%3.6/1.8;
                    double travel=Math.Max(0,1-(phase%1)*1.5);
                    double y=90+(phase<1?-1:1)*37*travel*travel;
                    d.DrawEllipse(null,new Pen(Cyan,1.6),new Point(180,90),12,12);
                    d.DrawEllipse(Amber,new Pen(Brushes.White,1.6),new Point(180,y),7,7);
                    return;
                }
                case "shape":{
                    double cut=PreviewShape==0?0:PreviewShape==2?46:PreviewShape==3?69:42;
                    foreach(int side in new[]{-1,1}){
                        double x=180+side*53;
                        Line(x,22,x,126-cut,Cyan,4);
                        Line(x+side*cut,126,180+side*151,126,Cyan,4);
                        if(PreviewShape==1){
                            var curve=new StreamGeometry();
                            using(var c=curve.Open()){
                                c.BeginFigure(new Point(x,126-cut),false,false);
                                c.QuadraticBezierTo(new Point(x,126),new Point(x+side*cut,126),true,false);
                            }
                            d.DrawGeometry(null,new Pen(Amber,4),curve);
                        }else if(cut>0)Line(x,126-cut,x+side*cut,126,Amber,4);
                        else {Line(x,105,x,126,Amber,4);Line(x,126,x+side*21,126,Amber,4);}
                    }
                    return;
                }
                case "gateWidth":{
                    double half=29*Math.Min(o.gateWidth,DesignerGeometry.GateLimit(o.width,Layout.All[o.layout].Slots.Length/2))/100.0;
                    for(int j=0;j<3;j++){
                        double cx=75+106*j;
                        Line(cx-half,135,cx+half,135,Cyan,3);
                        foreach(int side in new[]{-1,1}){
                            double x=cx+side*half;
                            Line(x,135,x,45,Cyan,3);
                            Line(x,45,cx+side*48,45,Cyan,3);
                            Glow(x,65,x,129,pulse);
                            Line(x,150,x,166,Amber,3);
                        }
                        Line(cx-half,158,cx+half,158,Amber);
                    }
                    return;
                }
                case "Profile":case "layout":{
                    // Project three translucent drawings onto parallel planes.
                    for(int layer=2;layer>=0;layer--){
                        d.PushTransform(new MatrixTransform(1,.18,-.61,.46,182,50+layer*39));
                        d.DrawRoundedRectangle(Night,new Pen(Cyan,1.6),new Rect(-108,-55,216,110),7,7);
                        for(int i=-90;i<=90;i+=15)Line(i,-54,i,54,Slate,1);
                        for(int i=-45;i<=45;i+=15)Line(-107,i,107,i,Slate,1);
                        var accent=layer==0?Amber:Cyan;
                        int count=layer==0?4:3;
                        Line(-72,0,72,0,accent,4);
                        for(int j=0;j<count;j++){
                            double x=-72+j*144.0/(count-1);
                            Line(x,j==3?0:-37,x,37,accent,4);
                            d.DrawEllipse(accent,null,new Point(x,37),4,5);
                        }
                        d.Pop();
                    }
                    return;
                }
                case "Configure keys…":{
                    d.PushTransform(new MatrixTransform(1,0,-.28,1,24,0));
                    d.DrawRoundedRectangle(Night,new Pen(Cyan,2),new Rect(30,32,306,116),8,8);
                    for(int row=0;row<4;row++)for(int col=0;col<12;col++){
                        if(row==3&&col>3&&col<9)continue;
                        bool hot=row==0&&col<6||row==1&&(col==9||col==10);
                        var key=new Rect(40+col*24+row,42+row*27,row==3&&col==3?139:19,19);
                        d.DrawRoundedRectangle(hot?Amber:Slate,new Pen(hot?Amber:Cyan,1.3),key,3,3);
                        Line(key.Left+2,key.Bottom+3,key.Right-2,key.Bottom+3,hot?Amber:Cyan,1);
                    }
                    d.Pop();return;
                }
                case "speed":{
                    for(int n=0;n<2;n++){
                        double left=35+185*n;
                        Line(left,88,left+110,88,Cyan,3);
                        for(int j=0;j<3;j++){
                            double x=left+55*j;
                            var colour=j==2?(n==0?Amber:Cyan):Brushes.CadetBlue;
                            Line(x,42,x,88,Cyan,3);Line(x,88,x,132,colour,j==2?6:3);
                            if(j==2)d.DrawEllipse(colour,null,new Point(x,132),6,6);
                            var text=new FormattedText(j==2?(n==0?"R":"6"):(2*j+2).ToString(),CultureInfo.InvariantCulture,
                                FlowDirection.LeftToRight,new Typeface(Display,FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),18,colour,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                            d.DrawText(text,new Point(x-text.Width/2,140));
                        }
                    }
                    Line(164,88,201,88,Amber);Line(191,78,201,88,Amber);Line(191,98,201,88,Amber);return;
                }
                case "channel":{
                    double band=1.64*o.channel;
                    d.DrawRectangle(Slate,null,new Rect(45,90-band,274,2*band));
                    foreach(int sign in new[]{-1,1}){
                        double y=90+sign*band;
                        Line(45,y,319,y,Amber,2);
                        for(int j=0;j<3;j++)Line(81+j*101,y,81+j*101,90+sign*77,Cyan,4);
                    }
                    Line(45,90,319,90,Cyan,1);
                    d.DrawEllipse(Cyan,new Pen(Brushes.White,2),new Point(182,90),7,7);return;
                }

                case "visibility":{
                    // Stylised device and visibility indicator.
                    var pen=new Pen(Cyan,2);
                    d.DrawRoundedRectangle(Night,pen,new Rect(42,82,105,56),7,7);
                    d.DrawRoundedRectangle(Slate,pen,new Rect(53,75,83,12),4,4);
                    Line(94,73,94,43,Cyan,6);d.DrawEllipse(Slate,pen,new Point(94,37),13,13);
                    for(int j=0;j<7;j++)Line(61+j*11,105,61+j*11,122,Brushes.CadetBlue,2);
                    for(int j=0;j<6;j++)Line(154+j*8,101,158+j*8,101,Brushes.CadetBlue,2);
                    for(int j=0;j<36;j++){
                        double Edge(int k)=>Math.Sin(k*Math.PI/36)*34;
                        foreach(int sign in new[]{-1,1})Line(205+4*j,101+sign*Edge(j),209+4*j,101+sign*Edge(j+1),Cyan);
                    }
                    d.DrawEllipse(null,pen,new Point(277,101),20,20);
                    d.DrawEllipse(Cyan,null,new Point(277,101),7,7);
                    if(h.visibilityState==11)Line(228,56,326,146,Amber,4);
                    return;
                }
                case "damper":
                    double head=147+wave*26;
                    Part(0,-3,34,266,115);
                    for(int i=-1;i<=1;i++){
                        double Y(double f)=>92+15*i+Math.Sin(f*6-t*2)*4;
                        for(int j=0;j<18;j++){
                            double f=j/18.0,g=(j+1)/18.0;
                            Glow(88+(head-88)*f,Y(f),88+(head-88)*g,Y(g),speed*(.38+o.damper*.006));
                        }
                    }
                    Part(1,head-9,52,195,79);return;
                case "friction":
                    Part(3,13+wave*22,62,340,56);
                    d.PushOpacity(.65+.35*pulse);Part(2,91,5,183,81);
                    d.PushTransform(new ScaleTransform(1,-1,0,90));Part(2,91,5,183,81);d.Pop();d.Pop();
                    foreach(int y in new[]{70,110})Glow(120,y,244,y,speed*(.35+.0065*o.friction));
                    return;
                case "inertia":
                    Part(3,14+wave*16,111,337,53);
                    double mass=182+Math.Sin(t*3-.35-o.inertia*.009)*29;
                    d.DrawRoundedRectangle(Slate,new Pen(Cyan,2),new Rect(mass-83,52,166,72),7,7);
                    for(int j=-3;j<=3;j++)Line(mass+20*j-10,117,mass+20*j+10,59,Cyan,1);
                    foreach(int side in new[]{-1,1})d.DrawEllipse(Night,new Pen(Cyan,2),new Point(mass+side*71,88),6,6);
                    Glow(182,38,182+wave*50,38,Math.Abs(wave));return;
                case "engage":case "gain":case "seqGain":{
                    double power=o.gain*.01;
                    var rim=new Pen(Cyan,1.5);var fine=new Pen(Brushes.CadetBlue,1);
                    d.DrawRoundedRectangle(Slate,rim,new Rect(51,32,205,116),16,16);
                    for(int k=0;k<5;k++){
                        double x=29+k*5;
                        d.DrawEllipse(Night,fine,new Point(x+23,90),25,53);
                        d.DrawEllipse(null,rim,new Point(229+k*6,90),25,56);
                    }
                    for(int k=0;k<3;k++){
                        Line(57,33+k*4,231,33+k*4,Cyan,1);
                        Line(57,147-k*4,231,147-k*4,Cyan,1);
                    }
                    d.DrawRoundedRectangle(Night,rim,new Rect(74,72,174,36),9,9);
                    for(int j=0;j<6;j++)Line(81,78+5*j,231,78+5*j,Brushes.CadetBlue,1);
                    d.DrawEllipse(Slate,rim,new Point(244,90),11,19);
                    d.DrawRectangle(Night,rim,new Rect(244,82,97,16));
                    d.DrawEllipse(Slate,rim,new Point(341,90),4,8);
                    Line(250,86,338,86,Cyan,1);
                    foreach(int sign in new[]{-1,1}){
                        for(int i=0;i<26;i++){
                            double x=83+i*5.6,y=90+sign*33;
                            d.DrawEllipse(null,fine,new Point(x,y),3.7,10);
                            if(power>0)Glow(x-1,y-8,x+1,y+8,power*(.66+.34*pulse));
                        }
                    }
                    if(power>0){
                        Point Arc(double q)=>new Point(299+19*Math.Cos(q),90+52*Math.Sin(q));
                        double end=1.4+power*4.1;
                        for(int k=0;k<36;k++)d.DrawLine(new Pen(Amber,2.4),Arc(.24+end*k/36),Arc(.24+end*(k+1)/36));
                        Point tip=Arc(.24+end),back=Arc(.24+end-.22);
                        Vector normal=tip-back;normal.Normalize();
                        foreach(int dir in new[]{-1,1})Line(tip.X,tip.Y,tip.X-10*normal.X+dir*5*normal.Y,tip.Y-10*normal.Y-dir*5*normal.X,Amber,2.5);
                    }
                    return;
                }
                case "pollMs":{
                    double Yat(double x)=>90+42*Math.Sin(.043*x-t*1.8)+13*Math.Sin(.086*x-t*3.6);
                    Line(18,90,346,90,Brushes.CadetBlue,1);
                    for(int x=18;x<346;x+=4)Line(x,Yat(x),x+4,Yat(x+4),Cyan);
                    for(int x=18;x<=346;x+=6*Math.Max(1,a.delay)){
                        Line(x,90,x,Yat(x),Brushes.CadetBlue,1);
                        d.DrawEllipse(Amber,null,new Point(x,Yat(x)),2.8,2.8);
                    }
                    return;
                }
                case "rpm":case "hz":case "influence":{
                    // Slow motion. Only vary the parameter being demonstrated.
                    bool sweep=Key=="influence";
                    double rev=.55-.45*Math.Cos(t*.95);
                    double phase=Key=="hz"?t*(3+a.frequency*.06):sweep?5*t-2.75*Math.Sin(t*.95):7*t;
                    double travel=Key=="rpm"?26*o.rpm*.01:sweep?24*(1-(1-rev)*a.influence*.01):17;
                    double piston=118+Math.Sin(phase)*travel;
                    Part(0,20,35,300,122);
                    Part(1,piston,52,215,86);
                    if(sweep){
                        Point Tick(double fraction,double r)=>new Point(184+Math.Sin((fraction-.5)*2.1)*r,65-Math.Cos((fraction-.5)*2.1)*r);
                        for(int j=0;j<=20;j++)d.DrawLine(new Pen(j>16?Danger:Cyan,2),Tick(j*.05,49),Tick(j*.05,56));
                        d.DrawLine(new Pen(Amber,3),new Point(184,65),Tick(rev,46));
                        d.DrawEllipse(Amber,null,new Point(184,65),4,4);
                    }
                    if(sweep)return;
                    for(int i=0;i<88;i++){
                        double Level(int n)=>155+Math.Sin(n*(Key=="hz"?.11+a.frequency*.002:.24)-phase)*travel*.64;
                        Line(48+i*3,Level(i),51+i*3,Level(i+1),Amber,1.7);
                    }
                    return;
                }
                case "size":case "seqSize":
                    Part(6,0,29,365,122);Glow(171,129,193,129,pulse);return;
                case "detent":case "seqDetent":case "resistance":case "seqDrag":{
                    bool cross=Key=="resistance"||Key=="seqDrag";
                    double amount=(cross?o.resistance:o.detent)*.01;
                    double off=cross?85*(1-pulse):wave*(1-speed)*19*(1-.65*amount);
                    double recess=182+off;
                    double Surface(double u)=>108+22*Math.Pow(Math.Max(0,1-u*u/1024),2);
                    double ball=Surface(off)-13;
                    for(int j=0;j<2;j++){
                        Line(29,108+j*8,recess-32,108+j*8,Cyan);
                        Line(recess+32,108+j*8,335,108+j*8,Cyan);
                        for(int n=-32;n<32;n+=2)Line(recess+n,Surface(n)+j*8,recess+n+2,Surface(n+2)+j*8,Cyan);
                    }
                    for(int n=0;n<14;n++)Line(33+n*21+off%21,153,44+n*21+off%21,143,Brushes.CadetBlue,1);
                    Line(29,155,335,155,Cyan);
                    Line(153,20,211,20,Cyan);Line(153,20,153,88,Cyan);Line(211,20,211,88,Cyan);
                    for(int n=0;n<12;n++){
                        double pitch=(ball-37)/12;
                        double X(int i)=>182+(i==0||i==12?0:i%2==0?-16:16);
                        Line(X(n),21+n*pitch,X(n+1),21+(n+1)*pitch,Cyan,1.8);
                    }
                    d.DrawEllipse(Slate,new Pen(Cyan,2),new Point(182,ball),14,14);
                    d.DrawEllipse(Cyan,null,new Point(177,ball-5),3,3);
                    Glow(174,ball+14,190,ball+14,.16+.84*amount*(cross?1-pulse:speed));
                    double dir=cross?1:off>0?-1:1;
                    double tip=182+dir*(23+amount*32);
                    Brush ink=cross?Amber:Green;
                    Line(182,167,tip,167,ink);foreach(int j in new[]{-1,1})Line(tip,167,tip-dir*7,167+j*5,ink);
                    return;
                }
                case "torque":case "retention":case "load":{
                    Line(52,50,295,50,Cyan,3);Line(52,126,295,126,Cyan,3);Line(295,50,295,126,Cyan,3);
                    d.DrawEllipse(Slate,new Pen(Cyan,3),new Point(261,88),20,20);
                    double strength=Math.Min(100,o.retention+(Key=="load"?o.load*pulse:0))*.01;
                    d.PushOpacity(.35+.65*strength);
                    for(int j=0;j<3;j++){
                        double x=125+32*j+10*pulse;
                        foreach(int dir in new[]{-1,1})Line(x,88+dir*(8+strength*12),x+10+strength*10,88,Green,2+strength*3);
                    }
                    d.Pop();return;
                }
                case "grind":case "push":case "zone":case "bite":case "grindRpm":{
                    bool pitch=Key=="grindRpm",impact=Key=="grind";
                    double rate=Profiles.GrindHz(o.grindRpm);
                    double phase=t*(pitch?3+rate*.14:13);
                    double force=impact?o.grind*.01:.6;
                    double gap=pitch||impact?0:22*Math.Pow(1-pulse,2);
                    double buzz=Math.Sin(phase)*force*6;
                    double y=pitch?4:15;
                    Part(4,30-gap,y+buzz,150,152);Part(5,Key=="zone"?183:183+gap,Key=="zone"?y:y-buzz,150,152);
                    foreach(int dir in new[]{-1,1}){
                        if(Key=="zone"&&dir>0)continue;
                        Glow(182+dir*(6+gap),y+42,182+dir*(6+gap),y+110,force*(.7+.3*Math.Cos(phase)));
                        if(!pitch&&!impact){
                            double x=182+dir*(18+gap);
                            Line(x,26,x+dir*28,26,Amber,2);
                            foreach(int side in new[]{-1,1})Line(x+dir*28,26,x+dir*20,26+side*6,Amber);
                        }
                    }
                    if(pitch){
                        double Ywave(int j)=>154+13*Math.Sin(j*rate*.004-phase);
                        for(int j=0;j<150;j++)Line(32+2*j,Ywave(j),34+2*j,Ywave(j+1),Amber,1.8);
                    }
                    return;
                }
                case "position":case "xTrim":{
                    bool shift=Key=="position";
                    var slots=Layout.All[o.layout].Slots;
                    int columns=slots.Length/2;
                    // For the position example leave some free travel even at full width.
                    double span=shift?Math.Min(222,3*o.width):3*o.width;
                    double offset=shift?(1+Math.Sin(t*1.6))*.5:o.position*.01;
                    double origin=32+(300-span)*offset;
                    double pitch=span/(columns-1);
                    var bounds=new Pen(Brushes.CadetBlue,1){DashStyle=DashStyles.Dash};
                    d.DrawRoundedRectangle(null,bounds,new Rect(20,17,324,146),5,5);
                    Line(origin,90,origin+span,90,Cyan,3);
                    for(int k=0;k<slots.Length;k++){
                        if(slots[k]=='X')continue;
                        double u=origin+k/2*pitch,v=k%2==0?38:142;
                        Line(u,90,u,v,Cyan,3);
                        d.DrawEllipse(Night,new Pen(Cyan,1.5),new Point(u,v),4,4);
                    }
                    double rest=origin+slots.IndexOf('3')/2*pitch;
                    if(shift){
                        Line(32,27,origin,27,Amber,1.5);
                        Line(origin+span,27,332,27,Amber,1.5);
                    }else{
                        d.DrawLine(bounds,new Point(rest,21),new Point(rest,159));
                        double marker=rest+span*.15*Math.Sin(t*1.6);
                        Line(rest,90,marker,90,Amber,3);
                        d.DrawEllipse(Amber,new Pen(Brushes.White,1.5),new Point(marker,90),7,7);
                    }
                    return;
                }
                default:
                    if(o.layout==Layout.Seq){
                        Line(180,24,180,152,Cyan,5);Line(140,90,220,90,Amber);
                        d.DrawEllipse(Cyan,new Pen(Brushes.White,2),new Point(180,90+(Key==""?0:wave*58)),9,9);return;
                    }
                    var layout=Layout.All[o.layout];int cols=layout.Slots.Length/2;
                    double stride=244.0/(cols-1);
                    Line(60,90,304,90,Key=="width"?Amber:Cyan,3);
                    for(int j=0;j<layout.Slots.Length;j++){
                        if(layout.Slots[j]=='X')continue;
                        double x=60+(j/2)*stride,y=j%2==0?29:151;
                        if(layout.Slots[j]=='R'&&(Key=="reverseSpeed"||Key=="reverseLock")){
                            double join=90+Math.Sign(y-90)*8;
                            Line(x,90,x,join,Cyan,3);
                            d.PushOpacity(.55+.2*wave);
                            Line(x,join,x,y,Brushes.IndianRed,12);
                            d.Pop();
                        }else Line(x,90,x,y,Key=="depth"&&"34".Contains(layout.Slots[j].ToString())?Amber:Cyan,3);
                        d.DrawEllipse(Night,new Pen(Cyan,2),new Point(x,y),5,5);
                    }
                    bool vertical=Key=="depth";
                    double home=60+stride*(layout.Slots.IndexOf('3')/2);
                    d.DrawEllipse(Cyan,new Pen(Brushes.White,2),(Key=="reverseSpeed"||Key=="reverseLock")?new Point(home,90):vertical?new Point(home,90+wave*45):new Point(182+wave*100,90),7,7);
                    return;
            }
        }
    }
 }
}
