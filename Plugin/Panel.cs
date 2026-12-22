// GPL-3.0. UI actions publish immutable settings to the polling worker.
using System;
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
        var root=new DockPanel{Margin=new Thickness(16)};
        var head=new StackPanel();
        DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);
        TextBlock Text(Panel p,string text,int size=14){
            var t=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,FontSize=size,Margin=new Thickness(2,4,2,4)};
            p.Children.Add(t);return t;
        }
        var titleRow=new WrapPanel();head.Children.Add(titleRow);
        Text(titleRow,"SHIFT LAB    /    AB9     •     "+ReleaseCheck.Installed.ToString(2),18).FontWeight=FontWeights.Bold;
        var notice=Text(titleRow,"");
        notice.Margin=new Thickness(20,6,2,4);
        notice.Visibility=Visibility.Collapsed;
        bool checking=false;
        async void ShowRelease(){
            if(checking||!root.IsLoaded||!root.IsVisible)return;
            checking=true;
            try{
                var tag=await System.Threading.Tasks.Task.Run(ReleaseCheck.Check);
                notice.Inlines.Clear();
                notice.Visibility=Visibility.Collapsed;
                if(tag==null)return;
                var link=new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(
                    tag.Substring(1)+" available · View release ↗")){Foreground=Brushes.Turquoise};
                link.Click+=(sender,args)=>{
                    try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                        ReleaseCheck.Link(tag)){UseShellExecute=true});}catch(Exception){}
                };
                notice.Inlines.Add(link);
                notice.Visibility=Visibility.Visible;
            }catch(Exception){} // A failed check must never interrupt SimHub.
            finally{checking=false;}
        }
        root.IsVisibleChanged+=(s,e)=>ShowRelease();
        var bar=new WrapPanel();head.Children.Add(bar);
        Button Btn(Panel p,string name,Action action,bool stop=false){
            var b=new Button{Content=name,Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,3,6,3)};
            if(stop){b.Background=Brushes.Firebrick;b.Foreground=Brushes.White;}
            b.Click+=(s,e)=>{try{action();}catch(Exception ex){status=ex.Message;}};p.Children.Add(b);return b;
        }
        Btn(bar,"STOP output",Stop,true);
        Btn(bar,"Pin monitor",ShowMonitor);
        var statusPanel=new StackPanel{Background=new SolidColorBrush(Color.FromRgb(20,38,55)),Margin=new Thickness(0,4,0,4)};
        head.Children.Add(statusPanel);
        var summary=new DockPanel();
        statusPanel.Children.Add(summary);
        var expand=new System.Windows.Controls.Primitives.ToggleButton{
            IsChecked=prefs.Flag("diagnosticsOpen"),Margin=new Thickness(4),Padding=new Thickness(9,3,9,3),
            VerticalAlignment=VerticalAlignment.Top,ToolTip="Show or hide diagnostics"};
        System.Windows.Automation.AutomationProperties.SetName(expand,"Diagnostics");
        DockPanel.SetDock(expand,Dock.Right);
        summary.Children.Add(expand);
        var live=Text(summary,CompactStatus());
        live.Background=new SolidColorBrush(Color.FromRgb(20,38,55));live.Foreground=Brushes.Aquamarine;
        live.Padding=new Thickness(9);live.MinHeight=52;
        var body=new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(46,GridUnitType.Star)});
        body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(54,GridUnitType.Star)});
        var map=new Diagram(this);
        var side=new StackPanel{Margin=new Thickness(0,6,15,0)};
        side.Children.Add(new Viewbox{Child=map,Stretch=Stretch.Uniform,MaxHeight=355});
        var sideScroll=new ScrollViewer{Content=side,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        body.Children.Add(sideScroll);
        var settingsPanel=new StackPanel{Margin=new Thickness(6)};
        var scroll=new ScrollViewer{Content=settingsPanel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Grid.SetColumn(scroll,1);body.Children.Add(scroll);root.Children.Add(body);
        var target=side;
        void Title(string name){
            var title=Text(target,name,16);
            if(name=="Profile"||name=="DirectInput visibility")SettingHelp.Label(title,name);
            title.FontWeight=FontWeights.SemiBold;
            title.Margin=new Thickness(0,10,0,5);
            title.Foreground=new SolidColorBrush(Color.FromRgb(87,225,202));
        }
        Action publish=()=>{};
        bool loading=false;
        var setters=new Dictionary<string,Action<int>>();
        var initial=Profiles.Snapshot(prefs);
        void Change(string id,int value){
            if(loading)return;
            prefs.Set(id,value);publish();
        }

        CheckBox Box(string id,string label,bool on=false){
           bool local=initial.ContainsKey(id);
           var box=new CheckBox{Content=new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap},IsChecked=local?initial[id]==1:prefs.Flag(id,on),Margin=new Thickness(0,5,0,5)};
           SettingHelp.Label((TextBlock)box.Content,id);SettingHelp.Attach(box,id);
           if(local)setters.Add(id,n=>box.IsChecked=n==1);
           box.Click+=(s,e)=>Change(id,box.IsChecked==true?1:0);target.Children.Add(box);return box;
        }
        Slider Slide(string id,string label,int step=1){
            bool poll=id=="pollMs",trim=id=="xTrim";
            var spec=poll?new Profiles.Field(1,10,5):trim?new Profiles.Field(-15,15,0):Profiles.Fields[id];
            int low=spec.Min,high=spec.Max,value=poll?prefs.PollMs():trim?prefs.Get(id,0,low,high):initial[id];
            string Format(int n)=>n.ToString();
            var row=new DockPanel{Margin=new Thickness(0,5,0,4)};
            var v=new TextBlock{Width=43,TextAlignment=TextAlignment.Right,Text=Format(value),VerticalAlignment=VerticalAlignment.Center};
            DockPanel.SetDock(v,Dock.Right);row.Children.Add(v);
            row.Children.Add(SettingHelp.Label(new TextBlock{Text=label,Width=174,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap},id));
            var slider=new Slider{Minimum=low,Maximum=high,Value=value,TickFrequency=step,IsSnapToTickEnabled=true,SmallChange=step,LargeChange=step*5,MinWidth=70};
            slider.ValueChanged+=(s,e)=>{int n=(int)Math.Round(slider.Value);v.Text=Format(n);Change(id,n);};
            if(!poll&&!trim)setters.Add(id,n=>slider.Value=n);
            row.Children.Add(slider);target.Children.Add(row);return slider;
        }
        int V(Slider slider)=>(int)Math.Round(slider.Value);
        Title("Profile");
        var profilesPanel=new StackPanel();
        side.Children.Add(profilesPanel);
        Title("Session");
        var seqGain=Slide("seqGain","Sequential gain (%)");
        var gain=Slide("gain","Full gain (%)");
        SettingHelp.Label(Text(side,"Shift pattern",14),"layout");
        var layout=new ComboBox{ItemsSource=Layout.Menu,SelectedItem=Layout.All[initial["layout"]],
            Margin=new Thickness(0,3,0,6),MinHeight=28,MaxDropDownHeight=410};
        SettingHelp.Attach(layout,"layout");
        side.Children.Add(layout);setters.Add("layout",n=>layout.SelectedItem=Layout.All[n]);
        lastHPattern=Layout.LastH(prefs.Get("lastHPattern",Layout.SixR,0,Layout.Classic));
        selectPattern=index=>layout.SelectedItem=Layout.All[index];
        layout.SelectionChanged+=(s,e)=>{
            if(layout.SelectedIndex<0)return;
            Change("layout",Array.IndexOf(Layout.All,layout.SelectedItem as Layout));
        };
        var interval=Slide("pollMs","Active polling delay (ms)");
        var bindings=KeyMap.Load(prefs);
        var keyButton=new Button{Content="Configure keys…",Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,3,6,3)};
        SettingHelp.Attach(keyButton,"Configure keys…");
        keyButton.Click+=(s,e)=>{
            if(!CanLoadCar()){status="Stop output before configuring keys.";return;}
            bindings=EditKeys(Window.GetWindow(root),bindings);publish();
        };
        var reverseLock=Box("reverseLock","Enable reverse speed lockout");
        var reverseSpeed=Slide("reverseSpeed","Lock reverse from (km/h)");
        var speed=Slide("speed","5+R/6 — sixth from (km/h)");
        var extra=new WrapPanel();
        var detailStack=new StackPanel();
        detailStack.Children.Add(extra);
        var detailsBlock=Text(detailStack,"",12);
        var diagnostics=new ScrollViewer{Content=detailStack,MaxHeight=220,Margin=new Thickness(9,0,9,6),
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
        Btn(extra,"Copy report",()=>{Clipboard.SetText("ShiftLab 0.74\n"+typeof(Host).Assembly.Location+"\n"+TelemetryText()+"\n"+Diagnostic()+(lastFault==""?"":"\nLast fault\n"+lastFault));});
        var legend=Text(detailStack,"Amber marks neutral clearance. Red marks grind onset and the clutch threshold. Blue marks the detents. Orange bars mark a push-through gate. Red R indicates reverse is locked.");
        Title("DirectInput visibility");
        var visibilityLabel=Text(side,"Current status • Checking…",14);
        visibilityLabel.FontWeight=FontWeights.SemiBold;
        var visibilityHint=Text(side,"",13);
        var visibilityButton=new Button{Padding=new Thickness(8),Visibility=Visibility.Collapsed};
        side.Children.Add(visibilityButton);
        VisibilityAction shown=VisibilityAction.None;
        void UpdateVisibilityButton(){
            var state=VisibilityPolicy.Status(visibilityState,!visibilityStarted||visibilityBusy,visibilityUnsafe);
            string label="Current status • "+state;
            string hint=state=="Hidden"?"Shift Lab can see the AB9. Restore visibility for other DirectInput applications.":
                state=="Visible"?(optedIn?"Auto-hide is pending. Close games and restart SimHub to apply it.":
                "Hiding the AB9 may prevent crashes in some games. It affects normal DirectInput discovery across applications. You can restore visibility here.") :
                state=="Checking…"?"":visibilityText;
            if(visibilityLabel.Text!=label)visibilityLabel.Text=label;
            if(visibilityHint.Text!=hint)visibilityHint.Text=hint;
            var action=AvailableAction();
            if(shown==action)return;
            shown=action;
            visibilityButton.Visibility=action==VisibilityAction.None?Visibility.Collapsed:Visibility.Visible;
            if(action==VisibilityAction.None)return;
            string caption=action==VisibilityAction.Restore?"Restore AB9 visibility":
                action==VisibilityAction.Cancel?"Cancel auto-hide":"Enable auto-hide on next startup";
            visibilityButton.Content=caption;
            SettingHelp.Attach(visibilityButton,caption);
        }
        visibilityButton.Click+=(s,e)=>{SelectVisibility(shown,Window.GetWindow(root));UpdateVisibilityButton();};
        target=settingsPanel;
        Title("Base effects");
        int baseFirst=settingsPanel.Children.Count;
        var damper=Slide("damper","Damper (%)");
        var inertia=Slide("inertia","Inertia (%)");
        var friction=Slide("friction","Friction (%)");
        int seqBaseFirst=settingsPanel.Children.Count;
        var seqDamper=Slide("seqDamper","Damper (%)");
        var seqInertia=Slide("seqInertia","Inertia (%)");
        var seqFriction=Slide("seqFriction","Friction (%)");
        int clutchFirst=settingsPanel.Children.Count;
        Title("Clutch effects");
        var bite=Slide("bite","Clutch threshold (%)");
        var push=Box("push","Enable clutch pushback and grind");
        var grind=Slide("grind","Grind strength (%)");
        var grindRpm=Slide("grindRpm","Grind RPM",50);
        var torque=Box("torque","Enable torque lock",true);
        var retention=Slide("retention","Gear retention strength (%)");
        var load=Slide("load","Throttle influence (%)");
        int clutchEnd=settingsPanel.Children.Count;
        Title("Gearbox settings");
        int geomFirst=settingsPanel.Children.Count;
        var channel=Slide("channel","Neutral channel width (%)");
        var width=Slide("width","Pattern width (%)");
        var depth=Slide("depth","Slot depth (%)");
        var position=Slide("position","Position left to right (%)");
        var centre=Slide("centre","Lateral spring X strength (%)");
        var longitudinal=Slide("longitudinal","Fore/aft spring Y strength (%)");
        var bias=Slide("xTrim","Neutral X offset (%)");
        var detent=Slide("detent","Detent spring (%)");
        var resistance=Slide("resistance","Mechanical resistance (%)");
        var zone=Slide("zone","Grind zone depth (%)");
        var size=Slide("size","Detent size (%)");
        var shapeRow=new DockPanel{Margin=new Thickness(0,5,0,4)};
        shapeRow.Children.Add(SettingHelp.Label(new TextBlock{Text="Gate entrance shape",Width=174,
            VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap},"shape"));
        var shape=new ComboBox{ItemsSource=new[]{"Standard","Rounded","Angled","Angled Wide"},SelectedIndex=initial["shape"],
            Margin=new Thickness(0,0,43,0),MinHeight=26,MinWidth=70};
        SettingHelp.Attach(shape,"shape");
        shapeRow.Children.Add(shape);
        settingsPanel.Children.Add(shapeRow);
        setters.Add("shape",n=>shape.SelectedIndex=n);
        shape.SelectionChanged+=(s,e)=>{if(shape.SelectedIndex>=0)Change("shape",shape.SelectedIndex);};
        int geomEnd=settingsPanel.Children.Count;
        var travel=Slide("seqThrow","Shifter throw (%)");
        var snap=Slide("seqSize","Detent size (%)");
        var resetPoint=Slide("seqReset","Shift reset point (%)");
        var centering=Slide("seqCentre","Centring spring (%)");
        var click=Slide("seqDetent","Detent spring (%)");
        var drag=Slide("seqDrag","Mechanical resistance (%)");
        Text(settingsPanel,"One 30 ms key press per stroke. RPM vibration settings are shared.",13);
        int seqEnd=settingsPanel.Children.Count;
        Title("Engine vibration");
        var rpm=Slide("rpm","Strength (%)");
        var hz=Slide("hz","Frequency at redline (Hz)");
        var influence=Slide("influence","RPM amplitude mix (%)");
        void Range(int first,int end,bool show){
            for(int i=first;i<end;i++)settingsPanel.Children[i].Visibility=show?Visibility.Visible:Visibility.Collapsed;
        }

        bar.Children.Add(keyButton);
        var engageButton=Btn(bar,"Auto-centre & engage",Begin);
        engageButton.ToolTip="Start force feedback and guide the lever to centre. Keep the lever clear.";
        engageButton.FontWeight=FontWeights.Bold;
        var startGreen=new SolidColorBrush(Color.FromRgb(18,116,74));
        void StyleEngage(){
            if(engageButton.IsEnabled){
                engageButton.Background=startGreen;engageButton.Foreground=Brushes.White;
            }else{
                engageButton.ClearValue(Control.BackgroundProperty);
                engageButton.ClearValue(Control.ForegroundProperty);
            }
        }
        engageButton.IsEnabledChanged+=(s,e)=>StyleEngage();
        StyleEngage();
        lockSettings=running=>{
            travel.IsEnabled=snap.IsEnabled=resetPoint.IsEnabled=!running;
            layout.IsEnabled=!running&&!changingMode;
            keyButton.IsEnabled=engageButton.IsEnabled=!running&&CanLoadCar();
            channel.IsEnabled=!running;
        };
        var hLegend=legend.Text;
        publish=()=>{
            int limit=Profiles.MaxChannel(V(depth),V(size));
            if(channel.Maximum!=limit){
                loading=true;
                try{
                    if(V(channel)>limit){channel.Value=limit;prefs.Set("channel",limit);}
                    channel.Maximum=limit;
                }finally{loading=false;}
            }
            int index=Array.IndexOf(Layout.All,layout.SelectedItem as Layout);
            if(index<0)return;
            bool seq=index==Layout.Seq;
            if(!seq){lastHPattern=index;prefs.Set("lastHPattern",index);}
            Range(baseFirst,seqBaseFirst,!seq);Range(seqBaseFirst,clutchFirst,seq);
            Range(clutchFirst,clutchEnd,!seq);Range(geomFirst,geomEnd,!seq);Range(geomEnd,seqEnd,seq);
            ((FrameworkElement)seqGain.Parent).Visibility=seq?Visibility.Visible:Visibility.Collapsed;
            ((FrameworkElement)gain.Parent).Visibility=seq?Visibility.Collapsed:Visibility.Visible;
            legend.Text=seq?"Push forward for − and pull back for +. Blue marks the shift points. Return inside amber to reset. Higher % needs less return. Stop output to change throw, detent size or reset.":hLegend;

            reverseLock.Visibility=((FrameworkElement)reverseSpeed.Parent).Visibility=Layout.HasLock(index)?Visibility.Visible:Visibility.Collapsed;
            reverseSpeed.IsEnabled=reverseLock.IsChecked==true;
            ((FrameworkElement)speed.Parent).Visibility=index==Layout.Shared?Visibility.Visible:Visibility.Collapsed;
            var next=new Settings{reverseLock=reverseLock.IsChecked==true,reverseSpeed=V(reverseSpeed),delay=V(interval),threshold=V(speed),frequency=V(hz),influence=V(influence),bite=V(bite),
              keys=true,bindings=bindings,
              o=new Options{longitudinal=V(longitudinal),retention=torque.IsChecked==true?V(retention):0,load=V(load),channel=V(channel),mode=2,gain=V(gain),centre=V(centre),width=V(width),depth=V(depth),position=V(position),
               detent=V(detent),size=V(size),resistance=V(resistance),zone=V(zone),bias=V(bias),shape=shape.SelectedIndex,
               grind=push.IsChecked==true?V(grind):0,grindRpm=V(grindRpm),rpm=V(rpm),damper=V(damper),
               friction=V(friction),inertia=V(inertia),layout=index,assist=0,reset=V(resetPoint)}};
            if(seq){
               var a=next.o;a.gain=V(seqGain);a.width=100;a.position=50;a.bias=0;a.shape=0;
               a.depth=V(travel);a.size=V(snap);a.longitudinal=V(centering);
               a.detent=V(click);a.resistance=V(drag);a.grind=a.retention=0;
               a.damper=V(seqDamper);a.inertia=V(seqInertia);a.friction=V(seqFriction);
               next.o=a;
            }
            settings=next;
            map.InvalidateVisual();
        };
        // The two sequential fields remain in format 4 for backwards compatibility.
        if(setters.Count+2!=Profiles.Fields.Count)throw new InvalidOperationException("Profile controls incomplete.");
        AddProfiles(profilesPanel,values=>{
            loading=true;
            try{channel.Maximum=45;foreach(var pair in setters)pair.Value(values[pair.Key]);}
            finally{loading=false;publish();}
        });
        publish();
        void Begin(){
            if(!CanLoadCar())return;
            var win=Window.GetWindow(root);
            if(win==null)throw new InvalidOperationException("Open the SimHub settings window.");
            var o=settings.o;o.assist=1;
            bool send=settings.keys;
            string msg=Layout.All[o.layout].Name+" • The lever may move out of gear and across neutral during centring. Keep clear. Actual force may exceed the requested guide gain."+
              "\nAfter a recoverable interruption or game change the lever may re-centre automatically. STOP cancels recovery."+
              $"\nFull pattern ramps to {o.gain}%. Forces continue outside SimHub until STOP.";
            {
                if(o.grind>0)msg+="\nClutch pushback and grind enabled at "+o.grind+"% grind strength.";
                if(o.retention>0)msg+="\nLoaded detent and Y spring "+o.retention+"%, throttle boost up to "+o.load+" points. Release may be near neutral.";
                if(MessageBox.Show(win,msg+"\n"+(send?"Keys require a supported foreground game.":"Keys off.")+"\nClear the entire travel and keep a physical cutoff accessible. Start?",
                   "ShiftLab AB9",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            }
            if(!root.IsLoaded||!CanLoadCar()||!ReadyForOutput())return;
            monitorWanted=true;nextProbe=0;
            lockSettings(true);
            Start(InputHandle,o,send,settings.threshold);
        }

        lockSettings(Busy&&!readOnly);
        long nextText=0;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
        timer.Tick+=(s,e)=>{
            if(ended){timer.Stop();return;}
            UpdateVisibilityButton();
            var textTime=clock.ElapsedMilliseconds;
            if(textTime>=nextText||blocked||resetNeeded){
                nextText=textTime+200;
                live.Text=CompactStatus();
                if(expand.IsChecked==true)UpdateDetails();
            }
            bool idle=worker==null||!worker.IsAlive;
            lockSettings(!idle&&!readOnly);
            channel.IsEnabled=idle||readOnly;
            bool moving=!idle&&!readOnly&&(lastSample==null||lastSample.sample.phase!=0);
            width.IsEnabled=depth.IsEnabled=position.IsEnabled=bias.IsEnabled=!moving;
            map.InvalidateVisual();
        };

        root.Loaded+=(s,e)=>{
            panelLoaded=true;InstallWatcher();timer.Start();ShowRelease();

        };
        root.Unloaded+=(s,e)=>{timer.Stop();panelLoaded=false;prefs.Flush();};
        return savedPanel=new ScrollViewer{Content=root,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
    }
 }
}
