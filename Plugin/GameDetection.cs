using System;
using System.Diagnostics;
using System.Linq;
namespace ShiftLab {
 public sealed partial class Host {
    volatile GameProcesses keyTargets=GameProcesses.Empty;
    // Run on the existing SimHub dispatcher timer, never enumerate processes on a force tick.
    void RefreshTargets(){
        var next=GameProcesses.Empty;
        try{
            var manager=PluginManager.GameManager;
            string game=ManagerName();
            if(manager!=null&&game.Length!=0){
                var candidate=new GameProcesses(manager.GetProcesseNames(),manager,game);
                if(ReferenceEquals(manager,PluginManager.GameManager)&&game==ManagerName())next=candidate;
            }
        }catch{next=GameProcesses.Empty;}
        if(!next.Same(keyTargets)){
            keyTargets=next;
            DriverEvents.Record("keyboard targets • "+next.Game+" • "+next.Summary);
        }
    }
    GameProcesses CurrentTargets(){
        var snapshot=keyTargets;
        try{
            if(snapshot.Known&&ReferenceEquals(snapshot.Manager,PluginManager.GameManager)
                &&snapshot.Game==PluginManager.GameName)return snapshot;
        }catch{}
        return GameProcesses.Empty;
    }
    // Visibility is machine-wide. Check the full catalogue even if a different
    // game is selected. The catalogue never authorises keyboard output.
    GameProcesses VisibilityTargets(){
        var manager=PluginManager.GameManager;
        var games=SimHub.Plugins.Configuration.Games;
        return GameProcesses.Catalogue(manager?.GetProcesseNames(),
            games?.Select(g=>(System.Collections.Generic.IEnumerable<string>)g.ProcessNames));
    }
    static bool AnyGameProcess(GameProcesses targets){
        var list=Process.GetProcesses();
        try{
            foreach(var p in list){
                try{if(targets.Match(p.ProcessName))return true;}
                catch(InvalidOperationException){if(!p.HasExited)return true;}
            }
            return false;
        }finally{foreach(var p in list)p.Dispose();}
    }
 }
}
