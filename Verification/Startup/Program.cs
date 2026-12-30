// Real startup timer and session code, simulated WPF, visibility tool and DirectInput.
using System;
using System.Threading;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Collections.Generic;
namespace System.Windows {
 public class Window {public IntPtr Handle; public bool IsLoaded=>Handle!=IntPtr.Zero;}
 public class Application {
    public static Application Current=new Application();
    public Window MainWindow;
    public Application Dispatcher=>this;
    public bool HasShutdownStarted=>false;
    public bool access=true;
    public bool CheckAccess()=>access;
    public Action pending;
    public void BeginInvoke(DispatcherPriority p,Action cb){pending=cb;}
 }
}
namespace System.Windows.Threading {
 public enum DispatcherPriority {Normal}
 public class DispatcherTimer {
    public TimeSpan Interval{get;set;}
    public event EventHandler Tick;
    public void Start(){}
    public void Stop(){}
    public void Fire()=>Tick(this,EventArgs.Empty);
 }
}
namespace System.Windows.Interop {
 public struct HwndSourceParameters {
    public IntPtr ParentWindow;
    public int WindowStyle,ExtendedWindowStyle;
    public HwndSourceParameters(string name,int width,int height):this(){}
 }
 public class HwndSource {
    public static int created;
    public static bool fail;
    public bool IsDisposed;
    public IntPtr Handle;
    public HwndSourceParameters options;
    public HwndSource(HwndSourceParameters p){
        options=p;
        if(fail)throw new InvalidOperationException("simulated creation failure");
        Handle=new IntPtr(1000+ ++created);
    }
    public void Dispose(){if(IsDisposed)throw new Exception("double dispose");IsDisposed=true;}
 }
}
namespace ShiftLab {
 static class DriverEvents {internal static void Record(string s)=>Console.WriteLine(s);}
 static class Preferences {internal const int DefaultTrim=0;}
 static class Profiles {internal static Dictionary<string,int> Snapshot(object p)=>throw new Exception();}
 public sealed partial class Host {
    struct Options {public int mode,gain,assist,grind,rpm,retention,layout,width,depth,position,centre,resistance,detent,zone,reset,size,grindRpm,channel,shape,bias,gateWidth,manualChannel;}
    class Setup {public Options o=new Options{mode=1,gain=100,assist=1,grind=1,rpm=1,retention=50};public int threshold=16;}
    Setup settings=new Setup();
    Thread worker=null;
    bool powerOff=false;bool Suspended=>powerOff;
    bool changingMode=false,ended=false,visibilityBusy=false,visibilityStarted=false,visibilityUnsafe=false,recovering=false,blocked=false,readOnly=true;
    object savedPanel=null,PluginManager=null,handoff=null;
    string status="";
    Stopwatch clock=Stopwatch.StartNew();
    Host prefs=>this;
    int Get(string k,int f,int l,int h)=>f;
    Action<bool> lockSettings=null;
    void GetWPFSettingsControl(object o){savedPanel=this;}
    void RefreshTargets(){}
    bool connected=false,cancel=false,autoPending=false,transferring=false;
    object queued=null;
    int primes;
    void CheckReverseExit(){}
    void PrimeDashboard(){primes++;}
    void Stop(){}
    void RetryVerification(){}
    void DropSwitch(string s){}
    bool TrySwitch(IntPtr h)=>false;
    ManualResetEventSlim ready=new ManualResetEventSlim();
    int starts,checks;
    bool unsafeStart;
    void VisibilityRequest(bool restore){
        checks++;
        visibilityStarted=true;
        visibilityBusy=false;
        WakeMonitor();
        ready.Set();
    }
    void Start(IntPtr hwnd,Options o,bool keys,int threshold){
        starts++;
        unsafeStart=keys||hwnd!=InputHandle||hwnd==IntPtr.Zero||(o.mode|o.gain|o.assist|o.grind|o.rpm|o.retention)!=0;
    }
    static void Check(bool ok,string label){
        if(!ok)throw new Exception(label);
        Console.WriteLine("PASS "+label);
    }
    static void Main(){
        var disabled=new Host{powerOff=true}; disabled.InstallWatcher();disabled.Probe();
        Check(disabled.watchDevices==null&&disabled.starts==0&&disabled.checks==0,"disabled startup skips watcher and monitor");
        var app=Application.Current;
        var cold=new Host();
        var closed=new Host();
        closed.ScheduleStartup();closed.ended=true;closed.startupTimer.Dispose();
        cold.ScheduleStartup();
        Check(cold.ready.Wait(8000)&&cold.checks==1&&cold.clock.ElapsedMilliseconds>=1950&&cold.watchDevices==null,"visibility runs once with UI callback withheld");
        Check(cold.starts==0&&closed.checks==0,"no early start or check after disposal");
        app.pending();
        Check(app.MainWindow==null&&cold.lastFault==""&&cold.starts==1&&!cold.unsafeStart,"monitor opens input only with no SimHub window");
        var source=cold.inputWindow;
        var style=source.options;
        Check(style.ParentWindow==IntPtr.Zero&&(style.WindowStyle&0x50000000)==0&&
            (style.ExtendedWindowStyle&0x08000080)==0x08000080,"top level hidden nonactivating tool window requested");
        app.MainWindow=new Window{Handle=new IntPtr(123)};
        cold.watchDevices.Fire();cold.watchDevices.Fire();
        Check(cold.starts==1&&cold.InputHandle==source.Handle&&HwndSource.created==1,"showing SimHub never replaces the session handle");
        app.MainWindow=null;
        Check(cold.ReadyForOutput()&&cold.InputHandle==source.Handle,"manual path reuses monitor handle");
        cold.MonitorAgain();
        Check(cold.starts==2&&cold.InputHandle==source.Handle,"monitor reset retains window");
        cold.startupTimer.Dispose();
        using(var gate=new ManualResetEventSlim()){
            cold.worker=new Thread(()=>gate.Wait()){IsBackground=true};
            cold.worker.Start();
            cold.ended=true;cold.FinishWindows();
            Check(!source.IsDisposed,"shutdown retains window during driver work");
            gate.Set();cold.worker.Join();
            cold.watchDevices.Fire();cold.FinishWindows();
            Check(source.IsDisposed&&cold.InputHandle==IntPtr.Zero,"release once after worker exits");
        }
        var failed=new Host();
        failed.InstallWatcher();failed.VisibilityRequest(false);
        HwndSource.fail=true;app.pending();HwndSource.fail=false;
        Check(failed.resetNeeded&&failed.starts==0&&failed.InputHandle==IntPtr.Zero,"creation failure prevents open");
        failed.MonitorAgain();
        Check(failed.starts==1&&!failed.unsafeStart,"explicit reset retries input only");
        failed.ended=true;app.access=false;failed.FinishWindows();
        Check(failed.InputHandle!=IntPtr.Zero,"off-thread shutdown defers disposal");
        app.access=true;app.pending();
        Check(failed.InputHandle==IntPtr.Zero,"dispatcher completes disposal");
        app.MainWindow=new Window{Handle=new IntPtr(123)};
        var h=new Host();
        h.InstallWatcher();
        Check(h.starts==0,"window alone cannot bypass visibility");
        h.VisibilityRequest(false);
        app.pending();
        Check(h.starts==1&&!h.unsafeStart,"normal dispatcher callback starts monitoring without background tick");
        Check(h.primes==0,"no dashboard priming before connection");
        h.connected=true;h.Probe();
        Check(h.primes==1,"dashboard primed during connected monitoring");
        h.readOnly=false;h.Probe();
        Check(h.primes==1,"no dashboard priming during force operation");
        h.ended=true;h.FinishWindows();
        foreach(var reason in new[]{"ended","blocked","unsafe","busy","reset","stop"}){
            h=new Host();
            h.InstallWatcher();h.VisibilityRequest(false);
            h.ended=reason=="ended";h.blocked=reason=="blocked";h.visibilityUnsafe=reason=="unsafe";
            h.visibilityBusy=reason=="busy";h.resetNeeded=reason=="reset";h.monitorWanted=reason!="stop";
            app.pending();h.watchDevices.Fire();
            Check(h.starts==0,"no open during "+reason);
        }
    }
 }
}
