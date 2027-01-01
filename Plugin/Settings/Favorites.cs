// Profiles capture the current stars on explicit save.
// Bits use stable layout IDs. Traversal follows the order of Layout.Menu.
using System;
using System.Threading;
using System.Linq;
namespace ShiftLab {
 internal static class Favorites {
    internal const string Key="favoriteLayouts";
    internal const int Defaults=(1<<Layout.SixR)|(1<<Layout.Seq);
    internal const int Pause=2000;
    internal const int Limit=5;
    internal static int Read(Preferences p)=>LimitMask(p.Get(Key,Defaults,0,(1<<(Layout.Classic+1))-1));
    internal static int Bit(int index)=>1<<Array.IndexOf(Layout.All,Layout.Menu[index]);
    internal static int[] Ids(int mask)=>Layout.Menu.Select(item=>Array.IndexOf(Layout.All,item))
        .Where(id=>(mask&(1<<id))!=0).ToArray();
    internal static int LimitMask(int mask)=>Ids(mask).Take(Limit).Aggregate(0,(m,i)=>m|(1<<i));
 }
 public sealed partial class PluginSession {
    int favorites=Favorites.Defaults;
    sealed class Preview {
        internal int target,ticket,source;
        internal int[] row;
        internal int At(int column){
            int i=column-(6-row.Length)/2;
            return i<0||i>=row.Length?-1:row[i];
        }
        internal long due;
        internal bool running;
        internal object snapshot,session;
    }
    Preview pendingPreview;
    Preview CancelPreview()=>Interlocked.Exchange(ref pendingPreview,null);
    bool ReadyForPreview()=>!ModeBlocked()&&!changingMode&&queued==null&&
        settings!=null&&selectPattern!=null&&connected&&Busy&&!cancel&&
        (readOnly||lastSample?.sample.phase==0);
    bool ValidPreview(Preview p)=>ReadyForPreview()&&p.ticket==Volatile.Read(ref generation)&&
        p.snapshot==settings&&p.session==worker&&readOnly!=p.running;
    void CycleFavorites(){
        Preview p;
        lock(buttonGate){
            if(!ReadyForPreview())return;
            long now=clock.ElapsedMilliseconds;
            var prior=Volatile.Read(ref pendingPreview);
            var config=settings;
            int source=config.o.layout;
            var ids=Favorites.Ids(Volatile.Read(ref favorites));
            if(ids.Length<2)return;
            bool advance=prior!=null&&now<prior.due&&ValidPreview(prior);
            int next=advance?ids[(Array.IndexOf(ids,prior.target)+1)%ids.Length]:source;
            var row=Array.IndexOf(ids,source)<0?new[]{source}.Concat(ids).ToArray():ids;
            p=new Preview{target=next,source=source,row=row,
                due=now+Favorites.Pause,ticket=Volatile.Read(ref generation),
                running=!readOnly,snapshot=config,session=worker};
            Interlocked.Exchange(ref pendingPreview,p);
        }
        ShowObservation(new Observation{preview=p,action=Intent.Change,expectedOn=p.running,
            previousFault=lastFault,rejected=Volatile.Read(ref rejectionCount)});
        ScheduleSelection(p);
    }
    partial void ScheduleSelection(Preview p);
    // Only the newest request can commit. The SimHub display cannot arm forces.
    void CommitSelection(Preview p){
        if(p==null||p!=Volatile.Read(ref pendingPreview))return;
        long elapsed=clock.ElapsedMilliseconds-p.due;
        if(elapsed<0){ScheduleSelection(p);return;}
        if(Interlocked.CompareExchange(ref pendingPreview,null,p)!=p)return;
        if(elapsed>500||!ValidPreview(p)||p.target==p.source)return;
        var result=new Observation{action=Intent.Change,target=p.target,expectedOn=p.running,
            previousFault=lastFault,rejected=Volatile.Read(ref rejectionCount)};
        ToggleMode(p.due,p.ticket,p.target);
        ShowObservation(result);
    }
    double RemainingWidth(){
        var p=Volatile.Read(ref pendingPreview);
        if(p==null)return 0;
        return 52.0*Math.Max(0,Math.Min(Favorites.Pause,p.due-clock.ElapsedMilliseconds))/Favorites.Pause;
    }
 }
}
