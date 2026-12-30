// SimHub inputs run independently of the settings page. No force command
// survives a stop, delayed dispatch or an incomplete ownership recovery.
using System;
using System.Threading;
using System.Windows;
using SimHub.Plugins;
namespace ShiftLab {
 public sealed partial class Host {
    volatile bool connected,recovering;

    Action<bool> lockSettings;
    long lastPress=-1000;
    int generation;
    volatile string buttonNotice="";
    long noticeUntil;
    void Reject(string why){
        DriverEvents.Record("button rejected • "+why);
        buttonNotice="Button • "+why;
        Interlocked.Increment(ref rejectionCount);
        Interlocked.Exchange(ref noticeUntil,clock.ElapsedMilliseconds+3500);
    }
    void RegisterActions(){
        foreach(var name in new[]{"ToggleForces","DisableForces","AutoCentreAndEngage"}){
            string cmd=name;
            this.AddAction("ShiftLab."+cmd,(a,b)=>{if(!Suspended)ObserveAction(cmd);},null);
        }
        this.AddAction("ShiftLab.ToggleFavorites",(a,b)=>{if(!Suspended)CycleFavorites();},null);
        // Keep 1.28 assignments working without offering a second mapping.
        PluginManager.AddAction("ShiftLab.ToggleSequential",typeof(Host),(a,b)=>{if(!Suspended)CycleFavorites();},null,true);
        this.AttachDelegate("ShiftLab.Connected",()=>connected);
        this.AttachDelegate("ShiftLab.ForcesActive",()=>connected&&!readOnly&&!cancel);
        this.AttachDelegate("ShiftLab.Pattern",()=>Layout.All[settings?.o.layout??0].Name);
        this.AttachDelegate("ShiftLab.PhysicalGear",()=>connected?(lastSample?.sample.gear??0):0);
        this.AttachDelegate("ShiftLab.RecoveryPending",()=>autoPending);
        this.AttachDelegate("ShiftLab.Fault",()=>blocked||resetNeeded||recovering);
        this.AttachDelegate("ShiftLab.Status",()=>Diagnostic());
    }
    volatile bool panelLoaded,transferring;
    readonly object buttonGate=new object();
    sealed class Request {internal object snapshot;internal long sent;internal int ticket;}
    Request queued;
    // Called by the monitor thread after SlClose, using that session's HWND.
    // No dependency on a visible settings page or a UI dispatch for engagement.
    void FinishMonitor(IntPtr hwnd){
        Request request;
        lock(buttonGate){request=queued;queued=null;transferring=request!=null;}
        if(request==null||Suspended){transferring=false;return;}
        try{
            var a=settings;
            long age=clock.ElapsedMilliseconds-request.sent;
            DriverEvents.Record($"button handover {age} ms • monitor window {hwnd!=IntPtr.Zero}");
            if(ended||cancel||request.ticket!=Volatile.Read(ref generation)){Reject("Handover cancelled");return;}
            if(a==null||a!=request.snapshot){Reject("Settings changed during handover");return;}
            if(age<0||age>500){Reject("Handover expired");return;}
            if(hwnd==IntPtr.Zero||!Conflict.CanArmButton(readOnly,
                  blocked||resetNeeded||recovering,cancel,age)){
                Reject("Monitor release or controller ownership not confirmed");return;
            }
            var o=a.o;o.assist=1;
            if(Interlocked.CompareExchange(ref claimed,1,0)!=0){Reject("Session already claimed");return;}
            readOnly=false;
            guideNotice="";Interlocked.Exchange(ref noticeUntil,0);
            monitorWanted=true;nextProbe=0;
            Run(hwnd,o,a.keys,a.threshold,request.sent,a);
        }catch(Exception e){Reject("Handover failed • "+e.Message);}
        finally{transferring=false;}
    }
    // Use the same dropdown as manual selection. Only the dispatcher touches WPF.
    Action<int> selectPattern;
    volatile bool changingMode;
    bool ModeBlocked()=>ended||blocked||resetNeeded||recovering||visibilityBusy||visibilityUnsafe||
        stalled||autoPending||handoff!=null||transferring||!monitorWanted;
    sealed class LayoutChange {
        internal long sent;
        internal Action apply;
        internal volatile object accepted;
    }
    volatile LayoutChange pendingLayout;
    void ToggleMode(long sent,int ticket,int requestedLayout,Action loadProfile=null){
        var ui=Application.Current?.Dispatcher;
        var before=settings;
        if(!Layout.Supported(requestedLayout)||(loadProfile==null&&before?.o.layout==requestedLayout))return;
        var old=worker;
        bool restart=!readOnly;
        lock(buttonGate){
            if(changingMode||queued!=null||ModeBlocked()||before==null||selectPattern==null||
               ui==null||ui.HasShutdownStarted||!connected||!Busy||cancel||
               (restart&&lastSample?.sample.phase!=0)||sent-Interlocked.Read(ref lastPress)<400||
               generation!=ticket){
                Reject("Wait for monitoring or a settled pattern");return;
            }
            changingMode=true;
            Interlocked.Exchange(ref lastPress,sent);
        }
        var change=new LayoutChange{sent=sent};
        void Apply(){
            try{
                lock(switchGate){
                    if(generation!=ticket||cancel||ModeBlocked()||clock.ElapsedMilliseconds-sent>500||
                       settings!=before||worker!=old||InputHandle==IntPtr.Zero||!Busy||
                       (restart?(pendingLayout!=change||connected||readOnly||Volatile.Read(ref claimed)!=1):
                                (!connected||!readOnly))){
                        Reject("Mode change expired or cancelled");return;
                    }
                    if(loadProfile==null)selectPattern(requestedLayout);else loadProfile();
                    var next=settings;
                    if(next==null||next.o.layout!=requestedLayout||generation!=ticket||cancel||ModeBlocked()){
                        Reject("Mode selection cancelled");return;
                    }
                    DriverEvents.Record("mode selected • "+Layout.All[requestedLayout].Name+" • restart "+restart);
                    change.accepted=next;
                }
            }catch(Exception e){Reject("Mode change failed • "+e.Message);}
            finally{if(!restart||pendingLayout==change)changingMode=false;}
        }
        change.apply=Apply;
        try{
            if(!restart){ui.BeginInvoke(new Action(Apply));return;}
            // Only the input worker can silence the old layout and start the new one.
            lock(buttonGate){
                if(cancel||worker!=old||!connected||readOnly||ticket!=generation||ModeBlocked()||
                   lastSample?.sample.phase!=0||settings!=before||Volatile.Read(ref claimed)!=1){
                    changingMode=false;Reject("Active session changed");return;
                }
                pendingLayout=change;
            }
            LayoutQueued(change);
        }catch(Exception e){changingMode=false;Reject("Mode dispatch failed • "+e.Message);}
    }
    partial void LayoutQueued(LayoutChange change);
    void Dispatch(string command,ref Intent intent){
        long sent=clock.ElapsedMilliseconds;
        int ticket=Volatile.Read(ref generation);
        var preview=CancelPreview();
        if(preview!=null&&command=="ToggleForces"&&readOnly){
            intent=Intent.Stop;return;
        }
        bool stop=command=="DisableForces"||(command=="ToggleForces"&&(changingMode||autoPending||(Busy&&(!readOnly||transferring)&&(!recovering||settings!=null))));
        if(stop){intent=Intent.Stop;Interlocked.Exchange(ref lastPress,sent);Stop();}
        DriverEvents.Record($"button {command} • panel loaded {panelLoaded} • connected {connected} • monitor {readOnly} • {ForegroundInfo()}");
        if(stop){DriverEvents.Record("button STOP requested");return;}
        if(visibilityBusy){Reject("Visibility check in progress");return;}
        if(ended||blocked){Reject("Closed or hard interlock");return;}
        if(recovering||resetNeeded){
            intent=Intent.Verify;
            var ui=Application.Current?.Dispatcher;
            if(ui==null||ui.HasShutdownStarted){Reject("No reset dispatcher");return;}
            DriverEvents.Record("button requests verification or monitoring only");
            ui.BeginInvoke(new Action(()=>{
                try{
                    long age=clock.ElapsedMilliseconds-sent;
                    DriverEvents.Record("reset dispatch "+age+" ms");
                    if(ended||blocked||ticket!=Volatile.Read(ref generation)||age>500){Reject("Reset expired or cancelled");return;}
                    if(recovering||resetNeeded)MonitorAgain();else Reject("Already reset");
                }catch(Exception e){Reject(e.Message);}
            }));
            return;
        }
        lock(buttonGate){
            if(changingMode){Reject("Mode change in progress");return;}
            if(queued!=null){
                if(command=="ToggleForces"){intent=Intent.Stop;queued=null;Stop();Reject("Pending start cancelled");}
                else Reject("Already pending");
                return;
            }
            if(sent-Interlocked.Read(ref lastPress)<400){Reject("Button debounce");return;}
            var a=settings;
            if(a==null){Reject("Settings unavailable");return;}
            if(!connected||!readOnly||!Busy||cancel){Reject("Wait for input monitoring");return;}
            if(blocked||ended||resetNeeded||recovering||ticket!=Volatile.Read(ref generation)){
                Reject("Cancelled or controller unavailable");return;
            }
            Interlocked.Exchange(ref lastPress,sent);
            Volatile.Write(ref queued,new Request{snapshot=a,sent=sent,ticket=ticket});
            DriverEvents.Record("button queued on input worker");
        }
    }
    bool VerifyRelease(IntPtr hwnd,bool automatic=false,long deadline=0){
        if(automatic&&deadline==0)deadline=clock.ElapsedMilliseconds+RecoveryCycle.WindowMs;
        int rc=0;
        for(int attempt=1;;attempt++){
            if(ended)return false;
            if(attempt>1&&(clock.ElapsedMilliseconds>=deadline||cancel||stalled||blocked||visibilityBusy||visibilityUnsafe))break;
            try{rc=SlRecover(hwnd);}catch(Exception e){rc=0;DriverEvents.Record("Verification failed • "+e.Message);}
            try{DriverEvents.Record($"stop verification {attempt} • result {rc} • "+Error());}catch{}
            // Only retry a busy acquisition. No retry for a changed device,
            // missing stop confirmation or an error after acquiring the base.
            if(rc!=3||!automatic||clock.ElapsedMilliseconds>=deadline||cancel||stalled||blocked)break;
            status=$"AB9 busy • retrying stop verification ({attempt+1}) • Toggle or STOP cancels restart";
            long until=Math.Min(deadline,clock.ElapsedMilliseconds+RecoveryCycle.Backoff(attempt));
            while(clock.ElapsedMilliseconds<until&&!ended&&!cancel&&!stalled&&!blocked)WaitForRetry();
            if(cancel||stalled||blocked)break;
        }
        if(rc!=1)try{lastFault+="\nLast verification • "+Error();}catch{}
        if(rc==1){
            Interlocked.Exchange(ref claimed,0);
            status="Driver reports stopped • returning to monitoring. Press again to engage.";
            resetNeeded=false;recovering=false;
        }else if(rc==2||rc==3){
            status="Stop unconfirmed • cut power and investigate. Reset or Toggle can only verify release.";
        }else{
            blocked=true;recovering=false;status="Release verification failed.";
        }
        return rc==1;
    }
    void RetryVerification(){
        if(Busy||ended||blocked||!recovering){Reject("Verification busy or unavailable");return;}
        var handle=InputHandle;
        if(handle==IntPtr.Zero){Reject("Verification window unavailable");return;}
        worker=new Thread(()=>VerifyRelease(handle)){IsBackground=true,Name="ShiftLab • stop verification"};
        worker.Start();
    }
 }
}
