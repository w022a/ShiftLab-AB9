// GPL-3.0. Keep SimHub's axis picker and axis access on the settings dispatcher.
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
using System.Windows.Media;
using SimHub.Plugins.UI.Axis;
namespace ShiftLab {
 public sealed partial class Host {
    const string GameInputLabel="GAME INPUT",DirectLabel="DIRECT";
    const int DiagramHeadingSize=15;
    static string PedalPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShiftLab","pedals-v1.txt");
    PedalConfig pedalConfig=new PedalConfig();
    volatile AxisSnapshot axisSample;
    AxisAssignment clutchAxis,throttleAxis;
    DispatcherTimer pedalTimer;
    void LoadPedals(){
        try{pedalConfig=PedalConfig.Load(PedalPath);}
        catch(Exception e){pedalConfig=new PedalConfig{axes=true};DriverEvents.Record("Pedal settings unreadable • "+e.Message);}
        axisSample=pedalConfig.axes?AxisSnapshot.Empty:null;
    }
    static AxisAssignment Assign(string name,int direction){
        var move=(AxisMovement)direction;
        return new AxisAssignment{AxisMovement=move,AxisName=string.IsNullOrEmpty(name)||!Enum.IsDefined(typeof(AxisMovement),move)?null:name};
    }
    static double ReadPedal(AxisAssignment axis){
        try{return axis==null||string.IsNullOrEmpty(axis.AxisName)?double.NaN:PedalValues.Percent(axis.GetValue());}
        catch{return double.NaN;}
    }
    void SamplePedals(){
        if(ended||Suspended||!pedalConfig.axes){pedalTimer?.Stop();return;}
        axisSample=new AxisSnapshot(clock.Elapsed.Ticks,new PedalValues(ReadPedal(clutchAxis),ReadPedal(throttleAxis)));
    }
    void StartPedals(){
        pedalTimer?.Stop();
        clutchAxis=throttleAxis=null;
        axisSample=pedalConfig.axes?AxisSnapshot.Empty:null;
        if(ended||powerOff||!pedalConfig.axes)return;
        try{
            clutchAxis=Assign(pedalConfig.clutch,pedalConfig.clutchMotion);
            throttleAxis=Assign(pedalConfig.throttle,pedalConfig.throttleMotion);
            if(pedalTimer==null){
                pedalTimer=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(12)};
                pedalTimer.Tick+=(s,e)=>SamplePedals();
            }
            pedalTimer.Start();
        }catch(Exception ex){DriverEvents.Record("Controller axes unavailable • "+ex.Message);}
    }
    FrameworkElement PedalHeader(Canvas stage,Diagram diagram){
        var cog=new Button{Width=148,Height=27,Background=Brushes.Transparent,Cursor=System.Windows.Input.Cursors.Hand,
            Template=Template("Button","<Border Background='Transparent' Padding='10,0,10,0'><ContentPresenter HorizontalAlignment='Stretch' VerticalAlignment='Center'/></Border>")};
        // Same 11-unit inset as the gate heading (border + padding + text margin).
        var row=new DockPanel{LastChildFill=true};
        var header=new TextBlock{FontFamily=Display,FontSize=DiagramHeadingSize,FontWeight=FontWeights.Bold,Foreground=Brushes.White};
        header.Inlines.Add(new Run("PEDALS"));
        var icon=new TextBlock{Text="\uE713",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=12,
            FontWeight=FontWeights.Normal,Foreground=Cyan,Margin=new Thickness(4,0,6,0)};
        header.Inlines.Add(new InlineUIContainer(icon){BaselineAlignment=BaselineAlignment.Center});
        row.Children.Add(header);
        var value=new TextBlock{FontFamily=Display,FontSize=DiagramHeadingSize,FontWeight=FontWeights.Bold,
            TextAlignment=TextAlignment.Right,Foreground=Brushes.LightSteelBlue};
        // Match the heading's line metrics without occupying horizontal space.
        value.Inlines.Add(new Run("\u200B"));
        var source=new Run{FontSize=13,FontWeight=FontWeights.Normal};
        value.Inlines.Add(source);
        row.Children.Add(value);
        cog.Content=row;Place(stage,cog,DesignerGeometry.ColumnX+1,5);
        void Refresh(){
            source.Text=pedalConfig.axes?DirectLabel:GameInputLabel;
            cog.ToolTip="Pedal input • "+source.Text+"\nClick to configure clutch and throttle.";
            System.Windows.Automation.AutomationProperties.SetName(cog,"Pedal input settings, "+source.Text);
            diagram.InvalidateVisual();
        }
        Refresh();StartPedals();
        cog.Click+=(s,e)=>{
            if(ended||Suspended)return;
            try{OpenPedalEditor(stage,Refresh);}
            catch(Exception ex){MessageBox.Show("SimHub could not open its axis picker. "+ex.Message,"Pedal input");}
        };
        return cog;
    }
    Border pedalEditor;
    void OpenPedalEditor(Canvas stage,Action refresh){
        if(pedalEditor!=null){stage.Children.Remove(pedalEditor);pedalEditor=null;return;}
        var content=new StackPanel();
        var box=new Border{Width=410,Padding=new Thickness(14),Background=Night,BorderBrush=Cyan,BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(7),Child=content};
        var c=Assign(pedalConfig.clutch,pedalConfig.clutchMotion);
        var t=Assign(pedalConfig.throttle,pedalConfig.throttleMotion);
        TextBlock Label(string text,Brush b)=>new TextBlock{Text=text,Foreground=b,FontFamily=Display,FontSize=16,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
        content.Children.Add(Label("PEDAL INPUT",Cyan));
        var tabs=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,6,0,6)};
        content.Children.Add(tabs);
        Button Add(StackPanel parent,string text){
            var b=new Button{Content=text};StyleButton(b);parent.Children.Add(b);return b;
        }
        var game=Add(tabs,GameInputLabel);var axes=Add(tabs,DirectLabel);
        var rows=new StackPanel();content.Children.Add(rows);
        TextBlock Row(string name,AxisAssignment a){
            var r=new DockPanel{Margin=new Thickness(0,5,0,5)};rows.Children.Add(r);
            var title=Label(name,Brushes.White);title.Width=68;r.Children.Add(title);
            var amount=Label("—",Cyan);amount.Width=45;amount.TextAlignment=TextAlignment.Right;
            DockPanel.SetDock(amount,Dock.Right);r.Children.Add(amount);
            var clear=new Button{Content="×",ToolTip="Clear "+name.ToLowerInvariant()+" assignment"};
            StyleButton(clear);clear.Padding=new Thickness(6,2,6,2);DockPanel.SetDock(clear,Dock.Right);r.Children.Add(clear);
            clear.Click+=(s,e)=>{a.AxisName=null;a.AxisMovement=AxisMovement.None;};
            var picker=new AxisPickerControl{Axis=a,MinHeight=32};
            System.Windows.Automation.AutomationProperties.SetName(picker,"Assign "+name);
            r.Children.Add(picker);return amount;
        }
        var cp=Row("Clutch",c);var tp=Row("Throttle",t);
        var explain=Label("",Brushes.LightSteelBlue);content.Children.Add(explain);
        var error=Label("",Amber);content.Children.Add(error);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        content.Children.Add(buttons);
        var cancelButton=Add(buttons,"Cancel");var save=Add(buttons,"Save");save.Foreground=save.BorderBrush=Cyan;
        bool use=false;
        void Choose(bool value){
            use=value;rows.Visibility=value?Visibility.Visible:Visibility.Collapsed;
            axes.Foreground=axes.BorderBrush=value?Cyan:Brushes.SlateGray;
            game.Foreground=game.BorderBrush=value?Brushes.SlateGray:Cyan;
            explain.Text=value?"Read controller axes in and out of games. Assign either or both pedals. Check that each reads 0% released and 100% pressed. Missing axes stay unavailable.":"Both pedals follow live game data. Any saved controller assignments are kept.";
        }
        game.Click+=(s,e)=>Choose(false);axes.Click+=(s,e)=>Choose(true);Choose(pedalConfig.axes);
        var preview=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
        void Close(){preview.Stop();stage.Children.Remove(box);if(pedalEditor==box)pedalEditor=null;}
        void Update(){
            if(ended||Suspended||settings?.o.layout==Layout.Seq){Close();return;}
            save.IsEnabled=CanLoadCar();
            if(!save.IsEnabled)error.Text="Stop forces before saving a pedal input change.";
            else if(error.Text.StartsWith("Stop forces"))error.Text="";
            if(use){cp.Text=PedalValues.Display(ReadPedal(c));tp.Text=PedalValues.Display(ReadPedal(t));}
        }
        preview.Tick+=(s,e)=>Update();
        cancelButton.Click+=(s,e)=>Close();
        save.Click+=(s,e)=>{
            if(Suspended||ended||!CanLoadCar())return;
            var cfg=new PedalConfig{axes=use,clutch=c.AxisName,clutchMotion=(int)c.AxisMovement,throttle=t.AxisName,throttleMotion=(int)t.AxisMovement};
            try{cfg.Save(PedalPath);}catch(Exception ex){error.Text=ex.Message;return;}
            pedalConfig=cfg;StartPedals();refresh();Close();
        };
        box.Unloaded+=(s,e)=>{preview.Stop();if(pedalEditor==box)Close();};
        box.PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;Close();}};
        Panel.SetZIndex(box,999);pedalEditor=box;Place(stage,box,392,35);preview.Start();Update();
    }
 }
}
