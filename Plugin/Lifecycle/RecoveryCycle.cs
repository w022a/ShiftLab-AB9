namespace ShiftLab {
 // A new object per manually started session. Never persisted across restarts.
 internal sealed class RecoveryCycle {
    internal bool active,nearRetry;
    internal int retryKind;
    internal bool Automatic=>count>0;
    internal bool BusyAcquire=>retryKind==4 && Automatic;
    internal const int NearTarget=5,PortBusy=6;
    internal bool AllowGuide(int kind,int release){
        return kind==NearTarget && release==4 && !nearRetry;
    }
    internal int count;
    internal const int WindowMs=30000;
    internal long interrupted=-1;
    internal void BeginLoss(long now){if(interrupted<0)interrupted=now;}
    internal long Deadline=>interrupted+WindowMs;
    internal static int Backoff(int attempt)=>attempt==1?1000:attempt==2?2000:5000;
    internal string cause="";
    // A brief successful reopen must not erase recent attempts.
    readonly System.Collections.Generic.Queue<long> attempts=new System.Collections.Generic.Queue<long>();
    internal int Remaining(long now){
        while(attempts.Count>0&&now-attempts.Peek()>=WindowMs)attempts.Dequeue();
        return 3-attempts.Count;
    }
    internal bool Reserve(long now){
        if(Remaining(now)==0)return false;
        attempts.Enqueue(now);
        return true;
    }
    // A confirmed guided start has a pinned device and a validated command.
    // Allow loss recovery immediately without clearing the current retry budget.
    internal void GuideAccepted(){active=true;}
    internal void Running(){
        active=true;nearRetry=false;count=0;interrupted=-1;retryKind=0;
    }
    // One decision drives both the retry and its diagnostic.
    internal string Refusal(bool enabled,int kind,bool released,bool stop,bool fault,bool guideRetry=false){
        if(stop)return "cancelled";
        if(fault)return "interlock";
        if(!released)return "release or guide not eligible";
        if(nearRetry)return "guide retry used";
        if(!enabled)return "settings unavailable";
        if(kind==NearTarget)return guideRetry?null:"guide not verified";
        if(!active)return "start not accepted";
        return kind>0?null:"restart blocked";
    }
    // Only guided restart depends on retry kind. A released native fault can
    // return to the ordinary input-only probe even when no restart is eligible.
    internal static bool MonitorOnly(bool nativeFailure,bool watchdogStop,bool released,bool unsafeState)=>
        (nativeFailure||watchdogStop)&&released&&!unsafeState;
    internal int Next(long now){
        BeginLoss(now);
        count++;
        return Backoff(count);
    }
 }
}
