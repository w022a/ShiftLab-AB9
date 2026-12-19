using System;
namespace SimHub.Plugins {
 internal static class Configuration {
    internal sealed class Entry {internal string[] ProcessNames;}
    internal static Entry[] Games;
 }
}
namespace ShiftLab {
 using SimHub.Plugins;
 public sealed partial class Host {
    internal static void CheckTargets(Action<bool,string> test){
        var host=new Host();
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
        Configuration.Games=new[]{new Configuration.Entry{ProcessNames=new[]{"OtherSim.exe"}},new Configuration.Entry()};
        var all=host.VisibilityTargets();
        test(all.Match("updated")&&all.Match("OtherSim")&&!host.CurrentTargets().Match("OtherSim"),"visibility covers inactive titles without granting them keyboard output");
        test(all.BlockVisibility(false,false,false,x=>x.Match("othersim")),"game running before telemetry blocks visibility");
        test(!all.BlockVisibility(false,false,false,x=>x.Match("unrelated")),"known idle catalogue permits other visibility checks");
        test(all.BlockVisibility(true,false,false,x=>false)&&all.BlockVisibility(false,true,false,x=>false)&&all.BlockVisibility(false,false,true,x=>false),"game and process detection independently block visibility");
        Configuration.Games=Array.Empty<Configuration.Entry>();
        test(host.VisibilityTargets().BlockVisibility(false,false,false,x=>false),"empty catalogue defers visibility writes");
        Configuration.Games=null;
        test(host.VisibilityTargets().BlockVisibility(false,false,false,x=>false),"missing catalogue defers visibility writes");
        manager.names=null;host.RefreshTargets();
        test(!host.CurrentTargets().Known,"absent process names block keys");
        manager.names=new[]{"Live"};host.RefreshTargets();manager.broken=true;host.RefreshTargets();
        test(!host.CurrentTargets().Known,"manager error clears stale permissions");
    }
 }
}
