// ShiftLab for SimHub. GPL-3.0. Derived gear routing and RPM planner from the AZOM experimental branch.
using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SimHub.Plugins;
using GameReaderCommon;
using MozaPlugin.Devices.Ab9Flight;

namespace MozaPlugin.Devices.StalksTruckSim {
 internal sealed class KeyboardSender {
    [DllImport("user32.dll")] static extern void keybd_event(byte vk,byte scan,uint flags,UIntPtr extra);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    IntPtr recipient;
    internal bool SameWindow => recipient!=IntPtr.Zero && recipient==GetForegroundWindow();
    internal readonly ShiftLab.Foreground Target=new ShiftLab.Foreground();
    internal bool Rejected;
    byte held;
    void Emit(bool release){
        uint flags=ShiftLab.KeyMap.Extended(held)?1u:0u;
        keybd_event(held,0,flags|(release?2u:0u),UIntPtr.Zero);
    }
    internal void GearKey(string key,bool down){
        byte code=(byte)ShiftLab.KeyMap.Code(key);
        lock(this){
            if(down){
                Flush();recipient=GetForegroundWindow();
                if(!Target.Current()){Rejected=true;return;}
                held=code;Emit(false);
            }
            else Flush();
        }
    }
    internal void Flush(){lock(this){if(held!=0){Emit(true);held=0;}}}
 }
}
namespace ShiftLab {
 using MozaPlugin.Devices.StalksTruckSim;
 internal class Settings { public Options o; public int delay=5; public bool reverseLock; public int reverseSpeed=16; public int threshold,frequency,influence,bite; public bool keys; public KeyMap bindings; }
 internal class Snapshot {public Sample sample; public int mapped,layout;}

