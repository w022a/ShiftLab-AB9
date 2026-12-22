using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
    KeyMap EditKeys(Window owner,KeyMap current){
        var c=(int[])current.Codes.Clone();
        var panel=new StackPanel{Margin=new Thickness(16)};
        var w=new Window{FontFamily=Display,FontSize=16,Owner=owner,Title="Shift Lab • Keyboard mappings",Width=450,
            SizeToContent=SizeToContent.Height,MaxHeight=SystemParameters.WorkArea.Height*.9,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,
            Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
        panel.Children.Add(new TextBlock{Text="All car profiles • Select a key and press its replacement. Esc cancels capture. Clear disables that output. H-pattern and sequential can share keys. Neutral sends once after 50 ms in neutral while driving.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)});
        var note=new TextBlock{TextWrapping=TextWrapping.Wrap,MinHeight=34};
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
            SettingHelp.Attach(b,"mapping");
            b.Click+=(s,e)=>{listening=id;Refresh();};
            var clear=new Button{FontFamily=Display,FontWeight=FontWeights.Bold,Content="Clear",MinWidth=64,Margin=new Thickness(6,0,0,0),ToolTip="Disable output for "+KeyMap.Labels[id]};
            clear.Click+=(s,e)=>{listening=-1;c[id]=0;Refresh();};
            DockPanel.SetDock(clear,Dock.Right);row.Children.Add(clear);
            DockPanel.SetDock(b,Dock.Right);row.Children.Add(b);
            row.Children.Add(SettingHelp.Label(new TextBlock{Text=KeyMap.Labels[i],VerticalAlignment=VerticalAlignment.Center},"mapping"));
            panel.Children.Add(row);
        }
        w.PreviewKeyDown+=(s,e)=>{
            if(listening<0)return;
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
                if(!CanLoadCar()){note.Text="Stop forces and wait for monitoring before saving.";return;}
                try{prefs.SaveBindings(c);w.DialogResult=true;}
                catch(Exception ex){note.Text=ex.Message;}
            }
        };
        bar.Children.Add(reset);
        bar.Children.Add(new Button{FontFamily=Display,FontWeight=FontWeights.Bold,Content="Cancel",IsCancel=true,Margin=new Thickness(8,0,8,0),Padding=new Thickness(7)});
        bar.Children.Add(save);panel.Children.Add(bar);Refresh();
        return w.ShowDialog()==true?new KeyMap(c):current;
    }
 }
}
