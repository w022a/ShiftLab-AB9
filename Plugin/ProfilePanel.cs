// Shift Lab 0.20. Named profiles are explicit snapshots, independent of SimHub game selection.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace ShiftLab {
 public sealed partial class Host {
    bool CanLoadCar()=>Profiles.CanLoad(Busy&&!readOnly,changingMode||queued!=null||transferring||autoPending||handoff!=null||
        visibilityBusy||recovering,visibilityUnsafe||blocked||resetNeeded,ended);
    string NewProfileName(Window owner){
        var panel=new StackPanel{Margin=new Thickness(16)};
        var dialog=new Window{Title="Save profile as",Width=370,SizeToContent=SizeToContent.Height,
            ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Owner=owner,Content=panel,ShowInTaskbar=false};
        var name=new TextBox{MaxLength=60,MinHeight=28,Margin=new Thickness(0,6,0,12)};
        panel.Children.Add(new TextBlock{Text="Profile name"});panel.Children.Add(name);
        var actions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
        var save=new Button{Content="Save",IsDefault=true,MinWidth=85,Padding=new Thickness(6)};
        save.Click+=(s,e)=>{if(name.Text.Trim().Length>0)dialog.DialogResult=true;};
        actions.Children.Add(new Button{Content="Cancel",IsCancel=true,MinWidth=85,Padding=new Thickness(6),Margin=new Thickness(0,0,8,0)});
        actions.Children.Add(save);panel.Children.Add(actions);
        dialog.ContentRendered+=(s,e)=>name.Focus();
        return dialog.ShowDialog()==true?name.Text.Trim():null;
    }
    void AddProfiles(StackPanel panel,Action<Dictionary<string,int>> apply){
        var store=prefs.Cars;
        var list=new ComboBox{ToolTip="Car profile",MinHeight=28,Margin=new Thickness(0,3,0,4)};
        SettingHelp.Attach(list,"Profile");
        var note=new TextBlock{TextWrapping=TextWrapping.Wrap,FontSize=12,Margin=new Thickness(0,2,0,2)};
        var buttons=new WrapPanel();
        panel.Children.Add(list);panel.Children.Add(buttons);panel.Children.Add(note);
        void RefreshList(string name){
            list.ItemsSource=store.Names();list.SelectedItem=name;
            if(list.SelectedIndex<0)list.SelectedIndex=0;
        }
        string Choice()=>list.SelectedItem as string;
        Window Owner()=>Window.GetWindow(panel);
        bool Confirm(string text)=>MessageBox.Show(Owner(),text,"Shift Lab profiles",MessageBoxButton.YesNo,
            MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
        Button Add(string title,Action action){
            var button=new Button{Content=title,Padding=new Thickness(9,5,9,5),Margin=new Thickness(0,2,5,2)};
            SettingHelp.Attach(button,title);
            button.Click+=(s,e)=>{
                try{if(!ended)action();}
                catch(Exception ex){note.Text=ex.Message;}
            };
            buttons.Children.Add(button);return button;
        }
        var save=Add("Save",()=>{
            var name=Choice();
            if(!Confirm("Overwrite “"+name+"” with the current settings?"))return;
            store.Save(name,Profiles.Snapshot(prefs),true);note.Text="Saved • "+name;
        });
        Add("Save As",()=>{
            var name=NewProfileName(Owner());if(name==null||ended)return;
            store.Save(name,Profiles.Snapshot(prefs),false);
            RefreshList(name);note.Text="Saved • "+name;
        });
        Add("Load",()=>{
            if(!CanLoadCar()){note.Text="Stop output and wait for monitoring before loading.";return;}
            var name=Choice();var data=store.Load(name);
            int layout=data["layout"],gain=data[layout==Layout.Seq?"seqGain":"gain"];
            if(!Confirm($"Load “{name}” • {Layout.All[layout].Name} • {gain}% gain?\nThis replaces current tuning. Forces stay off."))return;
            // Reject any handover queued while the confirmation was visible.
            lock(buttonGate){
                if(!CanLoadCar()){note.Text="Session changed. Stop output and retry.";return;}
                System.Threading.Interlocked.Increment(ref generation);
                // Keep legacy profile fields readable without overriding global bindings.
                var existing=Profiles.Snapshot(prefs);
                data["seqDown"]=existing["seqDown"];data["seqUp"]=existing["seqUp"];
                prefs.Apply(data);
                apply(data);
            }
            note.Text="Loaded • "+name;
        });
        var delete=Add("Delete",()=>{
            var name=Choice();
            if(!Confirm("Delete “"+name+"”? Current settings will be kept."))return;
            store.Delete(name);RefreshList(Profiles.BuiltIn);note.Text="Deleted • "+name;
        });
        list.SelectionChanged+=(s,e)=>{
            save.IsEnabled=delete.IsEnabled=list.SelectedIndex>0;
            note.Text="Load applies the selected profile.";
        };
        try{RefreshList(Profiles.BuiltIn);}
        catch(Exception ex){note.Text=ex.Message;buttons.IsEnabled=false;}
    }
    string CompactStatus(){
        var full=Diagnostic();
        if(blocked||recovering||resetNeeded||handoff!=null||autoPending||!connected)
            return full.Split(new[]{"\nLast running sample"},StringSplitOptions.None)[0]+(prefs.Error.Length==0?"":"\n"+prefs.Error);
        var line=full.Split('\n')[0];
        var t=telemetry;
        string game=t==null?"Waiting for telemetry":!t.Fresh(clock.Elapsed.Ticks)?t.reason??"Telemetry stale":
            $"{t.speed:0} km/h   •   {t.rpm:0} rpm   •   clutch {t.clutch:0}%";
        return line+"\n"+deviceVisibility+game+(prefs.Error.Length==0?"":"\n"+prefs.Error);
    }
 }
}
