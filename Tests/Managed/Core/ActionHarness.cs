// Offline exercise of the shipping action delegates. No actual windows or drivers.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
namespace System.Windows {
 public class Window {}
 public class Application {
    public static Application Current=new Application();
    public Window MainWindow=new Window();
    public Application Dispatcher=>this;
    public bool HasShutdownStarted;
    public bool defer;
    public Action pending;
    public void BeginInvoke(Action a){if(defer)pending=a;else a();}
    public void Drain(){var a=pending;pending=null;a();}
 }
}
namespace ShiftLab {
 public sealed partial class PluginSession {
    sealed class Setup {public Options o=default;public int threshold=16;}
    sealed class Snap {public int layout=0;public Sample sample=default;}
    Setup settings=new Setup();
    Snap lastSample=null;
    IntPtr InputHandle=>new IntPtr(1);
    Thread worker;
    bool visibilityBusy=false,autoPending=false;
    bool ended=false,blocked=false,readOnly=true,cancel=false,resetNeeded=false,Busy=true,
         monitorWanted=true;
    long nextProbe=0;
    string status="",lastFault="";
    bool Suspended;
    bool modeReleaseConfirmed;
    partial void LayoutQueued(LayoutChange change){
        connected=false;
        Application.Current.Dispatcher.BeginInvoke(new Action(()=>{
            if(modeReleaseConfirmed)change.apply();
            else changingMode=false;
            if(change.accepted==settings&&settings!=null&&!cancel){
                starts++;assist=1;reopened=connected=true;
            }
            pendingLayout=null;
        }));
    }
    int claimed=0,starts,assist,verifications;
    class Clock {public long ElapsedMilliseconds=500;}
    Clock clock=new Clock();
    Dictionary<string,Action> actions=new Dictionary<string,Action>();
    void AddAction(string name,Action<object,object> act,object data)=>actions.Add(name,()=>act(null,null));
    void AttachDelegate(string name,Func<object> getter){}
    string Diagnostic()=>status;
    readonly Queue<int> results=new Queue<int>();
    int accessUntil=-1;
    int SlRecover(IntPtr h){verifications++;return accessUntil>=0?(clock.ElapsedMilliseconds<accessUntil?3:1):results.Dequeue();}
    string Error()=>"";
    void Stop(){MarkStoppedLocked();}
    void MarkStoppedLocked(){generation++;cancel=true;Busy=false;DropSwitch("stop requested");}
    void MonitorAgain(){verifications++;}
    void Listen(){Busy=readOnly=connected=true;cancel=false;clock.ElapsedMilliseconds+=600;}
    string guideNotice="";
    void Complete(){connected=false;claimed=0;FinishMonitor(new IntPtr(1));}
    bool stalled=false,visibilityUnsafe=false,outputReleased=false;
    string interruption="";
    Action waitHook;
    int interruptions;bool reopened;
    void WaitForRetry(){clock.ElapsedMilliseconds+=40;waitHook?.Invoke();}
    void RunOnce(IntPtr h,ref Options o,int threshold,long sent,object snapshot,RecoveryCycle cycle){
        reopened=cycle.Automatic;
        if(accessUntil>=0 && (starts==0||clock.ElapsedMilliseconds<accessUntil)){
            if(starts==0)cycle.Running();
            cycle.retryKind=starts>0?4:1;claimed=0;
        }
        if(interruptions>0){
            interruptions--;
            if(cycle.count==0)cycle.Running();
            cycle.retryKind=portWaiting?RecoveryCycle.PortBusy:1;cycle.cause="simulated loss";claimed=0;
        }

        starts++;assist=o.assist;Busy=true;readOnly=cancel=false;
    }
    PluginSession registration=>this;
    PluginSession(){PluginManager.owner=this;}
    sealed class StubManager {
        internal PluginSession owner;
        internal void AddAction(string name,Type t,Action<object,object> action,object end,bool hidden){
            if(!hidden||t!=typeof(PluginSession))throw new Exception("Expected hidden legacy binding");
            owner.AddAction(name,action,end);
        }
        internal string GameName="SimA";internal StubManager GameManager=>this;
        internal bool GameProcessDetected=true;
        internal string[] names;
        internal bool broken;
        internal string[] GetProcesseNames()=>broken?throw new InvalidOperationException():names;
        internal string Error="";
        internal Action onFlush;
        internal void Flush(){onFlush?.Invoke();}
        internal void Finish(){}
    }
    void ReleaseOutput()=>sender.Flush();
    readonly StubManager PluginManager=new StubManager(),sender=new StubManager(),prefs=new StubManager();
    void CloseMonitor(){}
    void Start(IntPtr window,Options o,int threshold,string switchCause=null,long pressed=-1,object requested=null){
        Busy=true;readOnly=false;
        Run(window,o,threshold,pressed,requested,switchCause);
    }
    static void SwitchTests(Action<bool,string> test){
        GameHandoff.Offer(null);
        PluginSession Make(string game,bool detect=true){
            var h=new PluginSession();h.PluginManager.GameName=game;h.PluginManager.GameProcessDetected=detect;h.processDetected=false;h.gameRunning=false;
            h.settings.o.mode=2;h.settings.o.gain=35;h.Busy=false;
            h.BeginInstance();h.RegisterActions();return h;
        }
        void Leave(bool clean=true,bool configured=true,bool cancelled=false){
            var h=Make("SimA");h.Busy=h.connected=true;h.readOnly=false;h.cancel=cancelled;
            h.lastSample=new Snap();if(!configured)h.settings=null;
            h.sender.onFlush=()=>{h.connected=false;h.cleanRelease=clean;};h.EndInstance();
        }
        var w=new IntPtr(1);
        test(!Make("SimB").TrySwitch(w),"cold start never engages");
        Leave(false);test(!Make("SimB").TrySwitch(w),"no handoff after uncertain release");
        Leave(true,false);test(!Make("SimB").TrySwitch(w),"no switch without original configuration");
        Leave(true,true,true);test(!Make("SimB").TrySwitch(w),"explicit stop prevents transfer");
        Leave();test(!Make("SimA").TrySwitch(w),"same game plugin reload remains off");
        Leave();var waiting=Make("SimB",false);
        test(waiting.TrySwitch(w)&&waiting.starts==0,"wait for game process");
        waiting.actions["ShiftLab.ToggleForces"]();
        test(!waiting.TrySwitch(w)&&waiting.starts==0,"toggle cancels before new game opens");
        Leave();var telemetry=Make("SimB",false);telemetry.processDetected=true;
        test(telemetry.TrySwitch(w)&&telemetry.status.Contains("guiding in"),"SimHub process detection before telemetry");
        telemetry.actions["ShiftLab.DisableForces"]();test(!telemetry.TrySwitch(w)&&telemetry.starts==0,"Disable cancels switch countdown");
        Leave();var to=Make("SimB");
        test(to.TrySwitch(w)&&to.autoPending&&to.starts==0,"new game detected before countdown");
        Thread.Sleep(2050);
        test(to.TrySwitch(w)&&to.starts==1&&to.assist==1,"released game switch invokes guided worker");
        test(!to.TrySwitch(w)&&!Make("Other").TrySwitch(w),"game change request consumed once");
        Leave();var disabled=Make("SimB");disabled.settings=null;
        test(!disabled.TrySwitch(w),"new instance requires configuration");
        Leave();var gain=Make("SimB");gain.settings.o.gain++;
        test(!gain.TrySwitch(w),"higher gain cancels handoff");
        Leave();var changing=Make("SimB");changing.TrySwitch(w);changing.PluginManager.GameProcessDetected=false;
        test(!changing.TrySwitch(w),"process loss during countdown cancels");
        var late=new GameHandoff("SimA",0,30,100);
        GameHandoff.Offer(late);
        test(GameHandoff.Take(6101)==null&&late.Wait(15100,"SimB",true,0,30)<0,"expired instance and process windows");
        test(late.Wait(200,"SimB",true,1,30)<0,"layout must match");
    }
    static void ModeTests(Action<bool,string> test){
        const string action="ShiftLab.ToggleFavorites";
        void Select(PluginSession host){
            host.actions[action]();host.actions[action]();
            if(host.pendingPreview==null)return;
            host.clock.ElapsedMilliseconds+=Favorites.Pause;
            host.CommitSelection(host.pendingPreview);
        }
        PluginSession Make(int layout,bool active){
            var h=new PluginSession();
            h.RegisterActions();h.Listen();h.readOnly=!active;
            h.lastSample=new Snap{sample=new Sample{gear=4,phase=0}};
            h.modeReleaseConfirmed=true;h.claimed=active?1:0;
            h.selectPattern=id=>{

                h.settings=new Setup{o=new Options{layout=id,mode=2,gain=id==Layout.Seq?14:28}};
            };
            h.selectPattern(layout);
            return h;
        }
        foreach(bool active in new[]{false,true}){
            var h=Make(Layout.SixR,active);
            h.favorites=(1<<Layout.SixR)|(1<<Layout.Seq);
            var input=new GameReaderCommon.Input{Gear="6",CarSettings_MaxGears=6,SpeedKmh=48,Rpms=2500,MaxRpm=7000};
            var data=new GameReaderCommon.GameData{GameRunning=true,NewData=input};
            var pm=new SimHub.Plugins.PluginManager();
            Frame Read()=>Feed.Get(pm,ref data,100,gamePedals:false);
            void Commit(){
                h.clock.ElapsedMilliseconds+=Favorites.Pause;
                h.CommitSelection(h.pendingPreview);
                h.clock.ElapsedMilliseconds+=600;
            }
            h.actions[action]();h.actions[action]();
            var preview=Read();
            test(h.pendingPreview!=null&&preview.speed==48&&preview.rpm==2500&&preview.gear==6&&preview.maxGear==6&&input.gearReads==1&&input.maxReads==1&&pm.gearLookups==0,"H retains gearbox data during sequential preview, active="+active);
            Commit();
            test(h.settings.o.layout==Layout.Seq&&Read().Limit(101)==1&&input.gearReads==2&&input.maxReads==2,"first sequential frame has top limit, active="+active);
            h.actions[action]();h.actions[action]();
            input.Gear="R";
            test(h.pendingPreview!=null&&Read().Limit(101)==-1,"H preview preserves reverse limit, active="+active);
            Commit();
            input.Gear="6";input.CarSettings_MaxGears=0;
            pm.props["DataCorePlugin.GameData.CarSettings.MaxGears"]=6;
            test(h.settings.o.layout==Layout.SixR&&Read().maxGear==6&&input.gearReads==4&&input.maxReads==3&&pm.gearLookups==2,"committed H retains gear fields and both fallbacks, active="+active);
            Select(h);
            test(h.settings.o.layout==Layout.Seq&&Read().Limit(101)==1&&pm.gearLookups==4,"sequential re-entry retains fallback and top limit, active="+active);
            input.Gear="R";
            test(Read().Limit(101)==-1&&pm.gearLookups==4&&input.pedalReads==0&&pm.pedalReads==0,"DIRECT skips game pedals across switches, reverse restored without max gear query, active="+active);
        }
        for(int i=0;i<Layout.All.Length;i++){
            if(!Layout.Supported(i)||i==Layout.Seq)continue;
            var a=Make(i,false);a.favorites=(1<<i)|(1<<Layout.Seq);
            Select(a);
            test(a.settings.o.layout==Layout.Seq&&a.readOnly&&a.starts==0,"monitor only to sequential "+i);
            a.clock.ElapsedMilliseconds+=600;Select(a);
            test(a.settings.o.layout==i&&a.starts==0&&a.settings.o.gain==28,"restore previous H while off "+i);
            var b=Make(i,true);b.favorites=a.favorites;
            Select(b);
            test(b.generation==0&&b.starts==1&&b.reopened&&b.assist==1&&b.settings.o.layout==Layout.Seq&&b.settings.o.gain==14,"active from seated gear to guided sequential "+i);
            b.reopened=false;b.clock.ElapsedMilliseconds+=600;Select(b);
            test(b.generation==0&&b.starts==2&&b.reopened&&b.assist==1&&b.settings.o.layout==i,"active return guided H "+i);
        }
        foreach(var start in Layout.Menu)foreach(var end in Layout.Menu)foreach(bool active in new[]{false,true}){
            int src=Array.IndexOf(Layout.All,start),dst=Array.IndexOf(Layout.All,end);
            var h=Make(src,active);
            h.ToggleMode(h.clock.ElapsedMilliseconds,h.generation,dst);
            bool restart=active&&src!=dst;
            test(h.settings.o.layout==dst&&h.starts==(restart?1:0)&&(!restart||(h.assist==1&&h.reopened))&&!h.changingMode,
                "direct pattern selection "+start.Name+" to "+end.Name+" active="+active);
        }
        foreach(var pattern in Layout.Menu)foreach(bool active in new[]{false,true}){
            int dst=Array.IndexOf(Layout.All,pattern);
            var h=Make(Layout.SixR,active);
            int calls=0;
            h.ToggleMode(h.clock.ElapsedMilliseconds,h.generation,dst,()=>{
                calls++;h.selectPattern(dst);h.settings.o.gain=11;
            });
            test(calls==1&&h.settings.o.layout==dst&&h.settings.o.gain==11&&h.starts==(active?1:0)&&(!active||h.reopened&&h.assist==1),"profile handover "+pattern.Name+" active="+active);
        }
        foreach(var reason in new[]{"release","stop","error","expired","wrong layout"}){
            var h=Make(Layout.SixR,true);int calls=0;
            h.modeReleaseConfirmed=reason!="release";
            Application.Current.defer=true;
            h.ToggleMode(h.clock.ElapsedMilliseconds,h.generation,Layout.Seq,()=>{
                calls++;
                if(reason=="error")throw new InvalidOperationException("load failed");
                if(reason!="wrong layout")h.selectPattern(Layout.Seq);
            });
            if(reason=="stop")h.Stop();
            if(reason=="expired")h.clock.ElapsedMilliseconds+=501;
            Application.Current.Drain();Application.Current.defer=false;
            test(!h.changingMode&&h.starts==0&&calls==(reason=="error"||reason=="wrong layout"?1:0),"profile cancelled "+reason);
        }
        foreach(bool active in new[]{true,false}){
            var h=Make(Layout.SixR,active);
            h.actions["ShiftLab.ToggleSequential"]();
            var first=h.pendingPreview;
            test(first.target==Layout.SixR&&h.generation==0&&h.starts==0&&h.settings.o.layout==Layout.SixR&&h.readOnly!=active,"hidden alias only previews "+active);
            h.clock.ElapsedMilliseconds+=Favorites.Pause/2;
            test(h.RemainingWidth()==26&&h.Describe(h.captured).layout==Layout.SixR,"half countdown on current layout");
            h.CommitSelection(first);
            test(h.pendingPreview==first&&h.generation==0,"no apply before deadline");
            h.actions[action]();
            var candidate=h.pendingPreview;
            test(candidate.target==Layout.Seq&&candidate.At(2)==Layout.SixR&&candidate.At(3)==Layout.Seq&&candidate.At(4)==-1,"second press moves highlight only");
            h.actions[action]();
            var second=h.pendingPreview;
            test(second.target==Layout.SixR&&h.RemainingWidth()==52,"cycle back resets countdown");
            h.clock.ElapsedMilliseconds+=Favorites.Pause/2;h.CommitSelection(first);
            test(h.pendingPreview==second&&h.generation==0,"obsolete preview ignored");
            h.clock.ElapsedMilliseconds+=Favorites.Pause/2;h.CommitSelection(second);
            test(h.pendingPreview==null&&h.starts==0&&h.generation==0&&h.readOnly!=active&&h.settings.o.layout==Layout.SixR,"unchanged favourite does not stop or restart "+active);
            foreach(int mask in new[]{0,1<<Layout.Seq}){
                h.favorites=mask;h.actions[action]();
                test(h.pendingPreview==null&&h.generation==0&&h.starts==0,"less than two favourites no action "+mask);
            }
            foreach(string interrupt in new[]{"DisableForces","ToggleForces","settings","timeout","recovery","end","edit"}){
                var z=Make(Layout.SixR,active);z.actions[action]();z.actions[action]();var old=z.pendingPreview;
                switch(interrupt){
                    case "settings":z.settings=new Setup();break;
                    case "timeout":z.clock.ElapsedMilliseconds+=501;break;
                    case "recovery":z.autoPending=true;break;
                    case "end":z.ended=true;break;
                    case "edit":z.CancelPreview();break;
                    default:z.actions["ShiftLab."+interrupt]();break;
                }
                z.clock.ElapsedMilliseconds+=Favorites.Pause;z.CommitSelection(old);
                test(z.starts==0&&z.queued==null&&z.settings.o.layout!=Layout.Seq&&!z.changingMode,"preview cancelled "+interrupt+" "+active);
            }
        }
        int limit=Favorites.LimitMask((1<<18)-1);
        test(Favorites.Ids(limit).Length==5,"legacy selections capped in menu order");
        foreach(bool active in new[]{true,false}){
            var single=Make(Layout.Seq,active);single.favorites=limit;
            single.actions[action]();
            var preview=single.pendingPreview;
            test(preview.At(0)==Layout.Seq&&preview.At(5)==Layout.SevenR&&preview.target==Layout.Seq,"unstarred layout and five favourites");
            single.clock.ElapsedMilliseconds+=Favorites.Pause;single.CommitSelection(preview);
            test(single.starts==0&&single.generation==0&&single.settings.o.layout==Layout.Seq,"first press expires without applying");
        }
        var timed=Make(Layout.SixR,false);
        timed.actions[action]();timed.clock.ElapsedMilliseconds+=1500;
        timed.actions[action]();
        var finalPreview=timed.pendingPreview;
        timed.clock.ElapsedMilliseconds+=1999;
        timed.CommitSelection(finalPreview);
        test(timed.pendingPreview==finalPreview&&timed.settings.o.layout==Layout.SixR,"favourite timer restarts and holds at 1999 ms");
        timed.clock.ElapsedMilliseconds++;
        timed.CommitSelection(finalPreview);
        test(timed.pendingPreview==null&&timed.settings.o.layout==Layout.Seq&&timed.starts==0,"favourite commits after two seconds with forces still off");
        var multi=Make(Layout.FourR,false);
        multi.favorites=Favorites.Defaults|(1<<Layout.LeftFive);
        foreach(int id in new[]{Layout.FourR,Layout.SixR,Layout.LeftFive,Layout.Seq,Layout.SixR}){
            multi.actions[action]();
            test(multi.pendingPreview.target==id&&multi.pendingPreview.row.Length==4&&multi.pendingPreview.At(1)==Layout.FourR&&multi.settings.o.layout==Layout.FourR,"dropdown order, wrap and non-favourite "+id);
        }
        multi.clock.ElapsedMilliseconds+=Favorites.Pause;multi.CommitSelection(multi.pendingPreview);
        test(multi.settings.o.layout==Layout.SixR&&multi.starts==0,"only final candidate applied while off");
        var fresh=Make(Layout.Seq,false);Select(fresh);
        test(fresh.settings.o.layout==Layout.SixR,"sequential with no history returns to 6+R");
        foreach(var reason in new[]{"release","fault","guide","recovery","claim","visibility","pending","shutdown"}){
            var h=Make(0,true);
            h.modeReleaseConfirmed=reason!="release";
            h.resetNeeded=reason=="fault";h.autoPending=reason=="recovery";
            h.visibilityBusy=reason=="visibility";h.ended=reason=="shutdown";
            if(reason=="guide")h.lastSample.sample.phase=1;
            if(reason=="claim")h.claimed=0;
            if(reason=="pending")h.queued=new Request();
            Select(h);
            test(h.starts==0&&h.settings.o.layout==0&&!h.changingMode,"blocked toggle "+reason);
        }
        var ui=Application.Current;
        ui.defer=true;
        foreach(var reason in new[]{"DisableForces","ToggleForces","expired","settings","overlap","end"}){
            var h=Make(0,true);Select(h);
            test(!h.connected&&!h.cancel&&h.changingMode&&h.starts==0,"stop precedes mode selection "+reason);
            if(reason=="expired")h.clock.ElapsedMilliseconds+=501;
            else if(reason=="settings")h.settings=new Setup();
            else if(reason=="overlap")Select(h);
            else if(reason=="end")h.ended=true;
            else h.actions["ShiftLab."+reason]();
            ui.Drain();
            test(!h.changingMode&&h.starts==(reason=="overlap"?1:0),"mode restart interlock "+reason);
        }
        ui.defer=false;
    }
    internal static void CheckActions(Action<bool,string> test){
        PluginSession Pending(params int[] replies){
            var h=new PluginSession{recovering=true,claimed=1,readOnly=false};
            foreach(int rc in replies)h.results.Enqueue(rc);
            return h;
        }
        var launch=Pending(3,3,1);
        test(launch.VerifyRelease(new IntPtr(1),true)&&launch.verifications==3&&launch.claimed==0&&
            !launch.recovering&&launch.starts==0&&launch.clock.ElapsedMilliseconds==3500,"busy launch then verified release with no force starts");
        foreach(int rc in new[]{0,2,3}){
            var probe=Pending(rc,rc,rc,1);if(rc==3)probe.accessUntil=60000;
            test(!probe.VerifyRelease(new IntPtr(1),true)&&probe.verifications==(rc==3?8:1)&&probe.claimed==1&&
                (rc==0?probe.blocked:probe.recovering)&&probe.starts==0,"verification interlock "+rc);
        }
        var stop=Pending(3,1);stop.waitHook=()=>stop.Stop();
        test(!stop.VerifyRelease(new IntPtr(1),true)&&stop.verifications==1&&stop.recovering&&stop.claimed==1,"stop cancels busy retries");
        var manual=Pending(3,1);
        test(!manual.VerifyRelease(new IntPtr(1))&&manual.verifications==1&&manual.recovering,"manual verification stays single-shot");
        for(int d=0;d<=60000;d+=100){
            var x=new PluginSession{accessUntil=500+d,readOnly=false};
            x.Run(new IntPtr(1),x.settings.o,16);
            var y=Pending();y.accessUntil=500+d;y.clock.ElapsedMilliseconds+=400;
            if((x.claimed==1)!=(d<=28000)||y.VerifyRelease(new IntPtr(1),true,30500)!=(d<=28400))
                throw new Exception("Unexpected retry outcome at "+d);
        }
        test(true,"1202 access and verification conflicts up to 60 seconds, no attempts past deadline");
        var late=new PluginSession{accessUntil=800,readOnly=false};
        late.waitHook=()=>late.clock.ElapsedMilliseconds+=31000;
        late.Run(new IntPtr(1),late.settings.o,16);
        test(late.starts==1&&late.claimed==0,"no delayed restart on waking past deadline");
        var disabledHost=new PluginSession{Suspended=true};disabledHost.RegisterActions();disabledHost.Listen();
        foreach(var cmd in new[]{"AutoCentreAndEngage","ToggleForces","DisableForces","ToggleFavorites","ToggleSequential"})
            disabledHost.actions["ShiftLab."+cmd]();
        test(disabledHost.starts==0&&disabledHost.queued==null&&disabledHost.pendingPreview==null&&disabledHost.captured==null&&!disabledHost.cancel,
             "all mapped controls including the legacy binding ignored while disabled");
        SwitchTests(test);
        ModeTests(test);
        OverlayTests(test);
        var busy=new PluginSession();busy.RegisterActions();busy.interruptions=10;busy.readOnly=false;
        busy.Run(new IntPtr(1),busy.settings.o,16);
        test(busy.starts==4&&!busy.resetNeeded&&!busy.autoPending&&busy.claimed==0,"repeated interruptions disarm after three retries");
        var port=new PluginSession{interruptions=8,readOnly=false,portWaiting=true};
        port.Run(new IntPtr(1),port.settings.o,16);
        test(port.starts==4&&port.status.Contains("AB9 port busy")&&!port.portWaiting&&!port.autoPending&&port.claimed==0,"busy port shares bounded retries and leaves forces off");
        var sim=new PluginSession();sim.RegisterActions();
        sim.settings.o.mode=2;sim.interruptions=2;sim.readOnly=false;
        sim.Run(new IntPtr(1),sim.settings.o,16);
        test(sim.starts==3&&sim.assist==1&&!sim.autoPending&&sim.clock.ElapsedMilliseconds==3500&&!sim.outputReleased,"retry worker survives transient reopen failure and forces guided start");
        foreach(var cmd in new[]{"ToggleForces","DisableForces"}){
            var r=new PluginSession();r.RegisterActions();r.interruptions=1;r.readOnly=false;
            r.waitHook=()=>r.actions["ShiftLab."+cmd]();
            r.Run(new IntPtr(1),r.settings.o,16);
            test(r.starts==1&&r.cancel&&!r.autoPending&&r.interruption.Contains("cancelled"),cmd+" during countdown prevents actual worker reopen");
        }
        var cold=new PluginSession();
        cold.RegisterActions();
        cold.Busy=false;cold.readOnly=false;
        var press=cold.actions["ShiftLab.ToggleForces"];
        for(int i=0;i<5;i++){cold.clock.ElapsedMilliseconds+=5000;press();}
        test(cold.queued==null&&cold.starts==0&&cold.buttonNotice.Contains("Wait for input monitoring"),"five early presses discarded before monitor");
        cold.visibilityBusy=true;press();cold.visibilityBusy=false;
        cold.Listen();
        test(cold.queued==null&&cold.starts==0,"monitor readiness never replays early commands");
        press();cold.Complete();
        test(cold.starts==1,"first fresh toggle works without opening panel");
        var h=new PluginSession();h.lockSettings=_=>{};h.RegisterActions();h.Listen();
        var toggle=h.actions["ShiftLab.ToggleForces"];
        h.visibilityBusy=true;toggle();test(h.queued==null&&h.starts==0,"visibility blocks engagement");h.visibilityBusy=false;
        var off=h.actions["ShiftLab.DisableForces"];
        var on=h.actions["ShiftLab.AutoCentreAndEngage"];
        test(h.actions.Count==5&&h.actions.ContainsKey("ShiftLab.ToggleFavorites")&&h.actions.ContainsKey("ShiftLab.ToggleSequential"),"four mapped actions and hidden compatibility alias");
        h.Listen();toggle();
        test(h.queued!=null&&h.starts==0,"hidden settings panel queues only");
        var app=Application.Current;Application.Current=null;
        h.Complete();
        test(h.starts==1&&h.guideNotice==""&&h.assist==1&&h.monitorWanted&&h.nextProbe==0,"toggle requests guide from monitoring");
        toggle();test(h.cancel&&!h.Busy,"toggle cancels guide immediately");
        h.Listen();h.assist=0;on();h.Complete();Application.Current=app;
        test(h.starts==2&&h.assist==1,"explicit mapped start requests guide");
        off();test(h.cancel&&!h.Busy,"mapped off cancels active session");
        h.Listen();toggle();h.clock.ElapsedMilliseconds+=501;h.Complete();
        test(h.starts==2&&h.buttonNotice.Contains("expired"),"expired background activation rejected");
        h.Listen();toggle();off();h.Complete();
        test(h.starts==2,"STOP cancels pending button");
        h.Listen();toggle();h.settings=new Setup();h.Complete();
        test(h.starts==2,"settings changed during handover prevent activation");
        h.Listen();toggle();h.blocked=true;h.Complete();h.blocked=false;
        test(h.starts==2,"late shutdown interlock prevents activation");
        h.Listen();toggle();toggle();h.Complete();
        test(h.starts==2,"second toggle cancels queued activation");
        h.Listen();h.resetNeeded=true;toggle();
        test(h.verifications==1&&h.starts==2,"faulted toggle requests verification only");
        h.Listen();h.resetNeeded=false;h.autoPending=true;toggle();
        test(h.cancel&&h.starts==2,"toggle cancels pending retry");
        h.Listen();off();test(h.cancel&&h.starts==2,"DisableForces cancels pending retry");
        h.autoPending=false;h.Listen();h.readOnly=false;h.recovering=true;toggle();
        test(h.cancel&&h.verifications==1,"toggle cancels during stop verification");
        h.recovering=false;h.Listen();h.resetNeeded=false;h.blocked=true;toggle();
        test(h.starts==2&&h.verifications==1,"blocked toggle cannot restart");
    }
 }
}
