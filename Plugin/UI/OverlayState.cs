using System;
using System.Threading;

namespace ShiftLab {
 public sealed partial class PluginSession {
    // The action publishes one observation after handing control to the existing
    // command path. No overlay callback can issue a driver command.
    // The same inset on both edges, also on ultrawide screens.
    internal static double OverlayInset(double w,double h)=>Math.Round(Math.Min(w,h)*.05);
    enum Intent { Start, Stop, Change, Verify }
    sealed class Observation {
        internal Preview preview;
        internal Intent action;
        internal int target=-1;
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
        Intent intent=Intent.Start;
        Dispatch(cmd,ref intent);
        ShowObservation(new Observation{action=intent,previousFault=previousFault,rejected=rejected,
            expectedOn=intent==Intent.Start});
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
        Card Progress(string detail){
            bool change=request.action==Intent.Change && Layout.Supported(request.target);
            int destination=change?request.target:layout;
            string heading=request.action==Intent.Stop?"FORCES STOPPING":
                autoPending?"RECOVERING FORCES":change?"CHANGING TO "+Layout.All[destination].Name.ToUpperInvariant():"FORCES STARTING";
            return new Card(destination,heading,detail,"#FFFFB44C",0);
        }
        Card Problem(string text,string more)=>new Card(layout,text,Short(more),"#FFFF626E",5500);
        if(blocked)return Problem("STOP UNCONFIRMED","Cut base power and check SimHub");
        if(recovering)return Busy?new Card(layout,"VERIFYING STOP","Cut power if forces persist","#FFFFB44C",0):
            Problem("STOP UNCONFIRMED","Cut base power and check SimHub");
        if(stalled&&Busy&&!readOnly)return new Card(layout,"DRIVER TIMEOUT","Cut power if forces persist","#FFFFB44C",0);
        if(changingMode&&request.action!=Intent.Stop)
            return Progress(request.expectedOn?"Releasing forces":"Selecting pattern");
        if(Volatile.Read(ref queued)!=null||transferring)return Progress(request.action==Intent.Stop?"Cancelling":"Initialising");
        if(!readOnly&&Busy&&cancel)return new Card(layout,"FORCES STOPPING","Releasing forces","#FFFFB44C",0);
        if(portWaiting&&autoPending)return Progress("AB9 port busy • STOP cancels");
        if(autoPending&&(!connected||readOnly))return Progress("Retrying • keep lever clear");
        if(!readOnly&&Busy){
            if(outputReleased)return Progress("Checking driver");
            if(!connected||sample==null||sample.layout!=layout)return Progress("Initialising");
            switch(sample.sample.phase){
                case 4:return Progress("Waiting for stillness");
                case 1:return Progress("Leaving gear");
                case 2:return Progress("Auto-centring");
                case 3:return Progress("Settling");
                case 0:break;
                default:return Progress("Initialising");
            }
            if(config==null||sample.sample.gain<config.o.gain)return Progress("Engaging forces");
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
            else if(why.Contains("guide settling timeout")||why.Contains("recovery window elapsed before centring"))why="Lever did not settle";
            else if(why.Contains("guide stalled"))why="Centring stalled • check travel";
            else why="Check ShiftLab for details";
            return Problem("START FAILED • OFF",why);
        }
        return new Card(layout,"FORCES OFF",Short(note!=""?note:request.action==Intent.Change?"Mode selected":"Monitoring"),"#FF98A9B5",2800);
    }
 }
}
