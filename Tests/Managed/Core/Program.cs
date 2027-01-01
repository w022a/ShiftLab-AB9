using System;
using ShiftLab;
using System.Threading;
using MozaPlugin.Devices.Ab9Flight;
class Program {
 static void Test(bool result,string name){
    if(!result)throw new Exception(name);
    Console.WriteLine("PASS "+name);
 }
 static void Main(){
    PedalTests.Run(Test);
    ButtonTests.Run(Test);
    foreach(string versionText in new[]{"9.13.15","9.13.15.0","9.13.16","9.14.0","10.0.0","9.13.100"})Test(SimHubVersion.Supported(versionText),"supported "+versionText);
    foreach(string versionText in new[]{"9.13.14","9.9.99","9.13.9","1.0.0.0","9.13","",null})Test(!SimHubVersion.Supported(versionText),"disabled "+versionText);
    MonitorTextTest.Run(Test);
    bool preserved=true;
    for(int n=600;n<=12000;n++)preserved &= Profiles.GrindRpm(Profiles.GrindHz(n))==n;
    Test(preserved,"All 11401 grind RPM values survive Hz display and profile reload conversion");
    Test(Profiles.GrindHz(1800)==30 && Profiles.GrindRpm(10)==600 && Profiles.GrindRpm(200)==12000,"Grind frequency default and limits");
    BaseTests.Run(Test);
    ReleaseTests.Run(Test);
    PluginSession.CheckActions(Test);
    ProfilesTest.Run(Test);
    var folder=System.IO.Directory.CreateTempSubdirectory();
    var path=System.IO.Path.Combine(folder.FullName,"settings.txt");
    var prefs=new Preferences(path);
    Test(!Layout.ExitConfirmed(false,false,()=>false)&&!Layout.ExitConfirmed(true,true,()=>false)&&
        !Layout.ExitConfirmed(true,false,()=>true)&&Layout.ExitConfirmed(true,false,()=>false),
        "reverse exit requires known targets, no active manager and no matching process");
    var near=new RecoveryCycle();
    Test(near.AllowGuide(5,4)&&!near.AllowGuide(5,2)&&!near.AllowGuide(0,4),"near-target retry requires specific release and native approval");
    Test((near.Refusal(true,5,true,false,false)!=null)&&near.Refusal(true,5,true,false,false,near.AllowGuide(5,4))==null,"near retry requires verified release even if ordinary release flag is set");
    near.nearRetry=true;
    near.GuideAccepted();
    Test((near.Refusal(true,3,true,false,false)!=null),"near retry cannot chain ordinary recovery before ready");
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
    Test((approved.Refusal(true,3,true,false,false)!=null),"no restart before validated device acquisition");
    approved.GuideAccepted();
    Test((approved.Refusal(true,3,true,false,false)==null)&&(approved.Refusal(true,1,true,false,false)==null),"startup timing and ownership interruptions allow retry");
    approved.Next(100);approved.Reserve(100);approved.GuideAccepted();
    Test(approved.Deadline==30100&&approved.count==1&&approved.Remaining(101)==2,"guide acceptance keeps retry deadline and reservations");
    Test((approved.Refusal(true,0,true,false,false)!=null)&&(approved.Refusal(true,3,false,false,false)!=null)&&(approved.Refusal(true,3,true,true,false)!=null),"mechanical fault, uncertain stop and user cancel suppress restart");
    cycle.Running();Test(cycle.Next(20000)==1000&&cycle.interrupted==20000,"reset backoff after successful guide");
    for(int i=0;i<32;i++)for(int kind=0;kind<=8;kind++){
        var candidate=new RecoveryCycle{active=(i&2)!=0};
        bool actual=candidate.Refusal((i&1)!=0,kind,(i&4)!=0,(i&8)!=0,(i&16)!=0,candidate.AllowGuide(kind,4))==null;
        if(actual!=((i==7&&kind>0&&kind!=RecoveryCycle.NearTarget)||((i==5||i==7)&&kind==RecoveryCycle.NearTarget)))throw new Exception("recovery eligibility mismatch");
    }
    Test(RecoveryCycle.MonitorOnly(true,false,true,false)&&!RecoveryCycle.MonitorOnly(true,false,false,false)&&
        !RecoveryCycle.MonitorOnly(true,false,true,true)&&!RecoveryCycle.MonitorOnly(false,false,true,false),
        "native faults including polling delay resume monitoring only after release and without interlocks");
    Test(RecoveryCycle.MonitorOnly(false,true,true,false)&&!RecoveryCycle.MonitorOnly(false,true,false,false)&&
        !RecoveryCycle.MonitorOnly(false,true,true,true)&&(approved.Refusal(true,3,true,true,true)!=null),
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
    prefs.Set("hold",0);prefs.Set("monitorX",-1024);prefs.Set("longitudinal",21);prefs.Flush();
    prefs.Set("breakaway",7);prefs.Set("seqReset",68);prefs.Set("layout",13);prefs.Set("channel",24);prefs.Set("torque",0);prefs.Set("retention",66);prefs.Set("load",39);prefs.Finish();
    var restored=new Preferences(path);
    Test(typeof(Options).GetField("breakaway")==null && restored.Get("retention",0,0,100)==66,"legacy breakaway setting cannot change the torque options");
    Test(restored.Get("seqReset",50,10,85)==68,"saved sequential reset point");
    Test(restored.Get("longitudinal",0,0,100)==21&&restored.Get("monitorX",0,-64000,64000)==-1024&&restored.Get("channel",20,5,30)==24,"persist, replace, shutdown, reload and explicit opt-outs");
    restored.Set("channel",33);restored.Finish();
    var again=new Preferences(path);
    Test(again.Get("channel",20,5,30)==20,"opt back in and reject invalid channel");
    again.Finish();folder.Delete(true);
    Test(again.Get("layout",0,0,15)==13,"persist and reload 6+R");
    Test(!again.Flag("torque",true)&&again.Get("retention",0,0,100)==66&&again.Get("load",0,0,100)==39,"saved independent torque preferences");
    Test(Conflict.CanMonitor(true,false,false,false,false),"automatic monitoring");
    for(int j=0;j<5;j++){
        Test(!Conflict.CanMonitor(j!=0,j==1,j==2,j==3,j==4),"inhibit monitoring during "+new[]{"disconnect","exit","uncertain stop","fault","active session"}[j]);
    }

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
    Test(Conflict.CanArmButton(true,false,false,20),"fresh mapped press accepted during monitoring");
    Test(!Conflict.CanArmButton(false,false,false,20),"disconnected rejects activation");
    Test(!Conflict.CanArmButton(true,true,false,20)&&!Conflict.CanArmButton(true,false,true,20)&&!Conflict.CanArmButton(true,false,false,501),"fault, STOP and delayed presses rejected");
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
