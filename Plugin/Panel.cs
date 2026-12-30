// GPL-3.0. UI actions publish immutable settings to the polling worker.
using System;
using static ShiftLab.DesignerGeometry;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SimHub.Plugins;

namespace ShiftLab {
 public sealed partial class Host {
    Control savedPanel;
    public Control GetWPFSettingsControl(PluginManager manager){
        if(savedPanel!=null)return savedPanel;
        var root=new DockPanel{Background=Blueprint(),VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(6)};
        root.SetValue(TextBlock.FontFamilyProperty,Body);
        var head=new StackPanel();
        DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);
        TextBlock Text(Panel p,string text,int size=14){
            var t=new TextBlock{Foreground=Brushes.AliceBlue,Text=text,TextWrapping=TextWrapping.Wrap,FontSize=size,Margin=new Thickness(2,4,2,4)};
            p.Children.Add(t);return t;
        }
        var header=new DockPanel();
        var actions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
        DockPanel.SetDock(actions,Dock.Right);header.Children.Add(actions);
        var titleRow=new WrapPanel();header.Children.Add(titleRow);
        var headerRows=new StackPanel();
        headerRows.Children.Add(header);
        head.Children.Add(new Border{Child=headerRows,BorderBrush=BrushFor(18,137,154),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),Padding=new Thickness(6),Background=Night});
        var powerButton=Brand(titleRow);
        int brandItems=titleRow.Children.Count;
        var paused=Text(headerRows,"",14);
        paused.Margin=new Thickness(11,6,8,7);
        paused.Foreground=Brushes.LightSteelBlue;
        paused.Visibility=Visibility.Collapsed;
        var notice=new TextBlock{FontSize=14,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(7,5,2,0)};
        var updateRow=new Border{Child=notice,Margin=new Thickness(2,5,2,0),
            BorderThickness=new Thickness(0,1,0,0),BorderBrush=BrushFor(30,76,89),Visibility=Visibility.Collapsed};
        headerRows.Children.Add(updateRow);
        bool checking=false;
        async void ShowRelease(){
            if(Suspended||checking||!root.IsLoaded||!root.IsVisible)return;
            checking=true;
            try{
                var tag=await System.Threading.Tasks.Task.Run(ReleaseCheck.Check);
                notice.Inlines.Clear();
                updateRow.Visibility=Visibility.Collapsed;
                if(tag==null||Suspended)return;
                var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(
                    tag.Substring(1)+" available · View release ↗")){Foreground=Brushes.Turquoise};
                link.Click+=(sender,args)=>{
                    try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                        ReleaseCheck.Link(tag)){UseShellExecute=true});}catch(Exception){}
                };
                notice.Inlines.Add(link);
                updateRow.Visibility=Visibility.Visible;
            }catch(Exception){} // A failed check must never interrupt SimHub.
            finally{checking=false;}
        }
        root.IsVisibleChanged+=(s,e)=>ShowRelease();
        
        Button Btn(Panel p,string name,Action action,bool stop=false){
            var b=new Button{Content=name.ToUpperInvariant(),Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,3,6,3)};
            StyleButton(b,stop?Danger:null);
            b.Click+=(s,e)=>{try{action();}catch(Exception ex){status=ex.Message;}};p.Children.Add(b);return b;
        }
        
        
        var statusPanel=new StackPanel{Background=Brushes.Transparent,Margin=new Thickness(0,4,0,4)};
        var leftPane=new DockPanel();
        DockPanel.SetDock(statusPanel,Dock.Top);
        leftPane.Children.Add(statusPanel);
        var summary=new DockPanel();
        statusPanel.Children.Add(summary);
        var expand=new System.Windows.Controls.Primitives.ToggleButton{
            IsChecked=prefs.Flag("diagnosticsOpen"),Margin=new Thickness(4),Padding=new Thickness(9,3,9,3),
            VerticalAlignment=VerticalAlignment.Top,ToolTip="Show or hide diagnostics"};
        System.Windows.Automation.AutomationProperties.SetName(expand,"Diagnostics");
        DockPanel.SetDock(expand,Dock.Right);
        summary.Children.Add(expand);
        var pollingRow=new WrapPanel{VerticalAlignment=VerticalAlignment.Center};
        
        var updateStatus=StatusDisplay(summary);
        var body=new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(63,GridUnitType.Star)});
        body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(37,GridUnitType.Star)});
        var map=new Diagram(this);
        var stage=new Canvas{Width=816,Height=772,Background=Brushes.Transparent};
        Place(stage,map,0,0);
        var guide=new Guide(map,this);Place(stage,guide,0,516);
        body.Children.Add(leftPane);
        leftPane.Children.Add(new Viewbox{Child=stage,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Top});
        var settingsPanel=new StackPanel{Margin=new Thickness(12,0,12,0)};
        var scroll=new ScrollViewer{Content=settingsPanel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=BrushFor(6,22,34)};
        Grid.SetColumn(scroll,1);body.Children.Add(scroll);

        root.Children.Add(body);
        var target=settingsPanel;
        void Title(string name){
            var section=new DockPanel{Background=Slate,Margin=new Thickness(0,7,0,3)};
            section.Children.Add(Symbol(name));
            target.Children.Add(section);
            var title=Text(section,name.ToUpperInvariant(),16);
            title.FontFamily=Display;title.FontWeight=FontWeights.Bold;
            title.Margin=new Thickness(6,4,0,4);
            title.Foreground=Cyan;
            
        }
        Action publish=()=>{},caption=()=>{};
        bool loading=false;
        var setters=new Dictionary<string,Action<int>>();
        var initial=Profiles.Snapshot(prefs);
        // Commit normalized pairs together so enabling a legacy zero setting survives restart.
        foreach(string id in new[]{"rpm","grind","retention"}){
            if(prefs.Get(id,-1,0,100)!=0)continue;
            prefs.Set(id=="rpm"?"vibration":id=="grind"?"push":"torque",0);
            prefs.Set(id,initial[id]);
        }
        setters.Add("manualChannel",n=>{}); // profile 10 compatibility
        void Change(string id,int value){
            if(loading)return;
            if(id=="channel")prefs.Set("manualChannel",1);
            prefs.Set(id,value);publish();if(initial.ContainsKey(id))caption();
        }

        ControlTemplate railSkin=null,switchSkin=null;
        try{railSkin=RailSkin();switchSkin=SwitchSkin();}
        catch(System.Windows.Markup.XamlParseException){ /* Fall back to the host theme. */ }
        CheckBox Box(string id,string label){
            var row=new DockPanel{Background=Slate,Margin=new Thickness(0,7,0,3)};
            var box=new CheckBox{IsChecked=initial[id]==1,Foreground=Cyan,Margin=new Thickness(5),VerticalAlignment=VerticalAlignment.Center};
            if(switchSkin!=null)box.Template=switchSkin;
            System.Windows.Automation.AutomationProperties.SetName(box,label);
            DockPanel.SetDock(box,Dock.Right);row.Children.Add(box);
            row.Children.Add(Symbol(label));var title=Text(row,label.ToUpperInvariant(),16);title.Foreground=Cyan;title.FontFamily=Display;title.FontWeight=FontWeights.Bold;
            title.Margin=new Thickness(6,4,0,4);
            void State(){box.Content=box.IsChecked==true?"ON ":"OFF";}
            State();box.Checked+=(s,e)=>State();box.Unchecked+=(s,e)=>State();
            setters.Add(id,n=>box.IsChecked=n==1);
            box.Click+=(s,e)=>Change(id,box.IsChecked==true?1:0);
            guide.Watch(row,id,label);target.Children.Add(row);return box;
        }
        Slider Slide(string id,string label,int step=1,bool inline=false){
            bool poll=id=="pollMs",trim=id=="xTrim";
            var spec=poll?new Profiles.Field(1,10,Preferences.DefaultPoll):trim?new Profiles.Field(-15,15,Preferences.DefaultTrim):Profiles.Fields[id];
            int low=id=="rpm"||id=="retention"||id=="grind"?1:spec.Min,high=spec.Max,value=poll?prefs.PollMs():trim?prefs.Get(id,Preferences.DefaultTrim,low,high):initial[id];
            bool frequency=id=="grindRpm",motor=id=="gain"||id=="seqGain";
            string unit=frequency?" Hz":id=="hz"?" Hz":id=="speed"||id=="reverseSpeed"?" km/h":poll?" ms":"%";
            var slider=new Slider{Minimum=low,Maximum=high,Value=value,TickFrequency=step,IsSnapToTickEnabled=true,SmallChange=step,LargeChange=step*5,MinWidth=60,Foreground=Cyan,VerticalAlignment=VerticalAlignment.Center};
            if(railSkin!=null){slider.Template=motor?RailSkin(true):railSkin;slider.FocusVisualStyle=null;}
            if(frequency){
                slider.Minimum=10;slider.Maximum=200;slider.Value=Profiles.GrindHz(value);
            }
            int Stored()=>frequency?Profiles.GrindRpm(slider.Value):(int)Math.Round(slider.Value);
            System.Windows.Automation.AutomationProperties.SetName(slider,label);
            slider.ValueChanged+=(s,e)=>Change(id,Stored());
            if(!poll&&!trim)setters.Add(id,n=>slider.Value=frequency?Profiles.GrindHz(n):n);
            if(inline)return slider;
            var row=new DockPanel{Margin=new Thickness(23,2,0,2),Background=Brushes.Transparent};
            var v=new TextBlock{Width=motor?48:78,FontFamily=Display,FontWeight=FontWeights.Bold,FontSize=15,Foreground=Cyan,TextAlignment=TextAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
            void Update(){v.Text=(frequency?slider.Value.ToString("0.##"):Math.Round(slider.Value).ToString())+unit;}
            Update();slider.ValueChanged+=(s,e)=>Update();
            DockPanel.SetDock(v,Dock.Right);row.Children.Add(v);
            row.Children.Add(new TextBlock{Text=label.ToUpperInvariant(),FontFamily=Display,FontWeight=FontWeights.Bold,Width=motor?104:132,FontSize=15,Foreground=Brushes.AliceBlue,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap});
            row.Children.Add(slider);
            var hit=new Border{Background=Brushes.Transparent,Child=row};
            if(motor){row.Margin=new Thickness(7,2,0,2);slider.Width=180;}
            target.Children.Add(hit);guide.Watch(hit,id,label,row);
            row.IsEnabledChanged+=(s,e)=>row.Opacity=row.IsEnabled?1:.43;
            return slider;
        }
        var hFields=new System.Collections.Generic.List<FrameworkElement>();
        var seqFields=new List<FrameworkElement>();
        var strip=new StackPanel();
        var geometryBar=new Border{Child=strip,Width=ColumnWidth,Padding=new Thickness(8),Background=Night,BorderThickness=new Thickness(1),BorderBrush=BrushFor(29,110,122),CornerRadius=new CornerRadius(6)};
        Place(stage,geometryBar,ColumnX,273);hFields.Add(geometryBar);
        var fieldItems=new Dictionary<Slider,StackPanel>();
        Slider Field(string id,string label,double x=0,double y=-1){
            var slider=Slide(id,label,inline:true);
            var item=new StackPanel{Background=Brushes.Transparent,Margin=new Thickness(0),Width=108};
            var title=Text(item,label.ToUpperInvariant(),15);title.FontFamily=Display;title.FontWeight=FontWeights.Bold;title.TextAlignment=TextAlignment.Center;
            var number=Dimension(slider,label,id=="pollMs"?" ms":id=="speed"?" km/h":"%",id=="depth",id=="zone"||id=="size"||id=="channel"||id.StartsWith("seq")||id=="position"||id=="xTrim");
            item.Children.Add(number);
            title.VerticalAlignment=VerticalAlignment.Center;
            title.Margin=new Thickness(2,0,2,0);
            if(id=="pollMs"){
                title.Width=61;title.TextAlignment=TextAlignment.Left;
                number.TextAlignment=TextAlignment.Left;number.Padding=new Thickness(0);
            }

            if(id=="xTrim"){
                item.Width=54;number.Height=18;
                title.Width=50;number.Width=44;title.FontSize=number.FontSize=14;
            }
            if(id=="seqReset"||id=="seqSize")item.Width=144;

            guide.Highlight+=key=>{
                bool active=key==id;
                var ink=id=="zone"?Danger:(id=="size"||id=="seqSize")?Brushes.DeepSkyBlue:(id=="channel"||id=="seqReset")?Brushes.Goldenrod:Cyan;
                title.Foreground=active?ink:Brushes.AliceBlue;
                number.Foreground=active?Brushes.White:Cyan;
                number.Background=active&&slider.IsEnabled?Slate:Brushes.Transparent;
            };
            if(id=="xTrim"){
                bool highlighted=false;
                void Tint(){
                    bool dim=slider.Value==0&&!highlighted&&!number.IsKeyboardFocusWithin;
                    title.Foreground=dim?Brushes.SlateGray:Brushes.AliceBlue;
                    number.Foreground=dim?Brushes.SlateGray:Cyan;
                }
                guide.Highlight+=key=>{highlighted=key==id;Tint();};
                slider.ValueChanged+=(s,e)=>Tint();
                number.IsKeyboardFocusWithinChanged+=(s,e)=>Tint();
                Tint();
            }
            guide.Watch(item,id,label,slider);
            slider.IsEnabledChanged+=(s,e)=>item.Opacity=slider.IsEnabled?1:.42;
            if(y<0){
                item.Orientation=Orientation.Horizontal;item.Width=double.NaN;item.Margin=new Thickness(0,2,5,2);
                pollingRow.Children.Add(item);
            }else{Place(stage,item,x,y);(id.StartsWith("seq")?seqFields:hFields).Add(item);}
            fieldItems.Add(slider,item);
            return slider;
        }
        int V(Slider slider)=>(int)Math.Round(slider.Value);
        var profileMenu=new Button{MinWidth=118};StyleButton(profileMenu,Cyan);
        var layout=new ComboBox{ItemsSource=Layout.Menu,SelectedItem=Layout.All[initial["layout"]],
            Margin=new Thickness(0,3,8,3),MinHeight=30,MinWidth=115,MaxDropDownHeight=410};
        Border HitArea(Button button,string key,string label){
            var area=new Border{Background=Brushes.Transparent,Child=button};
            guide.Watch(area,key,label,button);return area;
        }
        var patternButton=Picker(layout,"Shift pattern",index=>{
            CancelPreview();
            int targetId=Array.IndexOf(Layout.All,Layout.Menu[index]);
            if(changingMode||transferring||autoPending||queued!=null||handoff!=null)return;
            if(Busy&&!readOnly)ToggleMode(clock.ElapsedMilliseconds,System.Threading.Volatile.Read(ref generation),targetId);
            else if(CanLoadCar())layout.SelectedIndex=index;
        },()=>caption());

        titleRow.Children.Add(HitArea(profileMenu,"Profile","Profile"));titleRow.Children.Add(HitArea(patternButton,"layout","Shift pattern"));

        setters.Add(Favorites.Key,n=>System.Threading.Volatile.Write(ref favorites,n));
        setters.Add("layout",n=>layout.SelectedItem=Layout.All[n]);
        var motorRow=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        void Divider()=>motorRow.Children.Add(new Border{Width=1,Height=22,Background=BrushFor(48,94,108),Margin=new Thickness(13,0,13,0)});
        Divider();motorRow.Children.Add(Symbol("Motor output"));
        target=motorRow;
        var seqGain=Slide("seqGain","Overall force");
        var sequentialForceRow=motorRow.Children[motorRow.Children.Count-1];
        var gain=Slide("gain","Overall force");
        var patternForceRow=motorRow.Children[motorRow.Children.Count-1];
        target=settingsPanel;
        Divider();motorRow.Children.Add(pollingRow);
        titleRow.Children.Add(motorRow);
        selectPattern=index=>layout.SelectedItem=Layout.All[index];
        layout.SelectionChanged+=(s,e)=>{
            if(layout.SelectedIndex<0)return;
            Change("layout",Array.IndexOf(Layout.All,layout.SelectedItem as Layout));
        };
        var interval=Field("pollMs","Polling");
        var bindings=KeyMap.Load(prefs);
        var keyButton=new Button{Content="CONFIGURE KEYS",Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,3,6,3)};
        StyleButton(keyButton);
        keyButton.Click+=(s,e)=>{
            if(CanEditKeys())EditKeys(Window.GetWindow(root),bindings,updated=>{bindings=updated;publish();});
        };
        var extra=new WrapPanel();
        var detailStack=new StackPanel();
        detailStack.Children.Add(extra);
        var detailsBlock=Text(detailStack,"",12);
        var diagnostics=new ScrollViewer{Content=detailStack,MaxHeight=260,Margin=new Thickness(9,0,9,6),
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        statusPanel.Children.Add(diagnostics);
        void UpdateDetails(){
            detailsBlock.Text=Diagnostic()+"\n"+TelemetryText()+(lastFault==""?"":"\nLast fault\n"+lastFault)
                +(prefs.Error.Length==0?"":"\n"+prefs.Error);
        }
        void ShowDetails(){
            bool open=expand.IsChecked==true;
            expand.Content=open?"⌃":"⌄";
            diagnostics.Visibility=open?Visibility.Visible:Visibility.Collapsed;
            if(open)UpdateDetails();
        }
        expand.Click+=(s,e)=>{prefs.Set("diagnosticsOpen",expand.IsChecked==true?1:0);ShowDetails();};
        ShowDetails();
        Btn(extra,"Reset DirectInput",MonitorAgain);
        Btn(extra,"Disconnect",Disconnect);
        Btn(extra,"Copy report",()=>{Clipboard.SetText("ShiftLab "+ReleaseCheck.DisplayVersion+"\n"+typeof(Host).Assembly.Location+"\n"+TelemetryText()+"\n"+Diagnostic()+(lastFault==""?"":"\nLast fault\n"+lastFault));});
        detailsBlock.FontFamily=Digits;
        var visibilityButton=new Button{HorizontalContentAlignment=HorizontalAlignment.Center};
        StyleButton(visibilityButton,Cyan);
        var visibilityRow=new StackPanel{Orientation=Orientation.Horizontal};
        visibilityRow.Children.Add(Symbol("Visibility"));
        var actionText=Text(visibilityRow,"",15);
        actionText.FontFamily=Display;actionText.FontWeight=FontWeights.Bold;actionText.Foreground=Cyan;
        actionText.Margin=new Thickness(7,0,0,0);visibilityButton.Content=visibilityRow;
        var devicePanel=new Border{BorderThickness=new Thickness(0,1,0,0),BorderBrush=BrushFor(24,91,105),
            Margin=new Thickness(0,15,0,0),Padding=new Thickness(0,11,0,0),Child=visibilityButton,Background=Brushes.Transparent};
        guide.Watch(devicePanel,"visibility","DirectInput visibility");
        VisibilityAction shown=VisibilityAction.None;
        void UpdateVisibilityButton(){
            var state=VisibilityPolicy.Status(visibilityState,!visibilityStarted||visibilityBusy,visibilityUnsafe);
            shown=AvailableAction();
            string text=shown==VisibilityAction.Enable?"ENABLE DIRECTINPUT AUTO-HIDE":
                shown==VisibilityAction.Restore?"RESTORE AB9 VISIBILITY":shown==VisibilityAction.Cancel?"CANCEL AUTO-HIDE":
                "DIRECTINPUT VISIBILITY • "+state.ToUpperInvariant();
            if(actionText.Text!=text)actionText.Text=text;
            visibilityButton.IsEnabled=shown!=VisibilityAction.None;
            guide.DeviceStatus=state;
            guide.DeviceHint=shown==VisibilityAction.Enable?"Hiding the AB9 may prevent crashes in some games. This affects DirectInput across all applications. ShiftLab retains access. Click to enable auto-hide on the next SimHub startup.":
                shown==VisibilityAction.Restore?"The AB9 is hidden from other DirectInput applications. ShiftLab retains access. Click to stop output and restore visibility.":
                shown==VisibilityAction.Cancel?"Auto-hide is scheduled for the next SimHub startup. Click to cancel this request.":
                state=="Checking…"?"Checking DirectInput visibility.":visibilityText;
        }
        visibilityButton.Click+=(s,e)=>{SelectVisibility(shown,Window.GetWindow(root));UpdateVisibilityButton();};
        target=settingsPanel;
        Title("Base forces");
        int baseFirst=settingsPanel.Children.Count;
        var damper=Slide("damper","Damper");
        var inertia=Slide("inertia","Inertia");
        var friction=Slide("friction","Friction");
        int seqBaseFirst=settingsPanel.Children.Count;
        var seqDamper=Slide("seqDamper","Damper");
        var seqInertia=Slide("seqInertia","Inertia");
        var seqFriction=Slide("seqFriction","Friction");
        int clutchFirst=settingsPanel.Children.Count;
        Title("Springs");
        var centre=Slide("centre","Lateral strength");
        var bias=Field("xTrim","X offset",0,HMid-18);
        var longitudinal=Slide("longitudinal","Fore/aft strength");
        var resistance=Slide("resistance","Shift resistance");
        var detent=Slide("detent","Detent strength");
        var push=Box("push","Clutch effects");
        var grind=Slide("grind","Grind strength");
        var grindRpm=Slide("grindRpm","Grind frequency");
        var torque=Box("torque","Torque lock");
        var retention=Slide("retention","Gear retention");
        var load=Slide("load","Throttle influence");
        var reverseLock=Box("reverseLock","Reverse lockout");
        var reverseSpeed=Slide("reverseSpeed","Lock reverse from");

        var bite=Slide("bite","Clutch bite",inline:true);
        hFields.Add(BiteHandle(stage,bite,guide));
        hFields.Add(PedalHeader(stage,map));
        var channel=Field("channel","Neutral zone",528,HMid-24);
        var gate=Field("gateWidth","Gate width",0,0);
        var gateLabel=fieldItems[gate];
        gateLabel.Orientation=Orientation.Horizontal;gateLabel.Width=150;
        var gateStops=new List<System.Windows.Controls.Primitives.Thumb>();
        var width=Field("width","Width",0,PositionY-22);
        fieldItems[width].SizeChanged+=(s,e)=>Canvas.SetTop(fieldItems[width],PositionY-e.NewSize.Height/2);
        var depth=Field("depth","Length",0,HMid-24);
        var position=Field("position","Position",TrackCentre-54,7);
        var zone=Field("zone","Grind point",528,334);
        var size=Field("size","Detent point",528,110);
        var entrance=Text(strip,"GATE ENTRANCE SHAPE",DiagramHeadingSize);
        entrance.FontFamily=Display;entrance.FontWeight=FontWeights.Bold;
        int entranceShape=initial["entranceShape"];
        guide.Watch(entrance,"shapeOverview","Gate entrance shape");
        string[] names=SettingHelp.ShapeNames;
        string[] icons={"M1,14 H7 V1 M16,1 V14 H22","M1,14 Q7,14 7,8 V1 M16,1 V8 Q16,14 22,14",
                        "M1,14 H4 L7,11 V1 M16,1 V11 L19,14 H22","M1,14 L10,5 V1 M17,1 V10 L21,14 H23"};
        var choices=new List<Button>();
        void SelectEntrance(int n){
            entranceShape=n;
            for(int i=0;i<choices.Count;i++){
                var button=choices[i];
                button.Foreground=i==n?Cyan:Brushes.AliceBlue;
                button.Background=i==n?Slate:Night;
                button.BorderBrush=i==n?Cyan:Brushes.Transparent;
                ((System.Windows.Shapes.Path)((StackPanel)button.Content).Children[0]).Stroke=button.Foreground;
            }
        }
        for(int i=0;i<names.Length;i++){
            int index=i;
            var row=new StackPanel{Orientation=Orientation.Horizontal};
            row.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(icons[i]),StrokeThickness=1.4,Width=24,Height=16,Margin=new Thickness(0,0,7,0)});
            row.Children.Add(new TextBlock{Text=names[i].ToUpperInvariant(),VerticalAlignment=VerticalAlignment.Center});
            var button=new Button{Content=row,Height=25,HorizontalContentAlignment=HorizontalAlignment.Left};
            StyleButton(button);button.FontSize=14;button.Margin=new Thickness(0);button.Padding=new Thickness(4,0,0,0);
            System.Windows.Automation.AutomationProperties.SetName(button,names[i]);
            button.Click+=(s,e)=>{SelectEntrance(index);Change("entranceShape",index);};
            guide.WatchShape(button,index,names[i]);
            strip.Children.Add(button);choices.Add(button);
        }
        SelectEntrance(entranceShape);
        setters.Add("entranceShape",SelectEntrance);
        var capLabel=Text(strip,"",14);capLabel.FontFamily=Display;capLabel.Foreground=Amber;
        int sharedFirst=settingsPanel.Children.Count;
        Title("Reverse lockout");
        var speed=Slide("speed","Sixth from");
        int geomEnd=settingsPanel.Children.Count;
        Title("Springs");
        var travel=Field("seqThrow","Shifter throw",139,225);
        var snap=Field("seqSize","Detent point",578,110);
        var resetPoint=Field("seqReset","Shift reset point",578,320);

        // Handles and typed values share the same slider models and live edit interlocks.
        void Handle(Slider model,string id,string name,double x,Func<double> ordinate,Func<double> pixels,Brush color,params Slider[] dependencies){
            bool trim=id=="xTrim",horizontal=id=="position"||trim,seq=id.StartsWith("seq");
            var handle=new System.Windows.Controls.Primitives.Thumb{Width=trim?48:horizontal?28:22,Height=trim?32:horizontal?26:38,
              Cursor=horizontal?System.Windows.Input.Cursors.SizeWE:System.Windows.Input.Cursors.SizeNS,
              Template=Template("Thumb",trim?"<Grid Background='Transparent'/>":horizontal?
              "<Grid Background='Transparent'><Ellipse Width='16' Height='16' Stroke='White' StrokeThickness='1.5' Fill='#13BDC9'/></Grid>":
              "<Grid Background='Transparent'><Border Width='15' Height='29' CornerRadius='7' BorderBrush='White' BorderThickness='1' Background='"+color+"'/><Path Width='9' Height='16' HorizontalAlignment='Center' VerticalAlignment='Center' Stretch='Fill' Stroke='#062435' StrokeThickness='1.8' Data='M3,10 L6.5,6 L10,10 M3,17 L6.5,21 L10,17'/></Grid>")};
            Place(stage,handle,x-handle.Width/2,0);(seq?seqFields:hFields).Add(handle);
            System.Windows.Automation.AutomationProperties.SetName(handle,name);
            handle.SetBinding(UIElement.IsEnabledProperty,new System.Windows.Data.Binding("IsEnabled"){Source=model});
            void Sync(){
                double y=ordinate();
                if(horizontal){
                    Canvas.SetLeft(handle,y-handle.Width/2);
                    Canvas.SetTop(handle,(trim?HMid:PositionY)-handle.Height/2);
                    if(!trim)Canvas.SetLeft(fieldItems[model],y-fieldItems[model].Width/2);
                    if(trim){
                        Canvas.SetLeft(fieldItems[model],y+26);
                        // Leave clearance for the neutral handle on rightmost rails.
                        Canvas.SetTop(fieldItems[model],HMid-(y>420?60:18));
                    }
                    return;
                }
                Canvas.SetTop(handle,y-handle.Height/2);
                if(id=="seqSize"||id=="seqReset"||id=="zone"||id=="channel"){
                    // Keep both hit targets clear at short throws.
                    double gap=seq?Shift(travel.Value,snap.Value)+Reset(travel.Value,snap.Value,resetPoint.Value):Stroke(zone.Value);
                    double scale=Math.Min(1,gap/handle.Height);
                    handle.RenderTransformOrigin=new Point(.5,.5);
                    handle.RenderTransform=scale<1?new ScaleTransform(seq?scale:1,scale):Transform.Identity;
                }
                // Match Grind Point's title inset. Keep clear of the gear badge and adjacent labels.
                double labelTop=y-17;
                if(id=="zone")labelTop=Math.Max(HMid-17+48,labelTop);
                if(id=="size")labelTop=Math.Max(116,labelTop);
                if(id=="seqReset")labelTop=Math.Max(Mid-Shift(travel.Value,snap.Value)-17+48,labelTop);
                Canvas.SetTop(fieldItems[model],labelTop);
            }
            double Coordinate(){var pt=System.Windows.Input.Mouse.GetPosition(stage);return horizontal?pt.X:pt.Y;}
            double start=0,value=0;
            if(id=="channel")handle.PreviewMouseLeftButtonDown+=(s,e)=>{
                if(e.ClickCount!=2||!model.IsEnabled||loading)return;
                e.Handled=true;
                model.Value=Math.Min(model.Maximum,Profiles.Fields["channel"].Initial);
                publish();caption();
            };
            if(trim)handle.PreviewMouseLeftButtonDown+=(s,e)=>{
                if(e.ClickCount==2&&model.IsEnabled){e.Handled=true;model.Value=0;}
            };
            handle.DragStarted+=(s,e)=>{start=Coordinate();value=model.Value;};
            handle.DragDelta+=(s,e)=>{
                double unit=pixels();
                if(model.IsEnabled&&unit!=0)model.Value=Math.Max(model.Minimum,Math.Min(model.Maximum,Math.Round(value+(Coordinate()-start)/unit)));
            };
            guide.Watch(handle,id,name,model);
            guide.Highlight+=key=>handle.Opacity=!model.IsEnabled ? .35 : key==id ? 1 : .79;
            model.ValueChanged+=(s,e)=>Sync();
            foreach(var dependency in dependencies)dependency.ValueChanged+=(s,e)=>Sync();
            if(trim)layout.SelectionChanged+=(s,e)=>Sync();
            Sync();
        }
        double TrimX(){
            if(!(layout.SelectedItem is Layout selected))return TrackCentre;
            int index=Array.IndexOf(Layout.All,selected);
            if(index<0||index==Layout.Seq)return TrackCentre;
            return Home(new Options{layout=index,width=V(width),position=V(position)},bias.Value);
        }
        Handle(bias,"xTrim","X offset",0,TrimX,()=>TrackWidth*width.Value/10000,Cyan,width,position);
        Handle(position,"position","Position",0,()=>Centre(width.Value,position.Value),()=>Spare(width.Value)/100,Cyan,width);
        // Use stage coordinates so moving the thumb never changes the drag origin.
        void Boundary(Slider model,int side){
            bool lateral=model==width,sequential=model==travel;
            string key=lateral?"width":sequential?"seqThrow":"depth";
            var edge=new System.Windows.Controls.Primitives.Thumb{
                Width=24,Height=24,Cursor=lateral?System.Windows.Input.Cursors.SizeWE:System.Windows.Input.Cursors.SizeNS,
                Template=Template("Thumb","<Grid Background='Transparent'/>")};
            Place(stage,edge,0,0);(sequential?seqFields:hFields).Add(edge);
            string label=lateral?"Width":sequential?"Shifter throw":"Length";
            System.Windows.Automation.AutomationProperties.SetName(edge,label+(lateral?(side<0?" left":" right"):(side<0?" top":" bottom")));
            edge.SetBinding(UIElement.IsEnabledProperty,new System.Windows.Data.Binding("IsEnabled"){Source=model});
            void Sync(){
                var pattern=layout.SelectedItem as Layout;
                int columns=Math.Max(2,(pattern?.Slots.Length??0)/2);
                double x=lateral?OuterEdge(width.Value,position.Value,columns,side,gate.Value):sequential?ThrowX:DepthX;
                Canvas.SetLeft(edge,x-12);
                Canvas.SetTop(edge,(lateral?PositionY:(sequential?Mid:HMid)+side*Stroke(model.Value))-12);
            }
            model.ValueChanged+=(s,e)=>Sync();
            if(lateral){
                gate.ValueChanged+=(s,e)=>Sync();
                position.ValueChanged+=(s,e)=>Sync();
                layout.SelectionChanged+=(s,e)=>Sync();
            }
            Sync();
            double Pointer(){var pt=System.Windows.Input.Mouse.GetPosition(stage);return lateral?pt.X:pt.Y;}
            double start=0,initialSize=0,centreOffset=0;
            edge.DragStarted+=(s,e)=>{
                start=Pointer();initialSize=model.Value;
                centreOffset=(100-width.Value)*(position.Value-50)/100;
            };
            edge.DragDelta+=(s,e)=>{
                if(!model.IsEnabled||loading)return;
                double distance=side*(Pointer()-start);
                if(!lateral){
                    model.Value=Math.Max(model.Minimum,Math.Min(model.Maximum,Math.Round(initialSize+distance*100/DesignerGeometry.Range)));
                    return;
                }
                // Both ends move equally. Include the drawn slot walls when tracking the pointer.
                if(!(layout.SelectedItem is Layout selected)||selected.Slots.Length<4)return;
                int cols=selected.Slots.Length/2;
                double radius=initialSize*TrackWidth/200+HalfSlot(initialSize,cols,gate.Value)+distance;
                double span=Math.Max(2*(radius-TrackWidth*.001*gate.Value),radius/(.5+.45/(cols-1)));
                double sizeNow=Math.Max(width.Minimum,Math.Min(width.Maximum,Math.Round(span*100/TrackWidth)));
                if(sizeNow==width.Value)return;
                // Position is relative to unused travel. Preserve the original centre until an edge reaches its limit.
                double remaining=100-sizeNow;
                double pos=remaining==0?50:Math.Round(50+100*centreOffset/remaining);
                loading=true;
                try{
                    width.Value=sizeNow;position.Value=Math.Max(0,Math.Min(100,pos));
                    prefs.Set("width",V(width));prefs.Set("position",V(position));
                }finally{loading=false;}
                publish();caption();
            };
            guide.Watch(edge,key,label,model);
        }
        foreach(int side in new[]{-1,1}){Boundary(width,side);Boundary(depth,side);Boundary(travel,side);}
        Handle(size,"size","Detent point",ZoneX,()=>HMid-Shift(depth.Value,size.Value),()=>Stroke(depth.Value)/100,Brushes.DeepSkyBlue,depth);
        Handle(channel,"channel","Neutral zone",ZoneX,()=>HMid,()=>-1.64,Brushes.Goldenrod,zone);
        Handle(zone,"zone","Grind point",ZoneX,()=>HMid+Stroke(zone.Value),()=>1.64,Danger);
        // The second gear is on a different column in reverse-left layouts.
        foreach(int side in new[]{-1,1}){
            var thumb=new System.Windows.Controls.Primitives.Thumb{
                Width=22,Height=24,Cursor=System.Windows.Input.Cursors.SizeWE,
                Template=Template("Thumb","<Grid Background='Transparent'/>")};
            Place(stage,thumb,0,0);hFields.Add(thumb);gateStops.Add(thumb);
            thumb.SetBinding(UIElement.IsEnabledProperty,new System.Windows.Data.Binding("IsEnabled"){Source=gate});
            System.Windows.Automation.AutomationProperties.SetName(thumb,"Gate width "+(side<0?"left":"right"));
            double start=0,original=0;
            thumb.DragStarted+=(s,e)=>{
                start=System.Windows.Input.Mouse.GetPosition(stage).X;
                original=gate.Value;
                if(layout.SelectedItem is Layout current)
                    original=Math.Min(original,GateLimit(width.Value,current.Slots.Length/2));
            };
            thumb.DragDelta+=(s,e)=>{
                if(!gate.IsEnabled||loading)return;
                double delta=side*(System.Windows.Input.Mouse.GetPosition(stage).X-start);
                gate.Value=Math.Round(Math.Max(gate.Minimum,Math.Min(gate.Maximum,original+delta/(TrackWidth*.001))));
            };
            thumb.PreviewMouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2){e.Handled=true;gate.Value=100;}};
            guide.Watch(thumb,"gateWidth","Gate width",gate);
        }
        void PlaceGate(Layout pattern){
            int columns=pattern.Slots.Length/2;
            double x=SecondGate(pattern,width.Value,position.Value),y=GateY(depth.Value);
            double half=HalfSlot(width.Value,columns,gate.Value);
            for(int i=0;i<2;i++){
                Canvas.SetLeft(gateStops[i],x+(2*i-1)*half-11);
                Canvas.SetTop(gateStops[i],y-12);
            }
            Canvas.SetLeft(gateLabel,x+half+16);Canvas.SetTop(gateLabel,y-12);

            double limit=GateLimit(width.Value,columns);
            capLabel.Visibility=gate.Value>limit?Visibility.Visible:Visibility.Collapsed;
            capLabel.Text="GATE LIMIT  "+limit.ToString("0.#")+"%";
        }
        Handle(snap,"seqSize","Detent point",PointX,()=>Mid-Shift(travel.Value,snap.Value),()=>Stroke(travel.Value)/100,Brushes.DeepSkyBlue,travel,resetPoint);
        Handle(resetPoint,"seqReset","Shift reset point",PointX,()=>Mid+Reset(travel.Value,snap.Value,resetPoint.Value),
            ()=>Shift(travel.Value,snap.Value)/100,Brushes.Goldenrod,travel,snap);
        var centering=Slide("seqCentre","Centring spring");
        var drag=Slide("seqDrag","Shift resistance");
        var click=Slide("seqDetent","Detent strength");

        int seqEnd=settingsPanel.Children.Count;
        var vibration=Box("vibration","Engine vibration");
        var rpm=Slide("rpm","Strength");
        var hz=Slide("hz","Redline frequency");
        var influence=Slide("influence","RPM mix");
        settingsPanel.Children.Add(devicePanel);
        void Range(int first,int end,bool show){
            for(int i=first;i<end;i++)settingsPanel.Children[i].Visibility=show?Visibility.Visible:Visibility.Collapsed;
        }

        actions.Children.Add(HitArea(keyButton,"Configure keys…","Configure keys"));
        bool CanStop()=>Busy&&!readOnly||changingMode||autoPending||queued!=null||transferring||handoff!=null;
        var engageButton=new Button{Content="START FORCES",IsEnabled=false,MinWidth=125};
        StyleButton(engageButton,Green);
        actions.Children.Add(HitArea(engageButton,"engage","Start forces"));
        engageButton.Click+=(s,e)=>{
            try{
                if(CanStop()||Equals(engageButton.Content,"STOP FORCES"))Stop();
                else Begin();
            }catch(Exception ex){status=ex.Message;}
        };
        bool CanEngage(){
            var sample=lastSample;
            long stamp=System.Threading.Interlocked.Read(ref heartbeat);
            return visibilityStarted&&monitorWanted&&connected&&Busy&&readOnly&&!cancel&&sample!=null&&
                settings!=null&&sample.layout==settings.o.layout&&stamp>0&&clock.ElapsedMilliseconds-stamp<500&&CanLoadCar();
        }

        lockSettings=running=>{
            bool adjust=!running||(!cancel&&connected&&lastSample?.sample.phase==0&&!recovering&&!changingMode);
            strip.IsEnabled=adjust;
            travel.IsEnabled=snap.IsEnabled=resetPoint.IsEnabled=adjust;
            width.IsEnabled=depth.IsEnabled=bias.IsEnabled=size.IsEnabled=gate.IsEnabled=channel.IsEnabled=adjust;
            position.IsEnabled=adjust&&V(width)<100;
            layout.IsEnabled=adjust&&!changingMode&&!autoPending&&!transferring&&queued==null&&handoff==null&&
                (running?!ModeBlocked():CanLoadCar());
            keyButton.IsEnabled=CanEditKeys();bool stop=CanStop();
            engageButton.Content=stop?"STOP FORCES":"START FORCES";
            engageButton.IsEnabled=stop||(!running&&CanEngage());
            engageButton.Foreground=engageButton.BorderBrush=stop?Danger:engageButton.IsEnabled?Green:Brushes.SlateGray;

        };
        
        publish=()=>{
            int index=Array.IndexOf(Layout.All,layout.SelectedItem as Layout);
            if(index<0)return;
            int limit=Profiles.MaxChannel(V(depth),V(size));
            if(channel.Maximum!=limit){
                loading=true;
                try{
                    if(V(channel)>limit){channel.Value=limit;prefs.Set("channel",limit);}
                    channel.Maximum=limit;
                }finally{loading=false;}
            }
            bool seq=index==Layout.Seq;
            if(!seq)PlaceGate(Layout.All[index]);
            Range(baseFirst,seqBaseFirst,!seq);Range(seqBaseFirst,clutchFirst,seq);
            Range(clutchFirst,geomEnd,!seq);Range(geomEnd,seqEnd,seq);
            foreach(var field in seqFields)field.Visibility=seq?Visibility.Visible:Visibility.Collapsed;
            foreach(var field in hFields)field.Visibility=seq?Visibility.Collapsed:Visibility.Visible;
            sequentialForceRow.Visibility=seq?Visibility.Visible:Visibility.Collapsed;
            patternForceRow.Visibility=seq?Visibility.Collapsed:Visibility.Visible;
            void Enable(bool on,params Slider[] sliders){
                foreach(var slider in sliders)((FrameworkElement)slider.Parent).IsEnabled=on;
            }
            Enable(push.IsChecked==true,grind,grindRpm);
            zone.IsEnabled=push.IsChecked==true;
            bite.IsEnabled=push.IsChecked==true||torque.IsChecked==true;
            Enable(torque.IsChecked==true,retention,load);
            Enable(vibration.IsChecked==true,rpm,hz,influence);
            position.IsEnabled=width.IsEnabled&&V(width)<100;
            ((FrameworkElement)reverseLock.Parent).Visibility=((FrameworkElement)((FrameworkElement)reverseSpeed.Parent).Parent).Visibility=Layout.HasLock(index)?Visibility.Visible:Visibility.Collapsed;
            Enable(reverseLock.IsChecked==true,reverseSpeed);
            Range(sharedFirst,geomEnd,index==Layout.Shared);
            var next=new Settings{reverseLock=reverseLock.IsChecked==true,reverseSpeed=V(reverseSpeed),delay=V(interval),threshold=V(speed),frequency=V(hz),influence=V(influence),bite=V(bite),
              keys=true,bindings=bindings,
              o=new Options{longitudinal=V(longitudinal),gateWidth=V(gate),retention=torque.IsChecked==true?V(retention):0,load=V(load),channel=V(channel),manualChannel=1,mode=2,gain=V(gain),centre=V(centre),width=V(width),depth=V(depth),position=V(position),
               detent=V(detent),size=V(size),resistance=V(resistance),zone=V(zone),bias=V(bias),shape=entranceShape,
               grind=push.IsChecked==true?V(grind):0,grindRpm=Profiles.GrindRpm(grindRpm.Value),rpm=vibration.IsChecked==true?V(rpm):0,damper=V(damper),
               friction=V(friction),inertia=V(inertia),layout=index,assist=0,reset=V(resetPoint)}};
            if(seq){
               var a=next.o;a.gain=V(seqGain);a.width=100;a.gateWidth=100;a.channel=20;a.manualChannel=0;a.position=50;a.bias=0;a.shape=0;
               a.depth=V(travel);a.size=V(snap);a.longitudinal=V(centering);
               a.detent=V(click);a.resistance=V(drag);a.grind=a.retention=0;
               a.damper=V(seqDamper);a.inertia=V(seqInertia);a.friction=V(seqFriction);
               next.o=a;
            }
            CancelPreview();settings=next;
            map.InvalidateVisual();guide.Changed();
        };
        // The two sequential bindings stay in profiles only.
        foreach(var id in Profiles.Fields.Keys)
            if(id!="seqDown"&&id!="seqUp"&&!setters.ContainsKey(id))
                throw new InvalidOperationException("Missing profile control for "+id);
        caption=AddProfiles(profileMenu,values=>{
            loading=true;
            try{channel.Maximum=45;foreach(var pair in setters)pair.Value(values[pair.Key]);}
            finally{loading=false;publish();}
        });
        publish();
        void Begin(){
            CancelPreview();
            if(!CanEngage())return;
            var win=Window.GetWindow(root);
            if(win==null)throw new InvalidOperationException("Open the SimHub settings window.");
            var confirmed=settings;int ticket=generation;var o=settings.o;o.assist=1;
            bool send=settings.keys;
            if(settings!=confirmed||generation!=ticket||!root.IsLoaded||!CanEngage()||!ReadyForOutput())return;
            monitorWanted=true;nextProbe=0;
            lockSettings(true);
            Start(InputHandle,o,send,settings.threshold);
        }

        lockSettings(Busy&&!readOnly);
        void RefreshPower(){
            var show=Suspended?Visibility.Collapsed:Visibility.Visible;
            body.Visibility=actions.Visibility=show;
            for(int i=brandItems;i<titleRow.Children.Count;i++)titleRow.Children[i].Visibility=show;
            paused.Visibility=Suspended?Visibility.Visible:Visibility.Collapsed;
            if(Suspended)updateRow.Visibility=Visibility.Collapsed;
            paused.Text=powerBusy?(powerOff?"Reconnecting the AB9…":"Stopping forces and releasing the AB9…"):
                "ShiftLab is disabled. Click the logo to reconnect the AB9.";
            powerButton.IsEnabled=!ended&&!powerBusy&&(powerOff||(visibilityStarted&&!visibilityBusy));
        }
        powerButton.Click+=async(s,e)=>{
            var toggle=TogglePower(Window.GetWindow(root));
            RefreshPower();
            await toggle;
            if(ended)return;
            RefreshPower();
            if(!powerOff)ShowRelease();
        };
        RefreshPower();
        long nextText=0;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
        timer.Tick+=(s,e)=>{
            if(ended){timer.Stop();return;}
            if(Suspended)return;
            powerButton.IsEnabled=visibilityStarted&&!visibilityBusy;
            UpdateVisibilityButton();
            var textTime=clock.ElapsedMilliseconds;
            if(textTime>=nextText||blocked||resetNeeded){
                nextText=textTime+200;
                updateStatus();
                if(expand.IsChecked==true)UpdateDetails();
            }
            bool idle=worker==null||!worker.IsAlive;
            lockSettings(!idle&&!readOnly);
            if(map.IsVisible)guide.Tick();
            if(map.IsVisible)map.InvalidateVisual();
        };

        root.Loaded+=(s,e)=>{
            panelLoaded=true;RefreshPower();InstallWatcher();timer.Start();ShowRelease();

        };
        root.Unloaded+=(s,e)=>{timer.Stop();panelLoaded=false;prefs.Flush();};
        return savedPanel=new ScrollViewer{Content=root,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
    }
 }
}
