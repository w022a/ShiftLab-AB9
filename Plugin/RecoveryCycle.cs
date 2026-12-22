namespace ShiftLab {
 // A new object per manually started session. Never persisted across restarts.
 internal sealed class RecoveryCycle {
    internal bool active, retry;
    internal int count;
    internal long interrupted;
    internal string cause="";
    // A brief successful reopen must not erase recent attempts.
    readonly System.Collections.Generic.Queue<long> attempts=new System.Collections.Generic.Queue<long>();
    internal bool Reserve(long now){
        while(attempts.Count>0&&now-attempts.Peek()>=30000)attempts.Dequeue();
        if(attempts.Count>=3)return false;
        attempts.Enqueue(now);
        return true;
    }
    internal void Running(){
        active=true;count=0;interrupted=0;
    }
    internal static bool Eligible(bool enabled,bool active,int kind,bool released,bool stop,bool fault){
        return enabled&&active&&(kind==1||kind==3)&&released&&!stop&&!fault;
    }
    internal static bool MonitorOnly(bool input,int kind,bool released,bool unsafeState)=>
        released&&!unsafeState&&(kind==2||input&&kind==1);
    internal int Next(long now){
        if(count==0)interrupted=now;
        count++;
        return count==1?1000:count==2?2000:5000;
    }
 }
}
