// Shift Lab 0.20. Named profiles are explicit snapshots, independent of SimHub game selection.
using System.Windows.Media;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace ShiftLab {
 public sealed partial class Host {
    bool ActiveReady()=>Busy&&!readOnly&&!cancel&&connected&&!ModeBlocked()&&!changingMode&&queued==null&&lastSample?.sample.phase==0;
    bool CanEditKeys()=>CanLoadCar()||ActiveReady();
    bool CanLoadCar()=>Profiles.CanLoad(Busy&&!readOnly,changingMode||queued!=null||transferring||autoPending||handoff!=null||
        visibilityBusy||recovering,visibilityUnsafe||blocked||resetNeeded,ended);
    string NewProfileName(Window owner){
        var panel=new StackPanel{Margin=new Thickness(16)};
        var dialog=new Window{FontFamily=Display,FontSize=16,Title="Save profile as",Width=370,SizeToContent=SizeToContent.Height,
            ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Owner=owner,Content=panel,ShowInTaskbar=false};
        var name=new TextBox{MaxLength=60,MinHeight=28,Margin=new Thickness(0,6,0,12)};
        panel.Children.Add(new TextBlock{Text="Profile name"});panel.Children.Add(name);
        var actions=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right};
        var save=new Button{FontFamily=Display,FontWeight=FontWeights.Bold,Content="Save",IsDefault=true,MinWidth=85,Padding=new Thickness(6)};
        save.Click+=(s,e)=>{if(name.Text.Trim().Length>0)dialog.DialogResult=true;};
        actions.Children.Add(new Button{FontFamily=Display,FontWeight=FontWeights.Bold,Content="Cancel",IsCancel=true,MinWidth=85,Padding=new Thickness(6),Margin=new Thickness(0,0,8,0)});
        actions.Children.Add(save);panel.Children.Add(actions);
        dialog.ContentRendered+=(s,e)=>name.Focus();
        return dialog.ShowDialog()==true?name.Text.Trim():null;
    }
    Action AddProfiles(Button anchor,Action<Dictionary<string,int>> apply){
        var store=prefs.Cars;
        var menu=new StackPanel();
        var popup=Flyout(anchor,menu);
        string active=Profiles.BuiltIn,choice=active;
        var baseline=Profiles.Snapshot();
        Window Owner()=>Window.GetWindow(anchor);
        bool Confirm(string text)=>MessageBox.Show(Owner(),text,"ShiftLab AB9",MessageBoxButton.YesNo,
            MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
        void Caption(){
            var now=Profiles.Snapshot(prefs);
            bool dirty=false;
            foreach(var pair in baseline)if(pair.Key!="seqDown"&&pair.Key!="seqUp"&&now[pair.Key]!=pair.Value){dirty=true;break;}
            anchor.Content=(active.Length>21?active.Substring(0,20)+"…":active)+(dirty?" *":"")+"   ▾";
        }
        void Select(string name){active=choice=name;baseline=Profiles.Snapshot(prefs);Caption();}
        void Fail(string reason)=>MessageBox.Show(Owner(),reason,"ShiftLab profiles",MessageBoxButton.OK,MessageBoxImage.Information);
        bool CanSwitch()=>CanLoadCar()||ActiveReady();
        void Load(){
            if(!CanSwitch()){Fail("Wait for monitoring or a settled pattern.");return;}
            bool restart=ActiveReady();
            int ticket=generation;
            string name=choice;var data=store.Load(name,favorites);
            int layout=data["layout"],gain=data[layout==Layout.Seq?"seqGain":"gain"];
            var note=restart?"Forces will stop, then the lever will automatically re-centre and re-engage. Keep clear.":"Forces stay off.";
            if(!Confirm($"Load “{name}” • {Layout.All[layout].Name} • {gain}% overall force?\nThis replaces current tuning. "+note))return;
            void Install(){
                var current=Profiles.Snapshot(prefs);
                data["seqDown"]=current["seqDown"];data["seqUp"]=current["seqUp"];
                prefs.Apply(data);apply(data);Select(name);
            }
            if(ticket!=generation||!(restart?ActiveReady():CanLoadCar())){Fail("Session changed. Select the profile again.");return;}
            CancelPreview();
            var observation=new Observation{action=Intent.Change,profile=name,expectedOn=restart,
                previousFault=lastFault,rejected=System.Threading.Volatile.Read(ref rejectionCount)};
            if(restart){
                ToggleMode(clock.ElapsedMilliseconds,ticket,layout,Install);
                ShowObservation(observation);
                return;
            }
            lock(buttonGate){
                if(ticket!=generation||!CanLoadCar())throw new InvalidOperationException("Session changed. Select the profile again.");
                System.Threading.Interlocked.Increment(ref generation);
                Install();
            }
            ShowObservation(observation);
        }
        void Save(bool overwrite){
            string name=overwrite?choice:NewProfileName(Owner());
            if(name==null||ended)return;
            if(overwrite&&!Confirm("Overwrite “"+name+"” with the current settings?"))return;
            store.Save(name,Profiles.Snapshot(prefs),overwrite);Select(name);
        }
        void Delete(){
            if(!Confirm("Delete “"+choice+"”? Current tuning will be kept."))return;
            store.Delete(choice);
            if(choice==active){active=Profiles.BuiltIn;baseline=Profiles.Snapshot();Caption();}
        }
        void Populate(){
            menu.Children.Clear();
            foreach(string name in store.Names()){
                var item=Entry(menu,(name==active?"✓   ":"      ")+name,()=>{choice=name;Populate();});
                if(name==choice)item.Background=Slate;
                if(name==active)item.Foreground=Cyan;
            }
            menu.Children.Add(new Border{Background=Cyan,Height=1,Margin=new Thickness(7,5,7,5)});
            void Command(string title,Action run,bool allowed=true){
                var b=Entry(menu,title,()=>{
                    popup.IsOpen=false;
                    try{if(!ended)run();}catch(Exception ex){Fail(ex.Message);}
                });
                b.IsEnabled=allowed;
            }
            Command("Load",Load,CanSwitch());
            if(!CanSwitch())menu.Children.Add(new TextBlock{Foreground=Brushes.LightSlateGray,Text="Wait for monitoring or a settled pattern.",Margin=new Thickness(9,0,5,4)});
            Command("Save",()=>Save(true),choice!=Profiles.BuiltIn);
            Command("Save as…",()=>Save(false));
            Command("Delete…",Delete,choice!=Profiles.BuiltIn);
        }
        anchor.Click+=(s,e)=>{
            try{choice=active;Populate();popup.IsOpen=true;}catch(Exception ex){Fail(ex.Message);}
        };
        Caption();return Caption;
    }
    string CompactStatus(){
        var full=Diagnostic();
        if(blocked||recovering||resetNeeded||handoff!=null||autoPending||!connected)
            return full.Split(new[]{"\nLast running sample"},StringSplitOptions.None)[0]+(prefs.Error.Length==0?"":"\n"+prefs.Error);
        var line=full.Split('\n')[0];
        var t=telemetry;
        string game=t==null?"Waiting for telemetry":!t.Fresh(clock.Elapsed.Ticks)?t.reason??"Telemetry stale":
            $"{t.speed:0} km/h   •   {t.rpm:0} rpm   •   clutch {PedalValues.Display(AxisSnapshot.Select(axisSample,t,clock.Elapsed.Ticks).clutch)}";
        return line+"\n"+deviceVisibility+configurationPort.Status+" • "+game+(prefs.Error.Length==0?"":"\n"+prefs.Error);
    }
 }
}
