using System;
namespace ShiftLab {
 public sealed partial class PluginSession {
    Observation captured;
    partial void ShowObservation(Observation observation){captured=observation;}
    static void OverlayTests(Action<bool,string> test){
        test(OverlayInset(3440,1440)==72,"ultrawide equal margins");
        test(OverlayInset(1920,1080)==54,"1080p equal margins");
        test(OverlayInset(3840,2160)==108,"4K equal margins");
        test(OverlayInset(1080,1920)==54,"portrait inset stays inside available width");
        var h=new PluginSession();h.RegisterActions();h.Listen();
        h.settings.o.layout=Layout.SixR;h.settings.o.gain=40;
        h.selectPattern=id=>h.settings.o.layout=id;
        Card Read()=>h.Describe(h.captured);
        void Press(string cmd){h.clock.ElapsedMilliseconds+=610;h.actions["ShiftLab."+cmd]();}
        Press("ToggleSequential");Press("ToggleSequential");
        h.clock.ElapsedMilliseconds+=Favorites.Pause;h.CommitSelection(h.pendingPreview);
        test(Read().layout==Layout.Seq&&Read().line=="FORCES OFF","overlay sequential stays off");
        Press("ToggleSequential");Press("ToggleSequential");
        h.clock.ElapsedMilliseconds+=Favorites.Pause;h.CommitSelection(h.pendingPreview);
        test(Read().layout==Layout.SixR&&Read().line=="FORCES OFF","overlay names restored H");
        Press("AutoCentreAndEngage");
        test(Read().duration==0&&Read().line=="FORCES STARTING"&&Read().detail=="Initialising","overlay queued enable");
        h.queued=null;h.readOnly=false;h.lastSample=new Snap{layout=Layout.SixR};
        h.portWaiting=h.autoPending=true;
        test(Read().line=="RECOVERING FORCES"&&Read().detail.Contains("port busy")&&Read().duration==0,"port contention stays visible during retry");
        h.portWaiting=h.autoPending=false;
        foreach(int phase in new[]{4,1,2,3}){
            h.lastSample.sample.phase=phase;
            test(Read().duration==0&&Read().line=="FORCES STARTING"&&Read().detail==new[]{"","Leaving gear","Auto-centring","Settling","Waiting for stillness"}[phase],"overlay holds for phase "+phase);
        }
        h.lastSample.sample.phase=0;h.lastSample.sample.gain=2;
        test(Read().line=="FORCES STARTING"&&Read().detail=="Engaging forces","overlay gain still ramping");
        h.lastSample.sample.gain=40;
        test(Read().line=="FORCES ON"&&Read().duration==2800,"overlay ready");
        Press("AutoCentreAndEngage");
        test(Read().detail=="Already running","overlay repeat start");
        Press("ToggleForces");
        test(h.captured.action==Intent.Stop&&Read().line=="FORCES OFF","overlay toggle stop");
        h.Listen();Press("ToggleForces");
        test(h.captured.action==Intent.Start&&Read().duration==0,"overlay toggle start");
        h.queued=null;h.readOnly=false;h.lastSample.sample.phase=2;
        Press("DisableForces");h.Busy=true;
        test(Read().line=="FORCES STOPPING"&&Read().detail=="Releasing forces","overlay stop in guide waits");
        h.recovering=true;
        test(Read().line=="VERIFYING STOP","overlay uncertain stop");
        h.Busy=false;
        test(Read().line=="STOP UNCONFIRMED","overlay stop interlock");
        h.recovering=false;h.Listen();Press("AutoCentreAndEngage");h.queued=null;
        h.lastFault="guide stalled";
        test(Read().line.Contains("FAILED")&&Read().duration==5500,"overlay failed guide");
        h.autoPending=true;
        test(Read().line=="RECOVERING FORCES"&&Read().duration==0,"overlay retry pending");
        h.autoPending=false;h.captured=new Observation{profile="Race",action=Intent.Change,target=Layout.Seq,rejected=h.rejectionCount};
        test(Read().detail=="Race"&&Read().line=="FORCES OFF","overlay inactive profile");
        h.captured.profile=new string('M',60);
        test(Read().detail.Length==36&&Read().detail.EndsWith("…"),"compact long profile name");
        h.captured.profile="Race";
        h.changingMode=true;h.captured.expectedOn=true;
        test(Read().line=="CHANGING TO SEQUENTIAL"&&Read().layout==Layout.Seq&&Read().detail=="Releasing forces","overlay active mode change");
        h.changingMode=false;h.settings.o.layout=Layout.Seq;h.readOnly=false;
        test(Read().line=="CHANGING TO SEQUENTIAL"&&Read().detail=="Initialising","overlay ignores stale H sample");
        h.lastSample.layout=Layout.Seq;
        foreach(int phase in new[]{4,1,2,3}){
            h.lastSample.sample.phase=phase;
            test(Read().line=="CHANGING TO SEQUENTIAL"&&Read().duration==0,"stable sequential change heading "+phase);
        }
        h.lastSample.sample.phase=0;
        test(Read().layout==Layout.Seq&&Read().line=="FORCES ON"&&Read().detail=="Race","overlay active profile");
    }
 }
}
