// Session changes run on SimHub's UI thread. Only explicit, confirmed
// starts can request keys or exclusive acquisition.
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
namespace ShiftLab {
 public sealed partial class Host {
    DispatcherTimer watchDevices;
    System.Threading.Timer startupTimer;
    // Owned by this plugin on the SimHub UI dispatcher. DirectInput needs
    // a real top-level HWND, even for background, input-only acquisition.
    HwndSource inputWindow;
    IntPtr InputHandle=>inputWindow==null||inputWindow.IsDisposed?IntPtr.Zero:inputWindow.Handle;
    bool EnsureInputWindow(){
        if(ended)return false;
        if(InputHandle!=IntPtr.Zero)return true;
        try{
            var options=new HwndSourceParameters("ShiftLab AB9 DirectInput",1,1){
                ParentWindow=IntPtr.Zero,
                WindowStyle=unchecked((int)0x80000000), // WS_POPUP, no WS_VISIBLE
                ExtendedWindowStyle=0x08000080 // WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW
            };
            inputWindow=new HwndSource(options);
            if(InputHandle==IntPtr.Zero)throw new InvalidOperationException("No DirectInput window handle");
            DriverEvents.Record("startup • private DirectInput window ready");
            return !ended;
        }catch(Exception ex){
            inputWindow?.Dispose();inputWindow=null;
            DropSwitch("DirectInput window unavailable");
            resetNeeded=true;
            status="DirectInput window unavailable • "+ex.Message;
            DriverEvents.Record(status);
            return false;
        }
    }
    void CloseInputWindow(){
        // EndInstance normally joins the worker first. If it was still in
        // the driver at timeout the existing watcher retries after it exits.
        if(!ended||Busy)return;
        watchDevices?.Stop();
        if(inputWindow==null)return;
        inputWindow.Dispose();inputWindow=null;
        DriverEvents.Record("private DirectInput window released");
    }
    void FinishWindows(){
        var ui=Application.Current?.Dispatcher;
        if(ui==null||ui.HasShutdownStarted)return;
        if(ui.CheckAccess())CloseInputWindow();
        else ui.BeginInvoke(DispatcherPriority.Normal,new Action(CloseInputWindow));
    }
    void ScheduleStartup(){
        // One shot, independent of WPF idle time. Only visibility, never a motor request.
        startupTimer=new System.Threading.Timer(_=>{
            if(ended)return;
            try{
                DriverEvents.Record("startup • visibility begin");
                VisibilityRequest(false);
            }catch(Exception ex){
                visibilityUnsafe=true;
                DriverEvents.Record("startup • visibility failed • "+ex.Message);
            }
        },null,2000,System.Threading.Timeout.Infinite);
    }
    void WakeMonitor(){
        if(ended||visibilityUnsafe)return;
        var ui=Application.Current?.Dispatcher;
        if(ui==null||ui.HasShutdownStarted)return;
        long sent=clock.ElapsedMilliseconds;
        ui.BeginInvoke(DispatcherPriority.Normal,new Action(()=>{
            if(ended||visibilityUnsafe||visibilityBusy||Busy||!monitorWanted)return;
            DriverEvents.Record("startup • monitor dispatch "+(clock.ElapsedMilliseconds-sent)+" ms");
            if(watchDevices==null)InstallWatcher();
            else Probe();
        }));
    }
    bool monitorWanted=true,restorePending=true;
    volatile bool resetNeeded;
    volatile string lastFault="";
    long nextProbe;
    bool Busy => worker?.IsAlive==true;
    void InstallWatcher(){
        if(ended||watchDevices!=null)return;
        DriverEvents.Record("startup • settings dispatcher ready");
        if(savedPanel==null)GetWPFSettingsControl(PluginManager);
        watchDevices=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
        watchDevices.Tick+=(s,e)=>{if(ended){CloseInputWindow();return;}Probe();};
        watchDevices.Start();
        Probe();
    }
    void Probe(){
        RefreshTargets();
        if(handoff!=null&&(visibilityUnsafe||blocked||recovering||resetNeeded||ended||!monitorWanted||
           settings==null))DropSwitch("interlock");
        if(changingMode||!visibilityStarted||visibilityBusy||visibilityUnsafe)return;
        try{
            if(restorePending&&Application.Current?.MainWindow?.IsLoaded==true){
                restorePending=false;
                if(prefs.Flag("pinned")&&floating==null)ShowMonitor();
            }
            lockSettings?.Invoke(Busy&&!readOnly);
            long now=clock.ElapsedMilliseconds;
            if(recovering||!Conflict.CanMonitor(monitorWanted,ended,blocked,resetNeeded,Busy)||now<nextProbe)return;
            if(!EnsureInputWindow())return;
            var hwnd=InputHandle;
            if(TrySwitch(hwnd))return;
            nextProbe=now+3000;
            var o=settings?.o??MonitorDefaults();
            o.mode=o.gain=o.assist=o.grind=o.rpm=o.retention=0;
            Start(hwnd,o,false,settings?.threshold??16);
        }catch(Exception ex){DropSwitch("check failed");resetNeeded=true;status="Monitoring failed • "+ex.Message;}
    }
    void Disconnect(){monitorWanted=false;Stop();if(!Busy&&!blocked&&!resetNeeded)status="Disconnected";}
    Options MonitorDefaults(){
        var v=Profiles.Snapshot(prefs);
        return new Options{layout=v["layout"],width=v["width"],depth=v["depth"],position=v["position"],
            centre=v["centre"],resistance=v["resistance"],detent=v["detent"],zone=v["zone"],
            reset=v["seqReset"],size=v["size"],grindRpm=v["grindRpm"],channel=v["channel"],
            shape=v["shape"],bias=prefs.Get("xTrim",0,-15,15)};
    }
    void MonitorAgain(){
        DropSwitch("monitor requested");
        if(visibilityBusy||visibilityUnsafe)return;
        if(blocked||ended)return;
        if(recovering){RetryVerification();return;}
        if(Busy){Stop();if(!worker.Join(600))return;}
        if(blocked||ended)return;
        if(recovering){RetryVerification();return;}
        resetNeeded=false;monitorWanted=true;nextProbe=0;Probe();
    }
    bool ReadyForOutput(){
        if(handoff!=null)return false;
        if(visibilityBusy||visibilityUnsafe||!visibilityStarted)return false;
        if(ended||blocked||recovering||resetNeeded)return false;
        if(Busy){
            if(!readOnly)return false;
            Stop();
            if(!worker.Join(600)){status="Waiting for input release • try again once stopped";return false;}
        }
        return !ended&&!blocked&&!recovering&&!resetNeeded&&EnsureInputWindow();
    }
 }
}
