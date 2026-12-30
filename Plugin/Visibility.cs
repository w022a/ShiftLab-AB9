using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
namespace ShiftLab {
 public sealed partial class Host {
    static readonly string keepPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShiftLab-AB9-Visibility","keep-visible");
    volatile bool visibilityStarted,visibilityBusy,gameRunning,visibilityUnsafe;
    volatile string visibilityText="Waiting for startup check";
    volatile int visibilityState;
    volatile bool optedIn;
    static long StartStamp(){
        using(var p=Process.GetCurrentProcess())return p.StartTime.ToUniversalTime().Ticks;
    }
    VisibilityAction AvailableAction()=>!visibilityStarted||visibilityBusy||visibilityUnsafe||ended
        ?VisibilityAction.None:VisibilityPolicy.Action(visibilityState,optedIn);
    void SelectVisibility(VisibilityAction choice,Window owner){
        if(choice==VisibilityAction.None||choice!=AvailableAction())return;
        if(choice==VisibilityAction.Restore){VisibilityRequest(true);return;}
        bool enable=choice==VisibilityAction.Enable;
        try{
            VisibilityPolicy.Choose(keepPath,!enable,StartStamp());
            optedIn=enable;
            visibilityText=enable?"Auto-hide scheduled for next SimHub startup":"Auto-hide cancelled";
            if(enable)MessageBox.Show(owner,"Close all games, then restart SimHub now for this change to take effect.",
                "Restart SimHub required",MessageBoxButton.OK,MessageBoxImage.Information);
        }catch(Exception ex){MessageBox.Show(owner,ex.Message,"Visibility preference");}
    }
    bool GameOpen(){
        try{
            if(gameRunning||processDetected||PluginManager.GameManager?.GameProcessDetected==true)return true;
            if(Interlocked.Read(ref updates)==0){
                var running=PluginManager.GetPropertyValue("DataCorePlugin.GameRunning");
                if(running==null||Convert.ToBoolean(running))return true;
            }
            return VisibilityTargets().BlockVisibility(gameRunning,processDetected,
                PluginManager.GameManager?.GameProcessDetected==true,AnyGameProcess);
        }catch{return true;}
    }
    bool Allowed()=>VisibilityPolicy.MayChange(gameRunning,!Busy&&!connected&&Volatile.Read(ref claimed)==0,
        ended,blocked||recovering||visibilityUnsafe);
    int RunVisibilityTool(bool restore,bool write,ref bool attemptedWrite){
        string exe=Path.Combine(Path.GetDirectoryName(typeof(Host).Assembly.Location),"AB9Visibility","AB9-Visibility.exe");
        string token=Guid.NewGuid().ToString("N");
        using(var permit=new EventWaitHandle(false,EventResetMode.ManualReset,@"Local\ShiftLabAB9"+token)){
            string args=write?(restore?"--restore ":"--hide ")+token:"--check";
            var start=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(exe)};
            if(write&&Allowed()&&!GameOpen()){permit.Set();attemptedWrite=true;}
            using(var proc=Process.Start(start)){
                while(!proc.WaitForExit(100)){
                    if(write&&(!Allowed()||GameOpen()))permit.Reset();
                    if(ended)permit.Reset();
                }
                return proc.ExitCode;
            }
        }
    }
    void VisibilityRequest(bool restore){
        if(Suspended||visibilityBusy||ended||recovering||blocked||visibilityUnsafe)return;
        if(restore){
            if(GameOpen()){MessageBox.Show("Close games and wait for SimHub to report no game before restoring.");return;}
            if(MessageBox.Show("Stop output, release the base and restore ordinary DirectInput visibility for this AB9 model? Auto-hide will remain off after restart.",
                 "Restore AB9 visibility",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        }
        if(visibilityBusy||ended||blocked||recovering)return;
        visibilityBusy=true;visibilityStarted=true;
        if(restore)Stop();
        visibilityText=restore?"Stopping output for restore…":"Checking AB9 visibility…";
        var task=new Thread(()=>{
            bool attemptedWrite=false;
            try{
                if(restore){
                    var old=worker;
                    if(old!=null&&old.IsAlive&&!old.Join(3000))throw new InvalidOperationException("Release still pending. Retry after verified stop.");
                }
                if(ended)return;
                if(IntPtr.Size!=4||SlAbi()!=203)throw new InvalidOperationException("Install the matching ABI 203 native DLL");
                long requested=VisibilityPolicy.RequestTime(keepPath);
                optedIn=requested>0;
                bool due=optedIn&&VisibilityPolicy.Due(requested,StartStamp());
                bool may=(restore||due)&&Allowed()&&!GameOpen();
                if(restore&&!may)throw new InvalidOperationException("Restore blocked. Close games and verify release.");
                if(restore){VisibilityPolicy.Choose(keepPath,true,0);optedIn=false;}
                bool write=restore||(due&&may);
                int rc=RunVisibilityTool(restore,write,ref attemptedWrite);
                visibilityState=rc;
                if(write && rc!=10 && rc!=11 && rc!=12 && rc!=14)visibilityUnsafe=true;
                visibilityText=rc==11?"Hidden • both probes verified":rc==10?(restore?"Visible • restored":"Visible") :
                    rc==14?"Visible • hide rolled back":rc==12?"No change • inspect AB9-report.txt":
                    visibilityUnsafe?"Restore unconfirmed • close SimHub and use recovery utility":"Visibility unverified • check AB9 connection";
                if(!optedIn)visibilityText+=" • auto-hide off";
                else if(!write)visibilityText+=" • auto-hide deferred until restart";
            }catch(Exception ex){if(attemptedWrite){visibilityUnsafe=true;visibilityState=0;}visibilityText="Visibility check • "+ex.Message;}
            finally{
                DriverEvents.Record(visibilityText);
                visibilityBusy=false;
                if(!restore){
                    try{WakeMonitor();}
                    catch(Exception ex){DriverEvents.Record("startup • monitor dispatch unavailable • "+ex.Message);}
                }
            }
        }){IsBackground=true,Name="ShiftLab • AB9 visibility"};
        try{task.Start();}catch{visibilityUnsafe=true;visibilityBusy=false;throw;}
    }
 }
}
