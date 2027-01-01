using System;
using System.Diagnostics;
using System.Linq;
namespace ShiftLab {
 public sealed partial class PluginSession {
    volatile GameProcesses gameTargets=GameProcesses.Empty;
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
        if(!next.Same(gameTargets))gameTargets=next;
    }
    GameProcesses CurrentTargets(){
        var snapshot=gameTargets;
        try{
            if(snapshot.Known&&ReferenceEquals(snapshot.Manager,PluginManager.GameManager)
                &&snapshot.Game==PluginManager.GameName)return snapshot;
        }catch{}
        return GameProcesses.Empty;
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
