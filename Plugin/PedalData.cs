// GPL-3.0. Global hardware assignments, independent of profiles and the game frame.
using MozaPlugin.Devices.Ab9Flight;
using System;
using System.IO;
using System.Text;
namespace ShiftLab {
 internal sealed class PedalConfig {
    internal bool axes;
    internal string clutch="", throttle="";
    internal int clutchMotion, throttleMotion;
    static string Key(string s)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(s??""));
    static string Name(string s)=>Encoding.UTF8.GetString(Convert.FromBase64String(s));
    internal static PedalConfig Load(string path){
        if(!File.Exists(path))return new PedalConfig();
        var a=File.ReadAllLines(path);
        if(a.Length!=5||(a[0]!="axes"&&a[0]!="game"))throw new InvalidDataException("Unknown pedal configuration");
        return new PedalConfig{axes=a[0]=="axes",clutch=Name(a[1]),clutchMotion=int.Parse(a[2]),throttle=Name(a[3]),throttleMotion=int.Parse(a[4])};
    }
    internal void Save(string path){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+"."+Guid.NewGuid().ToString("N");
        try{
            File.WriteAllLines(tmp,new[]{axes?"axes":"game",Key(clutch),clutchMotion.ToString(),Key(throttle),throttleMotion.ToString()});
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
 }
 internal readonly struct PedalValues {
    internal readonly double clutch,throttle;
    internal PedalValues(double c,double t){clutch=c;throttle=t;}
    internal static double Percent(double? v)=>v>=0&&v<=1?v.Value*100:double.NaN;
    internal static string Display(double v)=>v>=0&&v<=100?$"{v:0}%":"—";
    internal static PedalValues Missing=>new PedalValues(double.NaN,double.NaN);
    internal bool HasClutch=>clutch>=0&&clutch<=100;
    internal int Load=>throttle>=0&&throttle<=100?(int)Math.Round(throttle):0;
    internal int Bite(int threshold)=>BonusTelemetryVibration.Pedal(clutch,threshold,HasClutch);
 }
 // A null snapshot selects the game. Missing axes never fall through to telemetry.
 internal sealed class AxisSnapshot {
    readonly PedalValues values;
    readonly long time;
    internal AxisSnapshot(long ticks,PedalValues data){time=ticks;values=data;}
    internal static AxisSnapshot Empty=>new AxisSnapshot(0,PedalValues.Missing);
    internal static PedalValues Select(AxisSnapshot axes,Frame game,long now){
        if(axes!=null)return now>=axes.time&&now-axes.time<=TimeSpan.TicksPerMillisecond*500?axes.values:PedalValues.Missing;
        return game!=null&&game.Fresh(now)?new PedalValues(game.clutch,game.throttle):PedalValues.Missing;
    }
 }
}
