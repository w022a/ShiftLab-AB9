using System;
using System.Diagnostics;
using System.Threading;
namespace ShiftLab {
 // A single-use request scoped to this loaded assembly. No disk or OS state.
 internal sealed class GameHandoff {
    static GameHandoff slot;
    internal readonly string source;
    readonly int layout,gain;
    readonly bool keys;
    readonly long at;
    long detected=-1;
    internal string destination="";
    internal const int Window=15000,Settle=2000;
    internal static long Now=>(long)(Stopwatch.GetTimestamp()*(1000.0/Stopwatch.Frequency));
    internal GameHandoff(string game,int pattern,int power,bool output,long now){
        source=game;layout=pattern;gain=power;keys=output;at=now;
    }
    internal static bool CanOffer(bool optIn,bool requested,bool clean,bool cancelled,bool fault)
        => optIn&&requested&&clean&&!cancelled&&!fault;
    internal static void Offer(GameHandoff request)=>Interlocked.Exchange(ref slot,request);
    internal static GameHandoff Take(long now){
        var value=Interlocked.Exchange(ref slot,null);
        return value!=null&&now>=value.at&&now-value.at<=6000?value:null;
    }
    internal static string Name(string name)=>string.IsNullOrWhiteSpace(name)?"":name.Trim();
    // A negative value cancels. Zero permits one guided attempt.
    internal int Wait(long now,string target,bool running,int pattern,int power,bool output){
        target=Name(target);
        if(now<at||now-at>=Window||source.Length==0||pattern!=layout||power>gain||keys!=output)return -1;
        if(target.Length==0)return detected<0?Window:-1;
        if(string.Equals(source,target,StringComparison.OrdinalIgnoreCase))return -1;
        if(destination.Length>0&&!string.Equals(destination,target,StringComparison.OrdinalIgnoreCase))return -1;
        destination=target;
        if(!running)return detected<0?Window:-1;
        if(detected<0)detected=now;
        return (int)Math.Max(0,Settle-(now-detected));
    }
 }
}
