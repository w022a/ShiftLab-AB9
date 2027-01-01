using System;
namespace ShiftLab {
 using SimHub.Plugins;
 public sealed partial class PluginSession {
    internal static void CheckTargets(Action<bool,string> test){
        var host=new PluginSession();
        var manager=host.PluginManager;
        manager.GameProcessDetected=false;
        manager.names=new[]{@"C:\Custom Sim\Drive.X.exe","RaceBeta","  OTHER.EXE ",null,"","sim*"};
        host.RefreshTargets();
        var active=host.CurrentTargets();
        test(active.Match("drive.x")&&active.Match("RACEBETA.exe")&&active.Match("other"),"arbitrary SimHub executable aliases without a live game frame");
        test(!active.Match("Drive")&&!active.Match("Drive.X-demo")&&!active.Match("simulator")&&!active.Match(null),"no fuzzy, partial, wildcard or blank matches");
        host.RefreshTargets();test(ReferenceEquals(active,host.CurrentTargets()),"unchanged selection reuses cached targets");
        manager.GameName="Custom Sim";
        test(!host.CurrentTargets().Known,"selection change invalidates the cached list immediately");
        manager.names=new[]{"ThirdGame.exe"};host.RefreshTargets();
        test(host.CurrentTargets().Match("thirdgame")&&!host.CurrentTargets().Match("Drive.X"),"game change refreshes targets");
        manager.names=new[]{"Updated"};host.RefreshTargets();
        test(host.CurrentTargets().Match("updated")&&!host.CurrentTargets().Match("thirdgame"),"manager alias change without plugin restart");
        manager.names=null;host.RefreshTargets();
        test(!host.CurrentTargets().Known,"absent process names prevent confirming game exit");
        manager.names=new[]{"Live"};host.RefreshTargets();manager.broken=true;host.RefreshTargets();
        test(!host.CurrentTargets().Known,"manager error invalidates stale process names");
    }
 }
}
