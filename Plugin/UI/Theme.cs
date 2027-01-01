// GPL-3.0. Shared presentation primitives for the settings page.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
namespace ShiftLab {
 public sealed partial class PluginSession {
    static FrameworkElement Symbol(string name){
        string path;
        switch(name){
            case "Motor output":path="M1,10 A3,7 0 1 0 7,10 A3,7 0 1 0 1,10 M4,3 H14 Q20,10 14,17 H4 M17,9 H21 V11 H17 M8,6 H14 M8,9 H14 M8,12 H14";break;
            case "Base forces":path="M1,6 L10,2 19,6 10,10 Z M1,10 L10,14 19,10 M1,14 L10,18 19,14";break;
            case "Springs":path="M2,1 H18 M10,1 V3 L3,5 17,7 3,9 17,11 3,13 17,15 10,17 V19 M2,19 H18";break;
            case "Clutch effects":path="M2,10 A8,8 0 1 0 18,10 A8,8 0 1 0 2,10 M7,10 A3,3 0 1 0 13,10 A3,3 0 1 0 7,10 M10,2 V5 M10,15 V18 M2,10 H5 M15,10 H18";break;
            case "Torque lock":path="M3,8 H17 V19 H3 Z M6,8 V5 A4,4 0 0 1 14,5 V8 M10,12 V15";break;
            case "Reverse lockout":path="M2,6 H18 L14,2 M18,6 L14,10 M18,14 H2 L6,10 M2,14 L6,18";break;
            case "Engine vibration":path="M0,10 H4 L7,2 11,18 14,6 17,10 H21";break;
            case "Sequential":path="M5,6 L10,1 15,6 M10,1 V19 M5,14 L10,19 15,14";break;
            default:throw new ArgumentException(nameof(name));
        }
        return new System.Windows.Shapes.Path{Data=Geometry.Parse(path),Stroke=Cyan,StrokeThickness=1.5,StrokeLineJoin=PenLineJoin.Round,
            Stretch=Stretch.Uniform,Width=18,Height=18,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(1,0,1,0)};
    }
    internal static FontFamily HelpFont=>Display;
    static FontFamily Face(string name,string fallback){
        try{return new FontFamily(new Uri("pack://application:,,,/"),"/ShiftLab;component/Assets/Fonts/#"+name+", "+fallback);}
        catch(Exception){return new FontFamily(fallback);}
    }
    static readonly FontFamily Display=Face("Barlow Condensed","Segoe UI"),Body=Display,Digits=Face("DM Mono","Consolas");
    static readonly Brush Amber=BrushFor(255,173,66),Green=BrushFor(111,243,141),Danger=BrushFor(255,92,100);
    static Brush Blueprint(){
        var g=new DrawingGroup();
        using(var d=g.Open()){
            d.DrawRectangle(Night,null,new Rect(0,0,80,80));
            for(int i=0;i<80;i+=16){
                var p=new Pen(i==0?Slate:BrushFor(8,29,40),.85);
                d.DrawLine(p,new Point(i+.5,0),new Point(i+.5,80));
                d.DrawLine(p,new Point(0,i+.5),new Point(80,i+.5));
            }
        }
        var b=new DrawingBrush(g){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,80,80)};
        b.Freeze();return b;
    }
    Button Brand(Panel bar){
        var logo=new Canvas{Width=40,Height=32,Margin=new Thickness(9,3,8,2)};
        var gate=new System.Windows.Shapes.Path{Stroke=Cyan,StrokeThickness=2,Data=Geometry.Parse("M4,4 V28 M18,4 V28 M32,4 V16 H4")};
        logo.Children.Add(gate);
        foreach(int x in new[]{4,18,32})foreach(int y in new[]{4,28})
            if(x!=32||y!=28)Place(logo,new System.Windows.Shapes.Ellipse{Width=7,Height=7,Fill=Cyan},x-3.5,y-3.5);
        var icon=new Grid();
        icon.Children.Add(logo);
        var power=new System.Windows.Shapes.Path{
            Data=Geometry.Parse("M16,3 V15 M9,7 A11,11 0 1 0 23,7"),StrokeThickness=2.6,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            Width=32,Height=32,Stroke=Cyan,Visibility=Visibility.Collapsed};
        icon.Children.Add(power);
        var button=new Button{Content=icon,Cursor=System.Windows.Input.Cursors.Hand,Padding=new Thickness(0),
            Background=Brushes.Transparent,BorderThickness=new Thickness(0),
            Template=Template("Button","<Border Background='Transparent'><ContentPresenter/></Border>")};
        void Paint(){
            bool hover=button.IsMouseOver;
            var color=powerOff?Brushes.SlateGray:Cyan;
            gate.Stroke=color;
            foreach(var child in logo.Children)if(child is System.Windows.Shapes.Ellipse dot)dot.Fill=color;
            logo.Visibility=hover?Visibility.Hidden:Visibility.Visible;
            power.Visibility=hover?Visibility.Visible:Visibility.Collapsed;
            power.Stroke=powerOff?Cyan:Danger;
            string label=powerOff?"Enable ShiftLab and reconnect the AB9 with forces off":"Disable ShiftLab and release the AB9 to other applications";
            button.ToolTip=label;
            System.Windows.Automation.AutomationProperties.SetName(button,label);
        }
        button.MouseEnter+=(s,e)=>Paint();button.MouseLeave+=(s,e)=>Paint();
        button.IsKeyboardFocusedChanged+=(s,e)=>Paint();
        button.IsEnabledChanged+=(s,e)=>Paint();
        button.LostKeyboardFocus+=(s,e)=>Paint();
        Paint();
        bar.Children.Add(button);
        var logoText=new TextBlock{FontFamily=Display,FontSize=25,FontWeight=FontWeights.Bold,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center};
        logoText.Inlines.Add("SHIFTLAB ");
        logoText.Inlines.Add(new System.Windows.Documents.Run("AB9"){Foreground=Cyan});
        bar.Children.Add(logoText);
        bar.Children.Add(new TextBlock{Text=ReleaseCheck.DisplayVersion,Foreground=Brushes.LightSlateGray,FontFamily=Display,FontSize=13,Margin=new Thickness(8,5,12,0),VerticalAlignment=VerticalAlignment.Center});
        return button;
    }
    static void StyleButton(Button b,Brush color=null){
        b.FontFamily=Display;b.FontWeight=FontWeights.Bold;b.FontSize=16;
        b.Background=Night;b.BorderBrush=b.Foreground=color??Brushes.AliceBlue;
        b.Padding=new Thickness(11,6,11,6);b.Margin=new Thickness(4,3,5,3);
        b.Template=Template("Button",@"
        <Border Name='rim' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' CornerRadius='5' Padding='{TemplateBinding Padding}'>
          <ContentPresenter HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' VerticalAlignment='Center'/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='rim' Property='Background' Value='#143B4B'/></Trigger>
          <Trigger Property='IsPressed' Value='True'><Setter TargetName='rim' Property='Opacity' Value='0.65'/></Trigger>
          <Trigger Property='IsEnabled' Value='False'><Setter Property='Foreground' Value='#8497A5'/><Setter TargetName='rim' Property='BorderBrush' Value='#344451'/></Trigger>
        </ControlTemplate.Triggers>");
    }
    static Popup Flyout(Button anchor,StackPanel list){
        list.SetValue(TextBlock.FontFamilyProperty,Display);
        var scroll=new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=390};
        var pop=new Popup{PlacementTarget=anchor,Placement=PlacementMode.Bottom,StaysOpen=false,AllowsTransparency=true,
            Child=new Border{Child=scroll,MinWidth=216,MaxWidth=370,Background=Night,BorderBrush=Cyan,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(5),Padding=new Thickness(5)}};
        anchor.Unloaded+=(s,e)=>pop.IsOpen=false;
        anchor.IsEnabledChanged+=(s,e)=>{if(!anchor.IsEnabled)pop.IsOpen=false;};
        list.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)pop.IsOpen=false;};
        return pop;
    }
    static Button Entry(Panel parent,string name,Action go){
        var b=new Button{Content=name,HorizontalContentAlignment=HorizontalAlignment.Left};
        StyleButton(b);b.BorderBrush=Brushes.Transparent;b.Margin=new Thickness(0);b.Click+=(s,e)=>go();
        parent.Children.Add(b);return b;
    }
    Button Picker(ComboBox model,string label,Action<int> picked,Action starsChanged){
        var b=new Button{MinWidth=102};StyleButton(b);
        System.Windows.Automation.AutomationProperties.SetName(b,label);
        var list=new StackPanel();var pop=Flyout(b,list);
        void Sync()=>b.Content=(model.SelectedItem?.ToString()??"").ToUpperInvariant()+"    ▾";
        Sync();model.SelectionChanged+=(s,e)=>Sync();
        b.SetBinding(UIElement.IsEnabledProperty,new System.Windows.Data.Binding("IsEnabled"){Source=model});
        b.Click+=(s,e)=>{
            list.Children.Clear();
            Action refreshStars=null;
            for(int i=0;i<model.Items.Count;i++){
                int n=i;bool chosen=i==model.SelectedIndex;
                var row=new DockPanel();list.Children.Add(row);
                int bit=Favorites.Bit(n);
                var star=new Button{Width=38,Height=34,VerticalAlignment=VerticalAlignment.Center};
                StyleButton(star);star.FontFamily=new FontFamily("Segoe UI Symbol");
                star.FontSize=20;star.Padding=new Thickness(0);star.Margin=new Thickness(0);
                star.BorderBrush=Brushes.Transparent;
                void DrawStar(){
                    bool on=(favorites&bit)!=0;
                    star.Content=on?"★":"☆";star.Foreground=on?Amber:Brushes.LightSlateGray;
                    bool full=!on&&Favorites.Ids(favorites).Length>=Favorites.Limit;
                    star.IsEnabled=!full;
                    ToolTipService.SetShowOnDisabled(star,true);
                    star.ToolTip=on?"Remove from favourites":full?"Remove a favourite first (maximum five)":"Add to favourites";
                    System.Windows.Automation.AutomationProperties.SetName(star,star.ToolTip+" • "+Layout.Menu[n].Name);
                }
                refreshStars+=DrawStar;DrawStar();star.Click+=(sender,args)=>{
                    CancelPreview();
                    int mask=favorites^bit;
                    System.Threading.Volatile.Write(ref favorites,mask);
                    prefs.Set(Favorites.Key,mask);refreshStars();starsChanged();args.Handled=true;
                };
                DockPanel.SetDock(star,Dock.Right);row.Children.Add(star);
                var option=Entry(row,(chosen?"✓  ":"     ")+model.Items[i],()=>{pop.IsOpen=false;if(!b.IsEnabled)return;if(picked==null)model.SelectedIndex=n;else picked(n);});
                if(chosen)option.Background=Slate;
            }
            pop.IsOpen=true;
        };
        return b;
    }
    Action StatusDisplay(Panel parent){
        var strip=new StackPanel{Margin=new Thickness(11,4,6,6)};parent.Children.Add(strip);
        var row=new DockPanel();strip.Children.Add(row);
        var light=new System.Windows.Shapes.Ellipse{Width=10,Height=10,Margin=new Thickness(0,0,9,0),VerticalAlignment=VerticalAlignment.Center};
        row.Children.Add(light);
        var state=new TextBlock{FontFamily=Display,FontWeight=FontWeights.Bold,FontSize=16,Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap};row.Children.Add(state);
        var info=new TextBlock{FontFamily=Display,FontSize=15,Foreground=BrushFor(155,177,192),TextWrapping=TextWrapping.Wrap};strip.Children.Add(info);
        bool pulse=false;
        void Refresh(){
            var sample=lastSample;
            bool fault=blocked||resetNeeded||visibilityUnsafe||stalled||guideNotice!=""||status.StartsWith("Fault",StringComparison.OrdinalIgnoreCase);
            bool pending=autoPending||handoff!=null||changingMode||recovering;
            bool guiding=sample!=null&&sample.sample.phase!=0&&connected;
            bool normal=connected&&!pending&&!fault&&!guiding&&!cancel&&sample!=null&&settings!=null&&
                sample.layout==settings.o.layout&&guideNotice==""&&clock.ElapsedMilliseconds>=System.Threading.Interlocked.Read(ref noticeUntil);
            bool warning=pending||guiding||normal&&sample.sample.geometryPending!=0;
            light.Fill=fault?Danger:warning?Amber:normal?Cyan:Brushes.SlateGray;
            if(pulse!=pending){
                pulse=pending;
                light.BeginAnimation(UIElement.OpacityProperty,pulse?new DoubleAnimation(.35,1,TimeSpan.FromSeconds(.65)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever}:null);
            }
            string text=CompactStatus();
            int split=text.IndexOf('\n');
            string first=split<0?text:text.Substring(0,split);
            int coords=first.IndexOf("   •   X ",StringComparison.Ordinal);
            if(normal&&coords>=0){
                state.Text=(sample.layout==Layout.Seq?(readOnly?"MONITORING   SEQUENTIAL":"SEQUENTIAL"):(readOnly?"MONITORING":"FULL PATTERN")+"   "+Layout.All[sample.layout].Name)+"    |    "+
                    (readOnly?"Forces off":"FORCE "+sample.sample.gain+"%")+
                    (sample.sample.geometryPending!=0?"    ·    Return to centre to apply":"");
                info.Text=first.Substring(coords+7)+(split<0?"":"   ·   "+text.Substring(split+1));
            }else{
                state.Text=first;info.Text=split<0?"":text.Substring(split+1);
            }
            state.Foreground=fault?Danger:warning?Amber:Brushes.White;
        }
        Refresh();return Refresh;
    }
 }
}
