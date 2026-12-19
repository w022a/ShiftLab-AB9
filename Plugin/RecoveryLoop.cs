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
                cycle.retry=false;
                // An active layout swap reuses the same AB9 and its rest check
                // without consuming a recovery attempt or bypassing button expiry.
                RunOnce(hwnd,o,keys,threshold,pressed,requested,cycle,modeSwitch||cycle.count>0);
                if(!cycle.retry)return;
                if(!cycle.Reserve(clock.ElapsedMilliseconds)){
                    resetNeeded=true;
                    status="Recovery paused • repeated device interruptions. Check for other controllers, then Reset or Toggle.";
                    lastFault=interruption+" • "+status;
                    DriverEvents.Record(lastFault);
                    return;
                }
                autoPending=true;
                int delay=cycle.Next(clock.ElapsedMilliseconds);
                long until=clock.ElapsedMilliseconds+delay;
                DriverEvents.Record("guided recovery attempt "+cycle.count+" in "+delay+" ms");
                while(clock.ElapsedMilliseconds<until&&!Cancelled()){
                    status=$"AUTO RECOVERY • attempt {cycle.count} in {Math.Max(0,until-clock.ElapsedMilliseconds)/1000.0:0.0}s • lever may move • Toggle or STOP cancels";
                    WaitForRetry();
                }
                if(Cancelled()){
                    status="Auto recovery cancelled";
                    interruption=cycle.cause+" • cancelled";
                    return;
                }
                var a=settings;
                if(a==null||a.o.layout!=o.layout||a.keys!=keys||resetNeeded){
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