 [PluginName("ShiftLab AB9")]
 [PluginAuthor("ShiftLab • based on BonusFFB by Ken Monteith")]
 [PluginDescription("H-pattern and sequential shifter for the MOZA AB9")]
 public sealed partial class Host : IPlugin,IDataPlugin,IWPFSettingsV2 {
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlHidden();
    volatile string deviceVisibility="", baseStatus="";
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int PrepareBase();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlResume(IntPtr window,ref Options config,int remainingMs,PrepareBase prepare);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlPauseLayout();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlChangeLayout(ref Options config);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlRetryKind();
    volatile string interruption="";
    volatile bool autoPending;
    const string Lib="ShiftLabNative.dll";
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlCrossPercent();
    static int ReadCrossPercent(){
        try{return SlCrossPercent();}
        catch(DllNotFoundException){return 0;}
        catch(EntryPointNotFoundException){return 0;}
        catch(BadImageFormatException){return 0;}
    }
    static readonly Lazy<int> crossBias=new Lazy<int>(ReadCrossPercent);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlAbi();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlOpen(IntPtr window,ref Options config,PrepareBase prepare);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlStep(ref Options live,int clutch,int throttle,int limit,int magnitude,int period,out Sample data);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlStepDiUs(out int previousUs);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlStepPeak(out int durationUs);
    static readonly string[] operations={"none","Poll","GetDeviceState","SetParameters","Start","GetForceFeedbackState","GetEffectStatus"};
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlClose();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int SlError(StringBuilder text,int length);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int SlRecover(IntPtr hwnd);
    [DllImport("user32.dll",EntryPoint="GetForegroundWindow")] static extern IntPtr ActiveWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    static string ForegroundInfo(){
        try{
            GetWindowThreadProcessId(ActiveWindow(),out uint pid);
            using(var process=Process.GetProcessById((int)pid))return "foreground "+process.ProcessName;
        }catch{return "foreground unknown";}
    }
    static string Error(){var b=new StringBuilder(1400); SlError(b,b.Capacity);return b.ToString();}
    public PluginManager PluginManager{get;set;}
    public ImageSource PictureIcon=>null;
    public string LeftMenuTitle=>"ShiftLab AB9";
    readonly Preferences prefs=new Preferences();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly KeyboardSender sender=new KeyboardSender();
    volatile Frame telemetry;
    volatile bool reverseDemand;
    int exitEpoch;
    long absentSince=-1;
    void CheckReverseExit(){
        var f=telemetry;
        long now=clock.ElapsedMilliseconds;
        if(!reverseDemand||f==null||f.Fresh(clock.Elapsed.Ticks)){
            absentSince=-1;return;
        }
        if(absentSince<0){absentSince=now;return;}
        if(now-absentSince<1000)return;
        absentSince=now;
        try{
            var targets=CurrentTargets();
            if(!Layout.ExitConfirmed(targets.Known,PluginManager.GameManager.GameProcessDetected,
                ()=>AnyGameProcess(targets)))return;
            if(!ReferenceEquals(targets,CurrentTargets())||telemetry?.Fresh(clock.Elapsed.Ticks)==true||
               PluginManager.GameManager.GameProcessDetected)return;
            Interlocked.Increment(ref exitEpoch);
            DriverEvents.Record("Reverse • game process gone, clearing request at safe neutral");
        }catch{ /* Unknown process state retains the interlock. */ }
    }
    volatile Settings settings;
    static readonly string[] callNames={"—","Poll","State","Set","Start","Status","Effect"};
    volatile Snapshot lastSample;
    long updates;
    string TelemetryText(){
        var f=telemetry;
        var sample=axisSample;
        var selected=AxisSnapshot.Select(sample,f,clock.Elapsed.Ticks);
        string input=(sample==null?GameInputLabel:DirectLabel)+" • clutch "+PedalValues.Display(selected.clutch)+" • throttle "+PedalValues.Display(selected.throttle);
        if(f==null)return "Waiting for SimHub DataUpdate • "+input;
        long age=Math.Max(0,(clock.Elapsed.Ticks-f.time)/10000);
        string state=age>500?"STALE":f.reason??"LIVE";
        return $"{state}  •  {f.source}  •  sample age {age} ms  •  {Interlocked.Read(ref updates)} frames\n"+
           $"{f.speed:0.0} km/h   •   {f.rpm:0} / {BonusTelemetryVibration.Redline(f.max):0} rpm{(f.max>100?"":" (fallback)")}   •   {input}";
    }
    static string Missing(int mask){
        if(mask==0)return "";
        return "\nDriver declined " + ((mask&1)!=0?"engine ":"")+((mask&2)!=0?"grind ":"")+((mask&4)!=0?"pushback ":"")+
           ((mask&8)!=0?"damper ":"")+((mask&16)!=0?"friction ":"")+((mask&32)!=0?"inertia ":"")+((mask&64)!=0?"retention spring":"");
    }
    volatile string status="Idle • No device open";
    volatile bool cancel,ended,blocked;
    volatile Thread worker;
    long heartbeat;
    volatile bool stalled;
    volatile bool releasedKeys;
    void Watch(object unused){
        lock(sender)WatchLocked();
    }
    void WatchLocked(){
        long stamp=Interlocked.Read(ref heartbeat);
        if(stamp==0||cancel)return;
        long age=clock.ElapsedMilliseconds-stamp;
        int state=Deadline.State(age);
        if(state>=1&&!releasedKeys){
            releasedKeys=true;sender.Flush();
            status="Driver delayed • keys released, checking session";
            DriverEvents.Record("watchdog released keys after "+age+" ms");
        }
        if(state==2){
            stalled=true;Stop();
            status="Driver timeout • STOP requested, awaiting release";
            DriverEvents.Record("watchdog requested stop at "+age+" ms");
        }
    }
    static int claimed;
    volatile string guideNotice="";
    string Diagnostic(){
        if(powerOff)return "ShiftLab disabled";
        string notice=clock.ElapsedMilliseconds<Interlocked.Read(ref noticeUntil)?buttonNotice+"\n":"";
        return notice+guideNotice+SessionStatus()+"\nKeyboard targets • "+keyTargets.Summary+"\nDirectInput • "+(connected?deviceVisibility:"")+visibilityText+" • "+configurationPort.Status+(baseStatus==""?"":"\nLast preparation • "+baseStatus)+(interruption==""?"":"\nLast interruption • "+interruption);
    }
    string SessionStatus(){
        if(recovering)return "Ownership lost • stop unconfirmed. Cut power if forces persist.\n"+status;
        if(blocked)return "STOP UNCONFIRMED • Cut device power. Restart only after investigating shutdown.\n"+status;
        return status;
    }
    volatile bool readOnly;
    BaseSetup.Session configurationPort=BaseSetup.NewSession();
    public void Init(PluginManager pluginManager){
        PluginManager=pluginManager;
        powerOff=prefs.Disabled;LoadPedals();
        monitorWanted=!powerOff;
        BeginInstance();
        favorites=Favorites.Read(prefs);
        RegisterActions();
        try{RegisterDisplay();}catch(Exception e){LogDisplayError(e);}
        if(!powerOff)ConnectDevice();
        else DriverEvents.Record("ShiftLab disabled • startup skipped");
        Application.Current?.Dispatcher.BeginInvoke(new Action(InstallWatcher));
    }
    public void End(PluginManager pluginManager){
        try{EndInstance();}
        finally{configurationPort.Dispose();EndDisplay();startupTimer?.Dispose();FinishWindows();}
    }
    void MarkStoppedLocked(){
        CancelPreview();Interlocked.Increment(ref generation);cancel=true;
        DropSwitch("stop requested");
    }
    void Stop(){
        lock(switchGate)MarkStoppedLocked();
        sender.Flush();
    }
    volatile KeySession.State keyState=KeySession.State.Drive;
    public void DataUpdate(PluginManager pluginManager,ref GameData data){
        // Missing game data alone does not simulate a pause. Menus can accept fresh bindings.
        if(data.GameInMenu)keyState=KeySession.State.Menu;
        else if(data.GamePaused||data.GameReplay)keyState=KeySession.State.Paused;
        else if(data.GameRunning)keyState=KeySession.State.Drive;
        gameRunning=data.GameRunning;
        processDetected=data.RunningGameProcessDetected;
        if(selectedGame.Length==0)selectedGame=GameHandoff.Name(data.GameName);
        Interlocked.Increment(ref updates);
        telemetry=Feed.Get(pluginManager,ref data,clock.Elapsed.Ticks,gamePedals:axisSample==null);
    }

