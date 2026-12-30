// GPL-3.0. Presentation only. No device or telemetry writes from previews.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;

namespace ShiftLab {
 public sealed partial class Host {
    // Only fixed, assembly-owned markup. No profile or user input is parsed as XAML.
    static ControlTemplate Template(string type,string markup){
        return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='"+type+"'>"+markup+"</ControlTemplate>");
    }
    static ControlTemplate SwitchSkin()=>Template("CheckBox",@"
      <StackPanel Orientation='Horizontal' Background='Transparent'>
        <Border Name='rail' Width='40' Height='19' CornerRadius='10' Background='#344857' BorderThickness='1' BorderBrush='#8AABBA'>
          <Ellipse Name='knob' Fill='White' Width='13' Height='13' Margin='2' HorizontalAlignment='Left'/>
        </Border>
        <ContentPresenter Margin='7,0,0,0' VerticalAlignment='Center'/>
      </StackPanel>
      <ControlTemplate.Triggers>
        <Trigger Property='IsChecked' Value='True'>
          <Setter TargetName='rail' Property='Background' Value='#009BA6'/>
          <Setter TargetName='rail' Property='BorderBrush' Value='#34F2F3'/>
          <Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/>
        </Trigger>
      </ControlTemplate.Triggers>");
    static ControlTemplate RailSkin(bool motor=false){var xml=@"
      <Grid Height='22' Background='Transparent'>
        <Grid.Resources>
          <ControlTemplate TargetType='RepeatButton' x:Key='bar' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
            <Grid Background='Transparent'><Border Height='2' CornerRadius='1' Background='{TemplateBinding Background}'/></Grid>
          </ControlTemplate>
        </Grid.Resources>
        <Track Name='PART_Track'>
          <Track.DecreaseRepeatButton><RepeatButton Focusable='False' Command='Slider.DecreaseLarge' Background='#21DCE6' Template='{StaticResource bar}'/></Track.DecreaseRepeatButton>
          <Track.Thumb><Thumb Name='grip' Width='19' Height='20' Focusable='False' Background='#13BDC9'>
            <Thumb.Template><ControlTemplate TargetType='Thumb'>
              <Grid>
                <Ellipse Name='halo' Fill='#5521DCE6' Visibility='Hidden'/>
                <Ellipse Width='14' Height='14' Stroke='White' Fill='{TemplateBinding Background}'/>
              </Grid>
              <ControlTemplate.Triggers>
                <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='halo' Property='Visibility' Value='Visible'/></Trigger>
                <Trigger Property='IsDragging' Value='True'><Setter TargetName='halo' Property='Visibility' Value='Visible'/></Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate></Thumb.Template>
          </Thumb></Track.Thumb>
          <Track.IncreaseRepeatButton><RepeatButton Focusable='False' Command='Slider.IncreaseLarge' Background='#608093' Template='{StaticResource bar}'/></Track.IncreaseRepeatButton>
        </Track>
      </Grid>
      <ControlTemplate.Triggers>
        <Trigger Property='IsKeyboardFocusWithin' Value='True'>
          <Setter TargetName='grip' Property='Background' Value='#FFAD42'/>
        </Trigger>
      </ControlTemplate.Triggers>";

        return Template("Slider",motor?xml.Replace("#21DCE6","#FFAD42").Replace("#13BDC9","#FFAD42").Replace("#5521DCE6","#55FFAD42").Replace("Height='2'","Height='6'").Replace("Radius='1'","Radius='3'"):xml);
    }
    static readonly Brush Cyan=BrushFor(41,231,239),Night=BrushFor(3,15,25),Slate=BrushFor(12,37,51);
    static Brush BrushFor(byte r,byte g,byte b){
        var brush=new SolidColorBrush(Color.FromRgb(r,g,b));brush.Freeze();return brush;
    }
    static void Place(Canvas canvas,FrameworkElement item,double x,double y){
        Canvas.SetTop(item,y);Canvas.SetLeft(item,x);canvas.Children.Add(item);
    }
    // Slider owns range, snapping, interlocks and publication, even for inline dimensions.
    static TextBox Dimension(Slider slider,string label,string unit,bool vertical=false,bool typeOnly=false){
        var field=new TextBox{Background=Brushes.Transparent,Foreground=Cyan,BorderBrush=Cyan,BorderThickness=new Thickness(0),
            FontFamily=Display,FontWeight=FontWeights.Bold,FontSize=15,Width=unit==" km/h"?80:56,Height=24,Padding=new Thickness(0),
            VerticalContentAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center,Cursor=typeOnly?Cursors.Hand:vertical?Cursors.SizeNS:Cursors.SizeWE,
            IsReadOnly=true,Focusable=true};
        field.Template=Template("TextBox","<Border Background='{TemplateBinding Background}'><ScrollViewer Name='PART_ContentHost' VerticalAlignment='Center' HorizontalScrollBarVisibility='Hidden' VerticalScrollBarVisibility='Hidden'/></Border>");
        System.Windows.Automation.AutomationProperties.SetName(field,label);
        field.SetBinding(UIElement.IsEnabledProperty,new System.Windows.Data.Binding("IsEnabled"){Source=slider});
        Point origin=default;double start=0;bool dragging=false;
        void Sync(){field.Text=(slider.Minimum<0&&slider.Value>0?"+":"")+Math.Round(slider.Value)+unit;}
        void Finish(bool save){
            if(field.IsReadOnly)return;
            if(save&&field.IsEnabled&&int.TryParse(field.Text,out var n)&&n>=slider.Minimum&&n<=slider.Maximum)
                slider.Value=n;
            field.IsReadOnly=true;field.Cursor=typeOnly?Cursors.Hand:vertical?Cursors.SizeNS:Cursors.SizeWE;Sync();
        }
        slider.ValueChanged+=(s,e)=>Sync();Sync();
        field.PreviewMouseLeftButtonDown+=(s,e)=>{
            if(!field.IsReadOnly)return;
            e.Handled=true;field.Focus();origin=e.GetPosition(field);start=slider.Value;dragging=false;field.CaptureMouse();
        };
        field.PreviewMouseMove+=(s,e)=>{
            if(typeOnly||!field.IsMouseCaptured||!field.IsReadOnly||e.LeftButton!=MouseButtonState.Pressed)return;
            var delta=e.GetPosition(field)-origin;double dx=vertical?delta.Y:delta.X;
            if(Math.Abs(dx)>4)dragging=true;
            if(dragging)slider.Value=Math.Max(slider.Minimum,Math.Min(slider.Maximum,start+Math.Round(dx/4)));
        };
        void Edit(){field.IsReadOnly=false;field.Cursor=Cursors.IBeam;field.Text=Math.Round(slider.Value).ToString();field.SelectAll();}
        field.PreviewMouseLeftButtonUp+=(s,e)=>{
            if(!field.IsMouseCaptured||!field.IsReadOnly)return;
            field.ReleaseMouseCapture();e.Handled=true;if(!dragging)Edit();
        };
        field.LostKeyboardFocus+=(s,e)=>Finish(true);
        field.PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Enter){if(field.IsReadOnly)Edit();else Finish(true);e.Handled=true;}
            if(e.Key==Key.Escape){Finish(false);e.Handled=true;}
        };
        return field;
    }
    sealed class Guide:Grid {
        readonly Diagram map;
        readonly Host host;
        readonly TextBlock section,caption,copy,defaults;
        string DefaultText(string key){
            if(key=="shape"||key=="shapeOverview")return SettingHelp.ShapeNames[Profiles.Fields["entranceShape"].Initial];
            if(key=="pollMs")return Preferences.DefaultPoll+" ms";
            if(key=="xTrim")return Preferences.DefaultTrim+"%";
            if(!Profiles.Fields.TryGetValue(key,out var field))return "";
            int n=field.Initial;
            switch(key){
                case "layout":return Layout.All[n].Name;
                case "reverseLock":case "push":case "torque":case "vibration":return n==1?"ON":"OFF";
                case "speed":case "reverseSpeed":return n+" km/h";
                case "hz":return n+" Hz";
                case "grindRpm":return Profiles.GrindHz(n)+" Hz";
                default:return n+"%";
            }
        }
        public string DeviceHint="",DeviceStatus="";
        static string Section(string key){
            switch(key){
                case "shape":return "GATE ENTRANCE SHAPE";
                case "gain":case "seqGain":case "pollMs":return "MOTOR OUTPUT";
                case "damper":case "friction":case "inertia":return "BASE FORCES";
                case "seqCentre":case "seqDrag":case "seqDetent":case "centre":case "longitudinal":case "detent":case "resistance":return "SPRINGS";
                case "grind":case "grindRpm":return "CLUTCH EFFECTS";
                case "load":case "retention":return "TORQUE LOCK";
                case "speed":case "reverseSpeed":return "REVERSE LOCKOUT";
                case "rpm":case "hz":case "influence":return "ENGINE VIBRATION";
                case "visibility":return "DEVICE";
                case "layout":case "Profile":case "engage":case "Configure keys…":return "SESSION";
                case "push":case "reverseLock":case "torque":return "";
                default:return key.StartsWith("seq")?"SEQUENTIAL":"GEARBOX GEOMETRY";
            }
        }
        readonly Illustration art;
        FrameworkElement watched;
        Func<bool> enabled;
        string id="",title="",last="";
        public Guide(Diagram diagram,Host h){
            map=diagram;host=h;Width=816;Height=252;
            Children.Add(new Border{Height=1,Background=BrushFor(22,79,89),VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(12,0,14,0)});
            art=new Illustration(h){Width=365,Height=180};
            Children.Add(new Viewbox{Stretch=Stretch.Uniform,ClipToBounds=false,HorizontalAlignment=HorizontalAlignment.Left,Width=492,Height=248,Child=art});
            var words=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(508,0,5,0)};
            section=new TextBlock{FontFamily=Display,FontWeight=FontWeights.Bold,FontSize=13,Foreground=Cyan};
            caption=new TextBlock{FontFamily=Display,FontWeight=FontWeights.Bold,FontSize=18,Foreground=Amber};
            copy=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Brushes.AliceBlue,FontFamily=Display,FontWeight=FontWeights.Normal,FontSize=16,Margin=new Thickness(0,6,0,0)};
            words.Children.Add(section);words.Children.Add(caption);words.Children.Add(copy);
            defaults=new TextBlock{FontFamily=Display,FontSize=15,FontWeight=FontWeights.Bold,Foreground=Brushes.LightSlateGray,Margin=new Thickness(0,7,0,0)};
            words.Children.Add(defaults);Children.Add(words);
            Show("","");
        }
        public event Action<string> Highlight;
        void Show(string key,string text){
            string value=DefaultText(key);
            defaults.Visibility=value==""?Visibility.Collapsed:Visibility.Visible;
            defaults.Inlines.Clear();
            if(value!=""){
                defaults.Inlines.Add(new System.Windows.Documents.Run("DEFAULT   "));
                defaults.Inlines.Add(new System.Windows.Documents.Run(value){Foreground=Cyan});
            }
            if(key=="seqDamper"||key=="seqFriction"||key=="seqInertia")key=key.Substring(3).ToLowerInvariant();
            Visibility=key==""?Visibility.Hidden:Visibility.Visible;
            id=key=="vibration"?"rpm":key;title=text;map.FocusId=id;art.Key=id;Highlight?.Invoke(id);
            last=null;Tick();
        }
        bool hStopping()=>host.Busy&&!host.readOnly||host.autoPending||host.changingMode||host.transferring||host.queued!=null||host.handoff!=null;
        string Description(){
            if(id=="visibility")return DeviceHint;
            if(id=="shapeOverview"||id=="shape"){
                if(id=="shape"&&art.PreviewShape!=3)return SettingHelp.Shapes[art.PreviewShape];
                int pct=host.lastSample?.sample.crossPercent??0;
                if(pct<=0)pct=crossBias.Value;
                string ratio=pct>0&&pct<100?pct+"/"+(100-pct):"";
                if(id=="shapeOverview")return "Standard keeps square corners. Round softens them. Angled uses straight bevels. Dynamic favours diagonal shifts"+(ratio==""?".":" ("+ratio+").");
                return (ratio==""?"":"Divider bias "+ratio+". ")+SettingHelp.Shapes[3];
            }
            if(enabled!=null&&!enabled()){
                switch(id){
                    case "position":if(host.settings?.o.width==100)return "Reduce width below 100% to move the gearbox sideways.";break;
                    case "layout":return "Wait for monitoring or a settled pattern before changing layout.";
                    case "Configure keys…":return "Wait for monitoring or a settled pattern before configuring keys.";
                    case "engage":return host.Busy&&!host.readOnly?"Output is already active. Stop output before re-centring.":"Wait for live input monitoring in Flight Base mode. Check the status above for any device fault.";
                    case "reverseSpeed":return "Switch on Reverse lock to set the speed threshold.";
                    case "bite":return "Enable Clutch effects or Torque lock to set clutch bite.";
                    case "zone":case "grind":case "grindRpm":return "Switch on Clutch effects to adjust this value.";
                    case "retention":case "load":return "Switch on Torque lock to adjust this value.";
                    case "rpm":case "hz":case "influence":return "Switch on Engine vibration to adjust this value.";
                }
                return "Wait for centring or recovery to finish before changing geometry.";
            }
            switch(id){
                case "engage":return hStopping()?"Stop force output and cancel pending engagement or recovery.":"The lever may move out of gear and across neutral during centring. Keep clear. Actual force may exceed the requested gain. Forces continue outside SimHub until stopped.\n\nMap a button or key in SimHub’s Controls and events menu.";
                case "layout":return "Selecting a different layout while active releases the forces and automatically re-centres. Keep clear. In monitoring, forces stay off.";
                case "bite":return "Drag the orange line up or down, or click its percentage to type. Press the clutch to this point to release pushback and torque lock.";
                case "seqThrow":return SettingHelp.Copy[id]+" Drag either end stop or click the value to type. Changes apply on return to centre.";
                case "seqSize":case "seqReset":return SettingHelp.Copy[id]+" Drag the handle vertically or click the value to type. Changes apply on return to centre.";
                default:return SettingHelp.Copy.TryGetValue(id,out var description)?description:
                    "Hover over a setting to explore it. Drag a cyan value sideways, or click and type. Enter applies your edit. Esc cancels it.";
            }
        }
        public void Changed()=>art.InvalidateVisual();
        public void Tick(){
            if(id=="")return;art.InvalidateVisual();
            var message=Description();
            if((host.axisSample==null&&(id=="grind"||id=="grindRpm"||id=="retention"||id=="load"))||id=="speed"||id=="reverseLock"||id=="reverseSpeed")
                message+=" Requires game telemetry to test.";
            var token=id=="visibility"?DeviceStatus+message:message;
            if(token==last)return;last=token;
            section.Text=Section(id);
            section.Visibility=section.Text==""||section.Text==title.ToUpperInvariant()?Visibility.Collapsed:Visibility.Visible;
            caption.Text=id=="engage"&&hStopping()?"STOP FORCES":id=="visibility"?"DIRECTINPUT • "+DeviceStatus.ToUpperInvariant():title.ToUpperInvariant();copy.Foreground=id=="engage"&&!hStopping()&&enabled?.Invoke()==true?Amber:Brushes.AliceBlue;copy.Text=message;
        }
        public void WatchShape(Button row,int shape,string name){
            row.MouseEnter+=(s,e)=>art.PreviewShape=shape;
            Watch(row,"shape",name);
        }
        public void Watch(FrameworkElement row,string key,string name,FrameworkElement control=null){
            row.MouseEnter+=(s,e)=>{watched=row;enabled=()=>(control??row).IsEnabled;Show(key,name);};
            void Leave(){if(watched!=row||row.IsMouseCaptureWithin||row.IsMouseOver)return;watched=null;enabled=null;Show("","");}
            row.MouseLeave+=(s,e)=>Leave();
            row.LostMouseCapture+=(s,e)=>Leave();
            row.IsEnabledChanged+=(s,e)=>row.Opacity=row.IsEnabled?1:.43;
        }
    }
 }
}
