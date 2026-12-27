using System;
using System.Threading;
namespace ShiftLab {
 public sealed partial class Host {
    void Run(IntPtr hwnd,Options o,bool keys,int threshold,long pressed=-1,object requested=null,string switchCause=null,bool modeSwitch=false){
        var cycle=new RecoveryCycle();
        if(switchCause!=null){
            cycle.Running();cycle.Next(clock.ElapsedMilliseconds);cycle.cause=switchCause;
        }
        int ticket=Volatile.Read(ref generation);
        bool Cancelled()=>ended||cancel||blocked||stalled||recovering||
            visibilityBusy||visibilityUnsafe||ticket!=Volatile.Read(ref generation)||settings==null;
        try{
            for(;;){
                cycle.retry=cycle.busyAcquire=false;
                // An active layout swap reuses the same AB9 and its rest check
                // without consuming a recovery attempt or bypassing button expiry.
                RunOnce(hwnd,o,keys,threshold,pressed,requested,cycle,modeSwitch||cycle.count>0);
                if(!cycle.retry)return;
                // A refused Acquire on the pinned AB9 started no effects. It consumes
                // time, but does not spend another guided restart reservation.
                if(!cycle.busyAcquire&&!cycle.Reserve(clock.ElapsedMilliseconds)){
                    // RunOnce already confirmed release. Stop force retries and
                    // leave the input-only watcher free to reconnect.
                    status="Repeated interruptions • returning to monitoring with forces off.";
                    interruption+=" • retry limit reached, forces off";
                    lastFault=interruption+" • "+status;
                    DriverEvents.Record(lastFault);
                    return;
                }
                autoPending=true;
                int delay=cycle.Next(clock.ElapsedMilliseconds);
                long until=Math.Min(cycle.Deadline,clock.ElapsedMilliseconds+delay);
                DriverEvents.Record("recovery probe "+cycle.count+" • "+(cycle.busyAcquire?"access busy":"guided retry")+" • "+Math.Max(0,until-clock.ElapsedMilliseconds)+" ms");
                while(clock.ElapsedMilliseconds<until&&!Cancelled()){
                    status=$"AUTO RECOVERY • attempt {cycle.count} in {Math.Max(0,until-clock.ElapsedMilliseconds)/1000.0:0.0}s • lever may move • Toggle or STOP cancels";
                    WaitForRetry();
                }
                if(Cancelled()){
                    status="Auto recovery cancelled";
                    interruption=cycle.cause+" • cancelled";
                    return;
                }
                if(clock.ElapsedMilliseconds>=cycle.Deadline){
                    lastFault=interruption=cycle.cause+" • recovery window elapsed, monitoring only";
                    status=lastFault;DriverEvents.Record(status);return;
                }
                var a=settings;
                if(a==null||a.o.layout!=o.layout||a.o.gain>o.gain||a.keys!=keys||resetNeeded){
                    status="Recovery cancelled • configuration changed";return;
                }
                if(Interlocked.CompareExchange(ref claimed,1,0)!=0){
                    status="Recovery cancelled • session already claimed";return;
                }
                if(Cancelled()){Interlocked.Exchange(ref claimed,0);return;}
                // Keep the same worker, cancellation generation and device identity.
                o=a.o;o.assist=1;threshold=a.threshold;pressed=-1;requested=null;
                releasedKeys=false;
                status="AUTO RECOVERY • reopening original AB9 for guided centring";
            }
        }finally{autoPending=false;}
    }
 }
}
