using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace ShiftLab {
 public sealed partial class Host {
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="MapVirtualKeyW",ExactSpelling=true)]
    static extern uint LabelForKey(uint code,uint mode);
    static string BindingLabel(int code){
        if(code>=186){
            char symbol=(char)(LabelForKey((uint)code,2)&0xffff);
            if(!char.IsControl(symbol)&&!char.IsWhiteSpace(symbol))return symbol.ToString();
        }
        return KeyMap.Name(code);
    }
    Window keyEditor;
    void EditKeys(Window owner,KeyMap current,Action<KeyMap> apply){
        if(keyEditor!=null){keyEditor.Activate();return;}
        var c=(int[])current.Codes.Clone();
        var panel=new StackPanel{Margin=new Thickness(16)};
        var w=new Window{Background=Night,Foreground=Brushes.White,FontFamily=Display,FontSize=16,Owner=owner,Title="Shift Lab • Keyboard mappings",Width=450,
            SizeToContent=SizeToContent.Height,MaxHeight=SystemParameters.WorkArea.Height*.9,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,
            Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
        panel.Children.Add(new TextBlock{Foreground=Brushes.White,Text="All car profiles • Select a key and press its replacement. Esc cancels capture. Clear disables that output. H-pattern and sequential can share keys. Neutral sends once after 50 ms in neutral while driving.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)});
        var note=new TextBlock{Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,MinHeight=34};
        var buttons=new Button[c.Length];
        var save=new Button{FontFamily=Display,FontWeight=FontWeights.Bold,Content="Save",MinWidth=70,Padding=new Thickness(7)};
        int listening=-1;
        void Refresh(){
            for(int i=0;i<c.Length;i++)if(buttons[i]!=null)buttons[i].Content=i==listening?"Press a key…":BindingLabel(c[i]);
            note.Text=KeyMap.Error(c);
            save.IsEnabled=listening<0&&note.Text=="";
        }
        foreach(int i in new[]{KeyMap.Neutral,1,2,3,4,5,6,7,0,9,10}){
            int id=i;
            var row=new DockPanel{Margin=new Thickness(0,2,0,2)};
            var b=buttons[i]=new Button{FontFamily=Display,FontWeight=FontWeights.Bold,MinWidth=120,MinHeight=28};
            StyleButton(b,Brushes.White);
            SettingHelp.Attach(b,"mapping");
            b.Click+=(s,e)=>{listening=id;Refresh();};
            var clear=new Button{FontFamily=Display,FontWeight=FontWeights.Bold,Content="Clear",MinWidth=64,Margin=new Thickness(6,0,0,0),ToolTip="Disable output for "+KeyMap.Labels[id]};
            StyleButton(clear,Brushes.White);
            clear.Click+=(s,e)=>{listening=-1;c[id]=0;Refresh();};
            DockPanel.SetDock(clear,Dock.Right);row.Children.Add(clear);
            DockPanel.SetDock(b,Dock.Right);row.Children.Add(b);
            row.Children.Add(SettingHelp.Label(new TextBlock{Foreground=Brushes.White,Text=KeyMap.Labels[i],VerticalAlignment=VerticalAlignment.Center},"mapping"));
            panel.Children.Add(row);
        }
        w.PreviewKeyDown+=(s,e)=>{
            if(listening<0){if(e.Key==Key.Escape)w.Close();return;}
            e.Handled=true;
            if(e.IsRepeat)return;
            if(e.Key!=Key.Escape){
                int n=KeyInterop.VirtualKeyFromKey(e.Key==Key.System?e.SystemKey:e.Key);
                if(Keyboard.Modifiers!=ModifierKeys.None||!KeyMap.Valid(n)){
                    note.Text="Press one key without Shift, Ctrl, Alt or Windows. Punctuation, arrows, navigation and numpad operators are supported.";return;
                }
                c[listening]=n;
            }
            listening=-1;Refresh();
        };
        panel.Children.Add(note);
        var bar=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
        var reset=new Button{FontFamily=Display,FontWeight=FontWeights.Bold,Content="Restore defaults",Padding=new Thickness(7)};
        SettingHelp.Attach(reset,"Restore defaults");
        reset.Click+=(s,e)=>{Array.Copy(KeyMap.Defaults,c,c.Length);listening=-1;Refresh();};
        save.Click+=(s,e)=>{
            lock(buttonGate){
                if(!CanEditKeys()){note.Text="Wait for monitoring or centring to finish before saving.";return;}
                try{prefs.SaveBindings(c);apply(new KeyMap(c));w.Close();}
                catch(Exception ex){note.Text=ex.Message;}
            }
        };
        bar.Children.Add(reset);
        var cancelButton=new Button{Content="Cancel",MinWidth=70};
        foreach(var button in new[]{reset,cancelButton,save})StyleButton(button,Brushes.White);
        cancelButton.Click+=(s,e)=>w.Close();
        bar.Children.Add(cancelButton);
        bar.Children.Add(save);panel.Children.Add(bar);Refresh();
        w.Closed+=(s,e)=>keyEditor=null;
        w.Show();keyEditor=w;
    }
 }
}