    void Start(IntPtr hwnd,Options o,bool keys,int threshold,string switchCause=null,long pressed=-1,object requested=null){
        if(Suspended||worker!=null&&worker.IsAlive)return;
        if(visibilityUnsafe||visibilityBusy||ended||blocked||recovering)return;
        readOnly=o.mode==0&&!keys;
        if(Interlocked.CompareExchange(ref claimed,1,0)!=0){status="Another session is open or release is uncertain.";return;}
        if(!readOnly)guideNotice="";stalled=false;releasedKeys=false;cancel=false;
        status="Opening the only attached AB9…";
        worker=new Thread(()=>{
            Run(hwnd,o,keys,threshold,pressed,requested,switchCause);
            if(o.mode==0)FinishMonitor(hwnd);
        }){IsBackground=true,Name="ShiftLab • DirectInput"};
        try{worker.Start();}catch{Interlocked.Exchange(ref claimed,0);throw;}
    }
    void WaitForRetry(){Thread.Sleep(40);}
    void RunOnce(IntPtr hwnd,ref Options recoveryOptions,ref bool recoveryKeys,int threshold,long pressed,object requested,RecoveryCycle cycle,bool reopen){

        var o=recoveryOptions;bool keys=recoveryKeys;
        cleanRelease=false;
        bool automatic=cycle.count>0;
        bool nativeFailure=false,portBusy=false;
        BonusGearKeyboardRouter router=null;
        Timer timeout=null;
        void StopWatch(){
            Interlocked.Exchange(ref heartbeat,0);
            if(timeout!=null){using(var wait=new ManualResetEvent(false)){if(timeout.Dispose(wait))wait.WaitOne();}}
            timeout=null;
        }
        string finish="Stopped",last="";
        bool close=false,ok=true;
        try{
          for(;;){
            router=new BonusGearKeyboardRouter(new BonusAzomKeySink(sender,o.layout)){ReverseSpeedThresholdKph=threshold};
            router.Map=settings?.bindings??new KeyMap();
            var route=new KeySession(router);
            lastSample=null;
            if(IntPtr.Size!=4||SlAbi()!=203)throw new InvalidOperationException("Requires 32-bit SimHub and the matching ShiftLabNative DLL.");
            if(cancel||blocked||ended)return;
            close=true;
            DriverEvents.Record(reopen&&!automatic?"layout • retaining exclusive access":readOnly?"opening monitor":"opening exclusive");
            string prepError=null;
            PrepareBase prepare=()=>{
                try{
                    baseStatus="Checking AB9";
                    baseStatus=configurationPort.Prepare(()=>cancel||blocked||ended);
                    DriverEvents.Record(baseStatus);
                    return cancel||blocked||ended?0:1;
                }catch(Exception ex){
                    prepError=baseStatus="AB9 setup • "+ex.Message;
                    portBusy=ex is BaseSetup.PortBusy&&o.mode==2&&o.assist!=0&&
                        !cancel&&!blocked&&!ended&&!stalled&&settings!=null&&
                        (pressed<0||(clock.ElapsedMilliseconds-pressed<=500&&settings==requested));
                    return portBusy?-1:0;
                }
            };
            int budget=automatic?(int)Math.Max(0,cycle.Deadline-clock.ElapsedMilliseconds):0;
            if(automatic&&budget==0){close=false;finish="Recovery window elapsed";return;}
            int opened=automatic?SlResume(hwnd,ref o,budget,prepare):
                reopen?SlChangeLayout(ref o):SlOpen(hwnd,ref o,prepare);
            if(opened!=1){
                nativeFailure=prepError==null||portBusy;
                throw new InvalidOperationException(prepError??Error());
            }
            if(cancel||ended||(automatic&&(settings==null)))return;
            bool hidden=SlHidden()==1;
            visibilityState=hidden?11:10;
            deviceVisibility=hidden?"Hidden AB9 open • ":"Visible AB9 open • ";
            DriverEvents.Record(reopen&&!automatic?"layout • effects prepared":readOnly?"monitor acquired":"exclusive acquired");
            if(readOnly)configurationPort.Reserve(); // also covers a base plugged in after Init
            if(pressed>=0){
                long age=clock.ElapsedMilliseconds-pressed;
                DriverEvents.Record("button acquired after "+age+" ms");
                if(age>500||settings!=requested||cancel||ended||blocked){Reject("Expired, cancelled or settings changed before guide");return;}
            }
            if(o.mode==2&&o.assist!=0)cycle.GuideAccepted();
            string guideSource=automatic?"recovery":reopen?"mode switch":"startup";
            bool settlingMode=o.mode==2&&o.assist!=0;
            if(settlingMode)DriverEvents.Record(guideSource+" • waiting for 500 ms of stable lever position");
            portWaiting=false;
            if(pressed>=0)transferring=false;
            if(keys)router.Enable();
            connected=true;

            Interlocked.Exchange(ref heartbeat,clock.ElapsedMilliseconds);
            timeout=new Timer(Watch,null,40,40);
            int guide=o.assist;
            var defaults=new Settings{o=o,threshold=threshold,frequency=150,bite=45};
            long next=0,nextMap=0,maximum=0;
            int delays=0,resumed=0;
            bool retry=false;
            string recent="";
            int lockPeak=0;long peakUntil=0;
            // No allocations or extra device calls on healthy steps. Count process-wide
            // collections from the previous step entry through this step's return.
            long priorStart=0,priorEnd=0;
            int priorGc=GC.CollectionCount(0),priorGc1=GC.CollectionCount(1),priorGc2=GC.CollectionCount(2);
            int observedExit=Volatile.Read(ref exitEpoch);
            bool reverseRequested=reverseDemand;int peak=0,latched=0;bool wasGrinding=false;int hits=0;
            bool awaitingRest=automatic;
            while(!cancel&&!blocked&&!ended&&pendingLayout==null){
                if(awaitingRest&&clock.ElapsedMilliseconds>=cycle.Deadline){
                    interruption=cycle.cause+" • recovery timed out before centring, monitoring only";
                    DriverEvents.Record(interruption);break;
                }
                if(automatic&&settings==null)break;
                if(readOnly&&Volatile.Read(ref queued)!=null)break;
                var f=telemetry;
                long now=clock.Elapsed.Ticks;
                var setup=settings??defaults;
                if(o.mode==2){o=setup.o;o.assist=guide;}
                if(o.mode==0){
                    if(o.layout!=setup.o.layout){latched=0;o.layout=setup.o.layout;}
                    o.bias=setup.o.bias;o.shape=setup.o.shape;o.channel=setup.o.channel;o.manualChannel=setup.o.manualChannel;o.width=setup.o.width;o.gateWidth=setup.o.gateWidth;
                    o.reset=setup.o.reset;o.depth=setup.o.depth;o.position=setup.o.position;o.size=setup.o.size;o.zone=setup.o.zone;
                }
                router.SharedSixthReverse=o.layout==Layout.Shared;
                router.ReverseSpeedThresholdKph=setup.threshold;
                bool fresh=f!=null && f.Fresh(now);
                var pedals=AxisSnapshot.Select(axisSample,f,now);
                int clutch=pedals.Bite(setup.bite);
                bool speedOK=fresh&&f.speed>=0&&f.speed<1000;
                var v=BonusTelemetryVibration.Calculate(fresh?f.rpm:0,fresh?f.max:0,o.rpm,setup.frequency,setup.influence,fresh);
                int throttle=pedals.Load;
                bool seq=o.layout==Layout.Seq;
                int epoch=Volatile.Read(ref exitEpoch);
                if(epoch!=observedExit){observedExit=epoch;reverseRequested=false;}
                reverseRequested=Layout.ReverseRequest(o.layout,setup.reverseLock,reverseRequested,fresh?f.speed:0,fresh,setup.reverseSpeed);
                reverseDemand=reverseRequested;
                int limit=seq&&fresh?f.Limit(now):reverseRequested?1:0;
                int gcAtEntry=GC.CollectionCount(0),gc1=GC.CollectionCount(1),gc2=GC.CollectionCount(2);
                long stepStart=Stopwatch.GetTimestamp();
                int rc=SlStep(ref o,clutch,throttle,limit,v.Magnitude,v.PeriodMicroseconds,out Sample s);
                long stepEnd=Stopwatch.GetTimestamp();
                long duration=clock.ElapsedMilliseconds-Interlocked.Read(ref heartbeat);
                bool flushed;
                lock(sender){
                    WatchLocked();
                    flushed=releasedKeys;
                    if(rc!=2){Interlocked.Exchange(ref heartbeat,clock.ElapsedMilliseconds);releasedKeys=false;}
                }
                if(rc!=1||stepEnd-stepStart>=Stopwatch.Frequency/20){
                    int op=SlStepPeak(out int peakUs);
                    int collections=GC.CollectionCount(0)-priorGc;
                    int currentDi=SlStepDiUs(out int previousDi);
                    double us=1000000.0/Stopwatch.Frequency;
                    string previousTiming=priorEnd==0?"first step":
                        $"prev step {(priorEnd-priorStart)*us:F0} us (DI {previousDi} us) • between {(stepStart-priorEnd)*us:F0} us";
                    DriverEvents.Record($"step timing • {previousTiming} • current {(stepEnd-stepStart)*us:F0} us (DI {currentDi} us) • peak {operations[op]} {peakUs} us • GC0 delta {collections} • GC1 delta {GC.CollectionCount(1)-priorGc1} • GC2 delta {GC.CollectionCount(2)-priorGc2}");
                }
                priorGc=gcAtEntry;priorGc1=gc1;priorGc2=gc2;priorStart=stepStart;priorEnd=stepEnd;
                if(rc!=1&&rc!=2){nativeFailure=true;throw new InvalidOperationException(Error());}
                if(cancel||blocked||ended)break;
                if(rc==2){
                    if(retry)throw new InvalidOperationException("Second delay during verification");
                    retry=true;
                    ++delays;maximum=Math.Max(maximum,duration);
                    recent=Error().Split('|')[0].Trim();
                    DriverEvents.Record("discarded tick • "+recent+" • verifying live effects and axes");
                    continue; // fresh settings, telemetry, position and driver status, no old key
                }
                if(flushed&&!retry){
                    DriverEvents.Record("Key timeout outside verified recovery • awaiting neutral");
                }
                if(retry){
                    ++resumed;next=0;
                    DriverEvents.Record("session retained, playback verified at gain "+s.gain+"% after "+recent);
                }
                if(s.phase!=4)awaitingRest=false;
                if(settlingMode&&s.phase!=4){
                    settlingMode=false;
                    DriverEvents.Record(guideSource+" • lever settled, starting guide");
                }
                if(!readOnly&&s.phase==0){
                    if(automatic){
                        interruption=cycle.cause+" • guided restart completed after "+(clock.ElapsedMilliseconds-cycle.interrupted)+" ms ("+cycle.count+" tries)";
                        DriverEvents.Record(interruption);
                        automatic=autoPending=false;
                    }
                    cycle.Running();
                }
                if(s.grind!=0&&!wasGrinding)hits++;
                wasGrinding=s.grind!=0;
                if(s.gear==0)latched=0;
                else if(latched==0)latched=s.gear!=-1||o.layout!=Layout.Shared?s.gear:!speedOK?-2:f.speed>=setup.threshold?6:-1;
                int mapped=latched==-2?0:latched;
                if(keys&&s.phase==0){
                    lock(sender){
                        if(cancel||blocked||ended)break;
                        route.ApplyBindings(setup.bindings);
                        uint pid=sender.Target.Read(CurrentTargets());
                        route.Update(pid,keyState,clock.ElapsedMilliseconds,seq,s.gear,s.neutral!=0,
                            speedOK?f.speed:0,speedOK,retry,flushed,sender.SameWindow);
                        if(sender.Rejected){
                            sender.Rejected=false;router.Enable();
                            DriverEvents.Record("keyboard • focus changed before key down • waiting for neutral");
                        }
                    }
                }
                retry=false;
                long ms=clock.ElapsedMilliseconds;
                if(ms>=peakUntil)lockPeak=0;
                if(s.lockPercent>0&&s.lockPercent>=lockPeak){lockPeak=s.lockPercent;peakUntil=ms+1500;}
                peak=Math.Max(peak,Math.Abs(s.x-32767));
                if(ms>=nextMap){
                    lastSample=new Snapshot{sample=s,mapped=mapped,layout=o.layout};
                    nextMap=ms+50;
                }
                if(ms>=next){
                    string mode=s.phase==4?(guideSource.ToUpperInvariant()+" • waiting for still lever"):s.phase==1?"GUIDE • withdrawing":s.phase==2?"GUIDE • lateral":s.phase==3?"SETTLING":
                         o.mode==0?"MONITORING":seq?"SEQUENTIAL":"FULL PATTERN";
                    if(mode!="SEQUENTIAL")mode+=" • "+Layout.All[o.layout].Name;
                    string key=keys&&s.phase==0?$"Game keys • {route.Status} • sent {router.Presses}":"Keys off";

                    string engine=o.rpm==0?"off":(s.unavailable&1)!=0?"unavailable":s.buzz==0?"waiting":$"{1000000.0/v.PeriodMicroseconds:F0} Hz at {s.buzz/100.0:F1}%";
                    string power=s.phase==3?$"centring springs {s.gain}/{o.gain}%":s.phase==0?$"gain {s.gain}/{o.gain}%":$"guide • requested gain ≤ {Math.Min(3,o.gain)}%";
                    last=$"{mode}   •   {power}   •   X {s.x}   Y {s.y}   •   {key}\n"+
                         $"DI 0x{s.flags:X}   •   {s.total} effects   •   {s.updates} reads   •   setup {s.setupMs} ms   •   peak tick {s.peakMs} ms\n"+
                         $"DI/s • {s.pollRate} reads • Poll {(s.explicitPoll!=0?"required":"skipped")} • {s.checkRate} status calls ({(readOnly?8:s.phase!=0?1:setup.delay)} ms delay) • {s.writeRate} sets • {s.startRate} starts • {s.skipRate} skipped • peak {callNames[s.callKind]} {s.callUs} µs\n"+
                         $"Engine {engine}   •   grind {s.rumble/100.0:0.#}% ({hits} entries)   •   push {s.wall/100.0:0.#}%"+(o.mode==2&&o.grind>0?$"   •   clutch {(clutch>=100?"clear":"below threshold")}":"")+Missing(s.unavailable);
                    if(o.mode==2&&s.phase==0&&!seq)last+="\nTorque lock • "+(o.retention==0?"off":!pedals.HasClutch?"no clutch data":(s.unavailable&64)!=0?"spring declined":(clutch>=100?"clutch clear":s.gear==0?"released":s.exitTenths==0?"settling":$"exit {s.exitTenths/10.0:0.#}% • cap {s.exitCap}% • spring {s.lockPercent}%")+ $"  •  peak {lockPeak}%");
                    if(!readOnly)last+=$"\nDriver delays {delays} • recovered {resumed} • refreshed {s.refreshes} • longest {maximum} ms"+(recent==""?"":" • "+recent);

                    if(DriverEvents.error!="")last+="\n"+DriverEvents.error;
                    status=last;next=ms+200;
                }
                Thread.Sleep(readOnly?8:s.phase!=0?1:setup.delay);
            }
            var change=pendingLayout;
            if(change==null||cancel||blocked||ended||stalled||nativeFailure||automatic||
               readOnly||lastSample?.sample.phase!=0||clock.ElapsedMilliseconds-change.sent>500)return;
            connected=false;
            if(SlPauseLayout()!=1){nativeFailure=true;throw new InvalidOperationException("layout stop • "+Error());}
            StopWatch();
            router.Disable();
            sender.Flush();
            if(cancel||blocked||ended||stalled)return;
            // The UI publishes a new immutable settings snapshot while the device is silent.
            var remaining=500-(clock.ElapsedMilliseconds-change.sent);
            if(remaining<=0)return;
            var dispatch=Application.Current.Dispatcher.BeginInvoke(change.apply);
            if(dispatch.Wait(TimeSpan.FromMilliseconds(remaining))!=System.Windows.Threading.DispatcherOperationStatus.Completed){
                dispatch.Abort();Reject("Layout selection timed out");return;
            }
            var selected=change.accepted as Settings;
            if(changingMode||cancel||ended||blocked||selected==null||settings!=selected||
               clock.ElapsedMilliseconds-change.sent>500)return;
            pendingLayout=null;
            pressed=change.sent;requested=selected;reopen=true;
            o=selected.o;o.assist=1;keys=selected.keys;threshold=selected.threshold;
            recoveryOptions=o;recoveryKeys=keys;
            releasedKeys=false;guideNotice="";last="";
          }
        }catch(Exception e){finish="Fault • "+e.Message;}
        finally{
            lock(buttonGate){
                connected=false;CancelPreview();
                if(pendingLayout!=null){pendingLayout=null;changingMode=false;}
            }
            StopWatch();
            if(stalled)finish="Watchdog ≥1000 ms • "+finish;
            try{router?.Disable();}catch{ok=false;}
            int result=1;
            try{if(close)result=SlClose();}catch{result=0;}
            bool verifiedRelease=false;
            int kind=0;
            if(nativeFailure&&ok&&result!=0)try{kind=SlRetryKind();}catch{kind=0;}
            if(portBusy&&ok&&result==1&&!cancel&&!blocked&&!ended&&!stalled){
                kind=RecoveryCycle.PortBusy;
                cycle.GuideAccepted(); // Valid start request, identity pinned, no effect created.
                transferring=false;
            }
            if(nativeFailure&&o.mode==2){
                cycle.BeginLoss(clock.ElapsedMilliseconds);
                cycle.busyAcquire=kind==4&&automatic;
                var label=DateTime.Now.ToString("HH:mm:ss")+" • "+finish.Split('|')[0].Trim();
                if(cycle.count==0||kind==0||portBusy)cycle.cause=label;
                interruption=label+" • release "+result;
            }
            DriverEvents.Record(finish+" • release result "+result);
            if(ok&&result==2){
                lastFault=Error()+"\n"+last;status="Waiting for exclusive access";
                recovering=true;DriverEvents.Record("Stop pending verification • "+Error());
                // Keep the process claim until a stop is verified. No input or motor start here.
                if(!ended&&!stalled){
                    Thread.Sleep(400);
                    if(!ended)verifiedRelease=VerifyRelease(hwnd,cycle.active&&nativeFailure,cycle.Deadline);
                }
            }else{
                if(ok&&result!=0)Interlocked.Exchange(ref claimed,0);else blocked=true;
                if(blocked&&close)try{finish="Shutdown unconfirmed • "+Error();}catch{}
                bool absent=!blocked&&!stalled&&readOnly&&finish.Contains("no AB9 FFB device");
                if(!blocked&&!stalled&&result==4){
                    lastFault=finish+"\n"+last;
                    guideNotice=finish+" • released. Check travel before engaging again.\n";
                    status="Returning to monitoring";
                }else if(!blocked&&!stalled&&result==3){
                    lastFault=finish+"\n"+last;
                    status="Device access lost • released. Returning to monitoring.";
                }else{
                    if(blocked||stalled||finish.StartsWith("Fault")){
                        if(!absent){
                            resetNeeded=true;
                            lastFault=finish+"\n"+last;
                            if(!blocked)finish+="\nReleased • correct cause and use Reset DirectInput or Toggle.";
                        }else finish=finish.Contains("AB9 input only")
                            ?"AB9 detected without force feedback • Please switch to Flight Base mode in Pit House."
                            :"Waiting for AB9 • Check the connection. If in Shifter mode, switch to Flight Base mode in Pit House.";
                    }
                    status=finish+(last.Length==0?"":"\nLast running sample\n"+last);
                }
            }
            bool guideRetry=cycle.AllowGuide(kind,result);
            bool released=ok&&!recovering&&!blocked&&Volatile.Read(ref claimed)==0&&
                (result==1||result==3||guideRetry||(result==2&&verifiedRelease));

            cleanRelease=released&&!guideRetry&&!stalled&&(!nativeFailure||kind!=0);
            if(nativeFailure&&o.mode==2){
                string outcome=released?"released":result==4?"guide aborted":"stop unconfirmed";
                interruption=interruption.Split(new[]{" • release "},StringSplitOptions.None)[0]+" • "+outcome;
                if((kind!=RecoveryCycle.NearTarget||guideRetry)&&!cycle.nearRetry&&
                    RecoveryCycle.Eligible(settings!=null,cycle.active,kind,released,cancel||ended,
                     stalled||blocked||visibilityBusy||visibilityUnsafe)){
                    resetNeeded=false;
                    if(guideRetry){
                        cycle.nearRetry=true;
                        guideNotice="";
                        DriverEvents.Record("Near target • stop verified twice • one guided retry permitted");
                    }
                    cycle.retry=true;
                    portWaiting=kind==RecoveryCycle.PortBusy;
                }
            }
            if(nativeFailure&&o.mode==2){
                string decision=cycle.retry?"eligible":cancel||ended?"cancelled":
                    blocked||stalled||visibilityBusy||visibilityUnsafe?"interlock":
                    !released?"release or guide not eligible":!cycle.active?"start not accepted":
                    cycle.nearRetry?"guide retry used":settings==null?"settings unavailable":"non-transient fault";
                DriverEvents.Record($"recovery decision • {decision} • kind {kind} • release {result} • attempts left {cycle.Remaining(clock.ElapsedMilliseconds)}");
            }
            // A watchdog stop cancels force recovery. Once the worker actually
            // returns and releases the device, allow input-only probing again.
            if(!cycle.retry&&RecoveryCycle.MonitorOnly(nativeFailure,stalled,released,
                visibilityUnsafe||ended||!monitorWanted)){
                resetNeeded=false;
                if(o.mode==2){
                    string reason=stalled?"watchdog stop":cancel?"cancelled":result==4?"guide aborted":
                        kind==2?"device unavailable":!cycle.active?"startup interrupted":"restart ineligible";
                    interruption=finish.Split('|')[0].Trim()+" • "+reason+" • monitoring only, forces off";
                    DriverEvents.Record(interruption);
                }
                if(!finish.Contains("no AB9 FFB device"))
                    status="Forces off • retrying monitoring\n"+finish.Split('\n')[0];
            }
        }
    }
 }
}
