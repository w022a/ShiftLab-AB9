using System;
using System.Threading;

namespace ShiftLab {
 public sealed partial class Host {
    // The action publishes one observation after handing control to the existing
    // command path. No overlay callback can issue a driver command.
    // The same inset on both edges, also on ultrawide screens.
    internal static double OverlayInset(double w,double h)=>Math.Round(Math.Min(w,h)*.05);
    enum Intent { Start, Stop, Change, Verify }
    sealed class Observation {
        internal Preview preview;
        internal Intent action;
        internal bool expectedOn;
        internal int rejected;
        internal string previousFault;
        internal string profile;
    }
    int rejectionCount;
    partial void ShowObservation(Observation observation);
    void ObserveAction(string cmd){
        string previousFault=lastFault;
        int rejected=Volatile.Read(ref rejectionCount);
        bool active=!readOnly;
        Intent intent=Intent.Start;
        Dispatch(cmd,ref intent);
        ShowObservation(new Observation{action=intent,previousFault=previousFault,rejected=rejected,
            expectedOn=intent==Intent.Start||(intent==Intent.Change&&active)});
    }
    sealed class Card {
        internal readonly string line,detail,colour;
        internal readonly int layout;
        internal readonly int duration;
        internal Card(int layout,string line,string detail,string colour,int duration){
            this.layout=layout;this.line=line;this.detail=detail;this.colour=colour;
            this.duration=duration;
        }
    }
    Card Describe(Observation request){
        if(request.preview!=null){
            var p=request.preview;
            return new Card(p.target,p.running?"FORCES ON":"FORCES OFF","",p.running?"#FF44E6B0":"#FF98A9B5",0);
        }
        var config=settings;
        var sample=lastSample;
        var layout=config?.o.layout??-1;
        bool rejected=Volatile.Read(ref rejectionCount)!=request.rejected;
        string note=rejected?buttonNotice.Replace("Button • ",""):request.profile??"";
        string Short(string s)=>s.Length>36?s.Substring(0,35)+"…":s;
        Card Waiting(string text,string more="Keep lever clear")=>new Card(layout,text,more,"#FFFFB44C",0);
        Card Problem(string text,string more)=>new Card(layout,text,Short(more),"#FFFF626E",5500);
        if(blocked)return Problem("STOP UNCONFIRMED","Cut base power and check SimHub");
        if(recovering)return Busy?Waiting("VERIFYING STOP","Cut power if forces persist"):
            Problem("STOP UNCONFIRMED","Cut base power and check SimHub");
        if(stalled&&Busy&&!readOnly)return Waiting("DRIVER TIMEOUT","Cut power if forces persist");
        if(changingMode&&request.action!=Intent.Stop)
            return Waiting("SWITCHING MODE",request.expectedOn?"Restarting forces • keep clear":"Forces off");
        if(Volatile.Read(ref queued)!=null||transferring)return request.action==Intent.Stop?Waiting("CANCELLING"):Waiting("INITIALISING");
        if(!readOnly&&Busy&&cancel)return Waiting("STOPPING FORCES","Waiting for release");
        if(portWaiting&&autoPending)return Waiting("AB9 PORT BUSY","Retrying • STOP cancels");
        if(autoPending&&(!connected||readOnly))return Waiting("RECOVERING");
        if(!readOnly&&Busy){
            if(releasedKeys)return Waiting("CHECKING DRIVER");
            if(!connected||sample==null||sample.layout!=layout)return Waiting("INITIALISING");
            switch(sample.sample.phase){
                case 4:return Waiting("WAITING FOR STILLNESS","Release the lever and keep clear");
                case 1:return Waiting("LEAVING GEAR");
                case 2:return Waiting("AUTO-CENTRING");
                case 3:return Waiting("SETTLING");
                case 0:break;
                default:return Waiting("INITIALISING");
            }
            if(config==null||sample.sample.gain<config.o.gain)return Waiting("ENGAGING FORCES");
            if(rejected&&request.action==Intent.Start)return new Card(layout,"FORCES ON","Already running","#FF44E6B0",2800);
            if(rejected)return Problem("FORCES ON",note);
            return new Card(layout,"FORCES ON",Short(note==""?"Ready":note),"#FF44E6B0",2800);
        }
        if(resetNeeded||stalled)return Problem("FORCES OFF","Check ShiftLab before restarting");
        if(rejected)return Problem("FORCES OFF",note);
        if(request.action==Intent.Verify)return new Card(layout,"FORCES OFF","Check monitoring before starting","#FFFFB44C",4200);
        if(request.expectedOn){
            string why=lastFault==request.previousFault?"":lastFault??"";
            if(why.Contains("AB9 configuration port"))why="Port busy • check MOZA apps";
            else if(why.Contains("lever still moving"))why="Lever did not settle";
            else if(why.Contains("guide stalled"))why="Centring stalled • check travel";
            else why="Check ShiftLab for details";
            return Problem("START FAILED • OFF",why);
        }
        return new Card(layout,"FORCES OFF",Short(note!=""?note:request.action==Intent.Change?"Mode selected":"Stopped"),"#FF98A9B5",2800);
    }
 }
}
