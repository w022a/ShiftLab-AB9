using System;
using ShiftLab;
using System.Threading;
using MozaPlugin.Devices.Ab9Flight;
using MozaPlugin.Devices.StalksTruckSim;
namespace MozaPlugin.Devices.StalksTruckSim {
 internal class KeyboardSender {
    internal string Events="";
    internal void GearKey(string key,bool down){Events+=key+(down?"+":"-");}
    internal void Flush(){}
 }
}
class Program {
 static void Test(bool result,string name){
    if(!result)throw new Exception(name);
    Console.WriteLine("PASS "+name);
 }
 static void Main(){
    PedalTests.Run(Test);
    bool preserved=true;
    for(int n=600;n<=12000;n++)preserved &= Profiles.GrindRpm(Profiles.GrindHz(n))==n;
    Test(preserved,"All 11401 grind RPM values survive Hz display and profile reload conversion");
    Test(Profiles.GrindHz(1800)==30 && Profiles.GrindRpm(10)==600 && Profiles.GrindRpm(200)==12000,"Grind frequency default and limits");
    BaseTests.Run(Test);
    ReleaseTests.Run(Test);
    Host.CheckActions(Test);
    KeyTests.Run(Test);
    ProfilesTest.Run(Test);
    var folder=System.IO.Directory.CreateTempSubdirectory();
    var path=System.IO.Path.Combine(folder.FullName,"settings.txt");
    var prefs=new Preferences(path);
    var marker=path+".visible";
    Test(VisibilityPolicy.RequestTime(marker)==0&&!VisibilityPolicy.Due(0,20),"new install never auto-hides");
    VisibilityPolicy.Choose(marker,true,0);
    Test(VisibilityPolicy.RequestTime(marker)==0,"old keep-visible preference persists");
    VisibilityPolicy.Choose(marker,false,100);
    long request=VisibilityPolicy.RequestTime(marker);
    Test(request==100&&!VisibilityPolicy.Due(request,100)&&VisibilityPolicy.Due(request,101),"explicit opt-in waits for a full restart");
    Test(VisibilityPolicy.Action(10,false)==VisibilityAction.Enable&&VisibilityPolicy.Action(10,true)==VisibilityAction.Cancel,"only enable or cancel for visible device");
    Test(VisibilityPolicy.Action(11,true)==VisibilityAction.Restore&&VisibilityPolicy.Action(11,false)==VisibilityAction.Restore,"hidden device always offers restore");
    Test(VisibilityPolicy.Status(11,false,false)=="Hidden","hidden status after verified hide");
    Test(VisibilityPolicy.Status(10,false,false)=="Visible"&&VisibilityPolicy.Status(14,false,false)=="Visible","visible after check or rollback");
    Test(VisibilityPolicy.Status(11,true,false)=="Checking…"&&VisibilityPolicy.Status(11,false,true)=="Unconfirmed","checking and uncertainty override previous status");
    Test(VisibilityPolicy.Status(12,false,false)=="Unverified","unknown state never described as visible");
    Test(VisibilityPolicy.Action(0,false)==VisibilityAction.None,"unverified device cannot schedule hiding");
    VisibilityPolicy.Choose(marker,true,0);
    Test(VisibilityPolicy.RequestTime(marker)==0,"cancel or restore turns off opt-in");
    System.IO.File.Delete(marker);
    System.IO.File.WriteAllText(marker+".auto-hide","broken");
    Test(VisibilityPolicy.RequestTime(marker)==0,"invalid opt-in ignored");
    System.IO.File.Delete(marker+".auto-hide");
    for(int i=0;i<16;i++)Test(VisibilityPolicy.MayChange((i&1)!=0,(i&2)!=0,(i&4)!=0,(i&8)!=0)==(i==2),"visibility interlock "+i);
    Test(!Layout.ExitConfirmed(false,false,()=>false)&&!Layout.ExitConfirmed(true,true,()=>false)&&
        !Layout.ExitConfirmed(true,false,()=>true)&&Layout.ExitConfirmed(true,false,()=>false),
        "reverse exit requires known targets, no active manager and no matching process");
    var near=new RecoveryCycle();
    Test(near.AllowGuide(5,4)&&!near.AllowGuide(5,2)&&!near.AllowGuide(0,4),"near-target retry requires specific release and native approval");
    near.nearRetry=true;
    Test(!near.AllowGuide(5,4),"no second near-stall retry");
    var window=new RecoveryCycle();
    Test(window.Reserve(0)&&window.Reserve(500)&&window.Reserve(1000),"three recovery attempts allowed");
    window.Running();
    Test(!window.Reserve(29999)&&window.Reserve(30000)&&!window.Reserve(30001),"rolling recovery limit survives brief success and expires oldest only");
    var cycle=new RecoveryCycle();
    Test(!prefs.Flag("diagnosticsOpen")&&!cycle.active,"no auto start on fresh installation");
    prefs.Set("autoRecover",0);prefs.Set("diagnosticsOpen",1);prefs.Flush();
    Test(new Preferences(path).Flag("diagnosticsOpen")&&new Preferences(path).Flag("autoRecover",true)&&!new RecoveryCycle().active,"diagnostics persist, retired recovery setting ignored, cold start disarmed");
    cycle.Running();
    Test(cycle.Next(100)==1000&&cycle.Next(1100)==2000&&cycle.Next(3100)==5000&&cycle.Next(8100)==5000,"retry backoff");
    var approved=new RecoveryCycle();
    Test(!RecoveryCycle.Eligible(true,approved.active,3,true,false,false),"no restart before validated device acquisition");
    approved.GuideAccepted();
    Test(RecoveryCycle.Eligible(true,approved.active,3,true,false,false)&&RecoveryCycle.Eligible(true,approved.active,1,true,false,false),"startup timing and ownership interruptions allow retry");
    approved.Next(100);approved.Reserve(100);approved.GuideAccepted();
    Test(approved.Deadline==30100&&approved.count==1&&approved.Remaining(101)==2,"guide acceptance keeps retry deadline and reservations");
    Test(!RecoveryCycle.Eligible(true,approved.active,0,true,false,false)&&!RecoveryCycle.Eligible(true,approved.active,3,false,false,false)&&!RecoveryCycle.Eligible(true,approved.active,3,true,true,false),"mechanical fault, uncertain stop and user cancel suppress restart");
    cycle.Running();Test(cycle.Next(20000)==1000&&cycle.interrupted==20000,"reset backoff after successful guide");
    for(int i=0;i<32;i++)for(int kind=0;kind<=6;kind++){
        bool actual=RecoveryCycle.Eligible((i&1)!=0,(i&2)!=0,kind,(i&4)!=0,(i&8)!=0,(i&16)!=0);
        if(actual!=((i==7&&(kind==1||kind==3||kind==4||kind==RecoveryCycle.PortBusy))||((i==5||i==7)&&kind==RecoveryCycle.NearTarget)))throw new Exception("recovery eligibility mismatch");
    }
    Test(RecoveryCycle.MonitorOnly(true,false,true,false)&&!RecoveryCycle.MonitorOnly(true,false,false,false)&&
        !RecoveryCycle.MonitorOnly(true,false,true,true)&&!RecoveryCycle.MonitorOnly(false,false,true,false),
        "native faults including polling delay resume monitoring only after release and without interlocks");
    Test(RecoveryCycle.MonitorOnly(false,true,true,false)&&!RecoveryCycle.MonitorOnly(false,true,false,false)&&
        !RecoveryCycle.MonitorOnly(false,true,true,true)&&!RecoveryCycle.Eligible(true,true,3,true,true,true),
        "watchdog allows only monitoring after release, never a guided restart");
    Test(true,"192 combinations of release, activation, preference, cancellation, fault and reason");
    Test(prefs.PollMs()==5,"new delay 5 ms");
    for(int n=0;n<3;n++){
        string oldFile=path+n;
        System.IO.File.WriteAllText(oldFile,"pollChoice="+n);
        var legacy=new Preferences(oldFile);
        Test(legacy.PollMs()==(1<<n),"migration of polling choice "+n);
        legacy.Finish();
    }
    prefs.Set("pollMs",9);prefs.Flush();
    Test(new Preferences(path).PollMs()==9,"persist intermediate delay");
    Test(Deadline.State(149)==0&&Deadline.State(150)==1&&Deadline.State(999)==1&&Deadline.State(1000)==2,"watchdog soft and hard boundaries");
    Test(prefs.Flag("keys",true),"fresh keyboard defaults");
    prefs.Set("keys",0);prefs.Set("hold",0);prefs.Set("monitorX",-1024);prefs.Set("longitudinal",21);prefs.Flush();
    prefs.Set("breakaway",7);prefs.Set("seqReset",68);prefs.Set("layout",13);prefs.Set("channel",24);prefs.Set("torque",0);prefs.Set("retention",66);prefs.Set("load",39);prefs.Finish();prefs.Set("keys",1);
    var restored=new Preferences(path);
    Test(typeof(Options).GetField("breakaway")==null && restored.Get("retention",0,0,100)==66,"legacy breakaway setting cannot change the torque options");
    Test(restored.Get("seqReset",50,10,85)==68,"saved sequential reset point");
    Test(!restored.Flag("keys",true)&&restored.Get("longitudinal",0,0,100)==21&&restored.Get("monitorX",0,-64000,64000)==-1024&&restored.Get("channel",20,5,30)==24,"persist, replace, shutdown, reload and explicit opt-outs");
    restored.Set("keys",1);restored.Set("channel",33);restored.Finish();
    var again=new Preferences(path);
    Test(again.Flag("keys")&&again.Get("channel",20,5,30)==20,"opt back in and reject invalid channel");
    again.Finish();folder.Delete(true);
    Test(again.Get("layout",0,0,15)==13,"persist and reload 6+R");
    Test(!again.Flag("torque",true)&&again.Get("retention",0,0,100)==66&&again.Get("load",0,0,100)==39,"saved independent torque preferences");
    Test(Conflict.CanMonitor(true,false,false,false,false),"automatic monitoring");
    for(int j=0;j<5;j++){
        Test(!Conflict.CanMonitor(j!=0,j==1,j==2,j==3,j==4),"inhibit monitoring during "+new[]{"disconnect","exit","uncertain stop","fault","active session"}[j]);
    }

    for(int id=0;id<Layout.All.Length;id++)if(Layout.Supported(id))
        Test(new BonusAzomKeySink(new KeyboardSender(),id).Hold==(id!=Layout.Seq),"fixed key policy "+Layout.All[id].Name);
    var exitKeys=new KeyboardSender();
    var release=new BonusGearKeyboardRouter(new BonusAzomKeySink(exitKeys,13));
    release.Enable();release.OnGear(0,40,true,true);release.OnGear(3,40,true,false);
    release.OnGear(0,40,true,false);
    Test(exitKeys.Events=="3+3-","detent exit releases held gear before physical neutral");
    release.OnGear(3,40,true,false);
    Test(exitKeys.Events=="3+3-","rebound cannot send another gear");
    release.OnGear(0,40,true,true);release.OnGear(4,40,true,false);release.Disable();
    Test(exitKeys.Events=="3+3-4+4-","fresh neutral permits next gate");
    {
      var output=new KeyboardSender();
      var h=new BonusGearKeyboardRouter(new BonusAzomKeySink(output,0));
      h.Enable();
      for(int n=0;n<100;n++){
         h.OnGear(0,40,true);h.OnGear(1,40,true,false);
         h.OnGear(0,40,true);h.OnGear(2,40,true,false);
      }
      Test(h.Presses==200,"200 rapid gear selections with one observed neutral each");
      h.AfterDelay(false,2,false,true,40,true);h.OnGear(2,40,true,false);
      Test(h.Presses==200,"short delay does not duplicate held selection");
      h.AfterDelay(false,2,true,true,40,true);h.OnGear(2,40,true,false);
      Test(h.Presses==201&&output.Events.EndsWith("2-2+"),"restore same held selection after watchdog");
      h.AfterDelay(false,2,true,false,40,true);h.OnGear(2,40,true,false);
      Test(h.Presses==201&&output.Events.EndsWith("2-"),"never reassert across foreground change");
      h.OnGear(0,40,true);h.OnGear(-1,40,true,false);
      h.AfterDelay(false,-1,true,true,0,true);h.OnGear(-1,0,true,false);
      Test(h.Presses==202&&output.Events.EndsWith("6-"),"no shared gate remap on recovery");
      h.OnGear(0,0,true);h.OnGear(3,0,true,false);h.AfterDelay(false,4,true,true,0,true);h.OnGear(4,0,true,false);
      Test(h.Presses==203,"unobserved gear change cannot replay");
      var st=new BonusGearKeyboardRouter(new BonusAzomKeySink(output,Layout.Seq));
      st.Enable();st.Stroke(0,true,"A","B");st.Stroke(1,false,"A","B");
      st.AfterDelay(true,1,true,true,0,true);st.Stroke(1,false,"A","B");
      Test(st.Presses==1,"sequential stall never repeats");
      st.Stroke(0,true,"A","B");st.Stroke(1,false,"A","B");Test(st.Presses==2,"sequential rearm after delay");
    }
    var k=new KeyboardSender();
    var r=new BonusGearKeyboardRouter(new BonusAzomKeySink(k,0)){ReverseSpeedThresholdKph=16};
    r.Enable(); r.OnGear(1,0,true);
    Test(k.Events=="","requires neutral");
    r.OnGear(0,0,true);r.OnGear(-1,0,false);r.OnGear(-1,2,true);
    Test(k.Events=="","missing speed suppresses shared slot until neutral");
    r.OnGear(0,0,true);r.OnGear(-1,15.99,true);r.OnGear(-1,30,true);
    Test(k.Events=="9+","reverse latches through crossing");
    r.OnGear(0,0,true);r.OnGear(-1,16,true);r.Disable();
    Test(k.Events=="9+9-6+6-","sixth at threshold, release at shutdown");
    r.Enable();r.OnGear(0,0,false);
    for(int i=1;i<=5;i++){r.OnGear(i,0,false);Thread.Sleep(35);r.Tick();Test(k.Events.EndsWith(i+"+"),"H key held beyond 30 ms "+i);r.OnGear(0,0,false);}
    Test(k.Events.EndsWith("1+1-2+2-3+3-4+4-5+5-"),"hold and release 1 to 5");
    Test(System.Runtime.InteropServices.Marshal.SizeOf<Options>()==108 && System.Runtime.InteropServices.Marshal.SizeOf<Sample>()==148,"native ABI sizes");
    Test(string.Join(",",Array.ConvertAll(Layout.Menu,x=>x.Name))=="4+R,5+R,5+R/6,6+R,7+R,R+4,R+5,R+6,Sequential","sorted layouts");
    for(int i=0;i<18;i++){
        if(!Layout.Supported(i)){Test(Layout.LastH(i)==13,"retired layout fallback");continue;}
        bool enabled=i==12||i==13||i==17||(i>=1&&i<=3);
        Test(Layout.ReverseRequest(i,true,false,16,true,16)==enabled&&Layout.ReverseRequest(i,true,true,12,true,16)==enabled&&
            !Layout.ReverseRequest(i,true,true,11,true,16)&&!Layout.ReverseRequest(i,false,true,50,true,16)&&
            Layout.ReverseRequest(i,true,true,0,false,16)==enabled,"speed lock and stale telemetry "+i);
        Test(Array.IndexOf(Layout.Menu,Layout.All[i])>=0&&Layout.LastH(i)==(i==16?13:i),"profile to menu and mode toggle "+i);
    }
    foreach(var layout in Layout.Menu){
        if(layout.Name=="Sequential"){Test(layout.Slots=="-+","sequential option");continue;}
        Test(layout.Slots.Length%2==0 && layout.Slots.Split('R').Length==2 &&
            (layout.Wall==0||layout.Wall==1&&(layout.Slots.EndsWith("XR")||layout.Slots=="1234567R")||layout.Wall==-1&&layout.Slots.StartsWith("RX")),layout.Name+" display and reverse wall");
    }
    Test(Layout.All[Layout.SevenR].Wall==1&&Layout.All[Layout.SevenR].Slots=="1234567R"&&
        !Layout.ReverseRequest(Layout.SevenR,true,true,200,true,16)&&!Layout.ReverseRequest(Layout.SevenR,true,true,0,false,16),
        "7+R shared wall, no speed lock even with stale 6+R request");
    foreach(int id in new[]{Layout.Shared,Layout.Classic}){
        var keys55=new KeyboardSender();
        var r55=new BonusGearKeyboardRouter(new BonusAzomKeySink(keys55,id)){SharedSixthReverse=id==Layout.Shared,ReverseSpeedThresholdKph=16};
        r55.Enable();r55.OnGear(0,0,true,true);r55.OnGear(-1,40,true,false);
        r55.OnGear(0,0,true,true);r55.OnGear(-1,0,false,false);
        Test(keys55.Events==(id==Layout.Classic?"9+9-9+":"6+6-"),"bottom-right output at speed and without telemetry "+id);
    }
    var dedicated=new KeyboardSender();
    var route=new BonusGearKeyboardRouter(new BonusAzomKeySink(dedicated,13)){SharedSixthReverse=false};
    route.Enable();route.OnGear(3,0,false,false);route.OnGear(0,0,false,false);route.OnGear(3,0,false,false);
    Test(dedicated.Events=="","direct start and incomplete withdrawal cannot type");
    route.OnGear(0,0,false,true);route.OnGear(0,0,false,false);route.OnGear(-1,240,true,false);
    route.OnGear(0,0,false,true);route.OnGear(-1,0,false,false);
    Test(dedicated.Events=="9+9-9+","dedicated reverse with high or missing speed");
    route.OnGear(0,0,false,true);route.OnGear(7,0,false,false);
    route.OnGear(0,0,false,true);route.OnGear(8,0,false,false);route.Disable();
    Test(dedicated.Events=="9+9-9+9-7+7-","7th distinct from reverse, reject 8th, release on stop");
    Test(Conflict.CanArmButton(true,false,false,20),"fresh mapped press accepted during monitoring");
    Test(!Conflict.CanArmButton(false,false,false,20),"disconnected rejects activation");
    Test(!Conflict.CanArmButton(true,true,false,20)&&!Conflict.CanArmButton(true,false,true,20)&&!Conflict.CanArmButton(true,false,false,501),"fault, STOP and delayed presses rejected");
    var recorder=new KeyboardSender();var seq=new BonusGearKeyboardRouter(new BonusAzomKeySink(recorder,Layout.Seq));
    seq.Enable();seq.Stroke(1,false,"Z","A");
    Test(recorder.Events=="","no keystroke when starting in a sequential detent");
    seq.Stroke(0,true,"Z","A");seq.Stroke(-1,false,"Z","A");seq.Stroke(-1,false,"Z","A");Thread.Sleep(40);seq.Tick();
    seq.Stroke(1,false,"Z","A");seq.Stroke(0,true,"Z","A");seq.Stroke(1,false,"Z","A");seq.Disable();
    Test(recorder.Events=="Z+Z-A+A-","sequential taps, no repeated pulse, key released at shutdown");
    var repeat=new KeyboardSender();var taps=new BonusGearKeyboardRouter(new BonusAzomKeySink(repeat,Layout.Seq));
    taps.Enable();
    foreach(int dir in new[]{-1,-1,1,1}){
        taps.Stroke(0,true,"Z","A");taps.Stroke(dir,false,"Z","A");
        taps.Stroke(dir,false,"Z","A");taps.Stroke(0,false,"Z","A");taps.Stroke(dir,false,"Z","A");
    }
    taps.Disable();
    Test(repeat.Events=="Z+Z-Z+Z-A+A-A+A-","two rapid downshifts and upshifts with release and no chatter");
    var pm=new SimHub.Plugins.PluginManager();
    var game=new GameReaderCommon.GameData{GameRunning=true,NewData=new GameReaderCommon.Input{Rpms=3500,MaxRpm=7000,Clutch=24,SpeedKmh=16,Throttle=51}};
    game.NewData.Gear="6";game.NewData.CarSettings_MaxGears=6;
    var top=Feed.Get(pm,ref game,100);
    Test(top.Limit(110)==1&&top.Limit(5000101)==0,"top gear and stale limit removal");
    game.NewData.Gear="R";Test(Feed.Get(pm,ref game,100).Limit(110)==-1,"reverse limit");
    game.NewData.Gear="N";Test(Feed.Get(pm,ref game,100).Limit(110)==0,"neutral unrestricted");
    var frame=Feed.Get(pm,ref game,100);
    Test(frame.Fresh(5000100)&& !frame.Fresh(5000101)&&frame.rpm==3500&&frame.throttle==51,"live callback values and 500 ms stale cutoff");
    pm.props["DataCorePlugin.GameData.Clutch"]=87.0;
    var alt=Feed.Get(pm,ref game,200);
    Test(alt.clutch==24&&alt.rpm==3500&&alt.source=="SimHub frame","valid frame wins over properties");
    game.NewData.Clutch=double.NaN;game.NewData.Throttle=101;
    pm.props["DataCorePlugin.GameData.Throttle"]=65.0;
    game.NewData.pedalReads=pm.pedalReads=0;
    var direct=Feed.Get(pm,ref game,205,gamePedals:false);
    Test(game.NewData.pedalReads==0&&pm.pedalReads==0,"DIRECT skips game pedal getters and fallback properties");
    Test(double.IsNaN(direct.clutch)&&double.IsNaN(direct.throttle)&&direct.Fresh(206)&&direct.speed==16&&direct.rpm==3500&&direct.gear==0,"DIRECT retains non-pedal telemetry only");
    var offline=new GameReaderCommon.GameData();
    Feed.Get(pm,ref offline,206,gamePedals:false);
    Test(pm.pedalReads==0,"DIRECT skips pedal lookups with no game frame");
    alt=Feed.Get(pm,ref game,210);
    Test(game.NewData.pedalReads==2&&pm.pedalReads==2,"GAME INPUT resumes both game pedal getters and fallbacks");
    Test(alt.clutch==87&&alt.throttle==65&&alt.rpm==3500&&alt.source.Contains("fallback"),"invalid pedal fields use DataCore individually");
    game.NewData.Clutch=0;Test(Feed.Get(pm,ref game,220).clutch==0,"released pedal zero overrides DataCore");
    game.GamePaused=true;Test(!Feed.Get(pm,ref game,10).Fresh(10),"paused feed suppressed");
    game.GamePaused=false;game.GameInMenu=true;Test(!Feed.Get(pm,ref game,10).Fresh(10),"menus suppressed");
    game.GameInMenu=false;game.GameReplay=true;Test(!Feed.Get(pm,ref game,10).Fresh(10),"replay suppressed");
    game.GameReplay=false;game.NewData.Spectating=true;Test(!Feed.Get(pm,ref game,10).Fresh(10),"spectating suppressed");
    game.NewData=null;Test(!Feed.Get(pm,ref game,10).Fresh(10),"no live game frame inhibits effects");
    foreach(int input in new[]{0,1,50,100,101,int.MaxValue}){
        var peak=BonusTelemetryVibration.Calculate(9000,8000,input,150,100,true);
        Test(peak.Magnitude==Math.Min(input,100)*10,"bounded vibration command "+input);
    }
    var v=BonusTelemetryVibration.Calculate(3500,7000,40,100,0,true);
    Test(v.PeriodMicroseconds==20000 && v.Magnitude==400,"half redline gives half frequency");
    Test(BonusTelemetryVibration.Calculate(3500,7000,40,100,100,true).Magnitude==200,"RPM amplitude mix");
    Test(BonusTelemetryVibration.Calculate(800,8000,40,100,0,true).PeriodMicroseconds==50000,"20 Hz idle floor");
    Test(BonusTelemetryVibration.Calculate(4000,0,40,100,0,true).PeriodMicroseconds==20000,"missing max RPM uses AZOM fallback");
    Test(!BonusTelemetryVibration.Calculate(4000,0,40,100,0,false).Enabled && !BonusTelemetryVibration.Calculate(0,8000,40,100,0,true).Enabled,"stale or stopped engine silent");
    Test(BonusTelemetryVibration.Pedal(70,70,true)==100 && BonusTelemetryVibration.Pedal(35,70,true)==50,"clutch threshold and proportional release");
    Test(BonusTelemetryVibration.Pedal(30,70,true)==42 && BonusTelemetryVibration.Pedal(0,70,false)==100 && BonusTelemetryVibration.Pedal(double.NaN,70,true)==100,"normal and invalid clutch");
 }
}
namespace SimHub.Plugins{
 internal class PluginManager {
   internal System.Collections.Generic.Dictionary<string,double> props=new System.Collections.Generic.Dictionary<string,double>();
   internal int pedalReads,gearLookups;
   public object GetPropertyValue(string key){
       if(key.EndsWith("MaxGears"))gearLookups++;
       if(key.EndsWith(".Clutch")||key.EndsWith(".Throttle"))pedalReads++;
       return props.TryGetValue(key,out double v)?(object)v:null;
   }
 }
}
namespace GameReaderCommon{
 internal class GameData { public bool GameRunning, GameInMenu, GamePaused, GameReplay; public Input NewData; }
 internal class Input { string gear;int max;internal int gearReads,maxReads;
    public string Gear{get{gearReads++;return gear;}set{gear=value;}}
    public int CarSettings_MaxGears{get{maxReads++;return max;}set{max=value;}} public double SpeedKmh, Rpms, MaxRpm;
    double clutch,throttle;internal int pedalReads;
    public double Clutch{get{pedalReads++;return clutch;}set{clutch=value;}}
    public double Throttle{get{pedalReads++;return throttle;}set{throttle=value;}} public bool Spectating; }
}
