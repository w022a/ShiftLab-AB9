using System;
using System.Threading;
namespace ShiftLab {
 public sealed partial class PluginSession {
    readonly object switchGate=new object();
    volatile GameHandoff handoff;
    volatile bool processDetected,gameRunning,cleanRelease;
    volatile string selectedGame="";
    string ManagerName(){
        try{return GameHandoff.Name(PluginManager.GameName);}catch{return "";}
    }
    bool ProcessLive(){
        try{return processDetected||gameRunning||PluginManager.GameManager.GameProcessDetected;}
        catch{return processDetected||gameRunning;}
    }
    void BeginInstance(){
        selectedGame=ManagerName();
        handoff=GameHandoff.Take(GameHandoff.Now);
        if(Suspended)handoff=null;
        if(handoff!=null){
            autoPending=true;
            status="Checking game switch • STOP cancels";
        }
    }
    void EndInstance(){
        int before=Volatile.Read(ref generation);
        var a=settings;
        bool requested=!Suspended&&Busy&&!readOnly&&!cancel&&
           ((connected&&lastSample?.sample.phase==0)||(autoPending&&handoff==null));
        ended=true;cancel=true;ReleaseOutput();
        bool joined=worker?.Join(1500)??true;
        prefs.Finish();
        bool clean=joined&&cleanRelease&&!connected&&Volatile.Read(ref claimed)==0;
        lock(switchGate){
            bool offer=GameHandoff.CanOffer(a!=null,requested,clean,
                before!=Volatile.Read(ref generation),blocked||recovering||resetNeeded||stalled||
                visibilityBusy||visibilityUnsafe||selectedGame.Length==0||prefs.Error.Length!=0);
            if(offer)GameHandoff.Offer(new GameHandoff(selectedGame,a.o.layout,a.o.gain,GameHandoff.Now));
        }
    }
    void DropSwitch(string why){
        lock(switchGate){
            if(handoff==null)return;
            handoff=null;autoPending=false;
            status="Game switch cancelled • "+why;
            DriverEvents.Record(status);
        }
    }
    bool TrySwitch(IntPtr hwnd){
        if(handoff==null)return false;
        string game=ManagerName();
        if(game.Length==0)game=selectedGame;
        bool running=ProcessLive();
        lock(switchGate){
            var h=handoff;
            if(h==null)return false;
            var a=settings;
            if(a==null||prefs.Error.Length!=0||ended||blocked||stalled||recovering||
               resetNeeded||visibilityUnsafe||cancel||Busy||!monitorWanted){
                DropSwitch("opt-out or interlock");return false;
            }
            int wait=h.Wait(GameHandoff.Now,game,running,a.o.layout,a.o.gain);
            if(wait<0){DropSwitch("no confirmed game change or settings changed");return false;}
            if(wait>0){
                status="GAME SWITCH • "+h.source+" → "+game+(running&&game.Length!=0?
                   $" • guiding in {wait/1000.0:0.0}s":" • waiting for game detection")+" • Toggle or STOP cancels";
                return true;
            }
            selectedGame=game;
            handoff=null;
            var o=a.o;o.assist=1;
            var cause="Game switch • "+h.source+" → "+game;
            DriverEvents.Record(cause+" • guided reopen");
            try{Start(hwnd,o,a.threshold,cause);}
            finally{if(!Busy)autoPending=false;}
            return true;
        }
    }
 }
}
