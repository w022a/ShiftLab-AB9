using System;
using System.Runtime.InteropServices;
using SimHub.Plugins;
using GameReaderCommon;
namespace ShiftLab {
 [StructLayout(LayoutKind.Sequential)]
 internal struct Options {public int mode,gain,width,depth,position,centre,resistance,detent,zone,grind,rpm,size,bias,damper,inertia,friction,grindRpm,assist,longitudinal,channel,retention,load,layout,reset,shape,gateWidth,manualChannel;}
 [StructLayout(LayoutKind.Sequential)]
 internal struct Sample {public int x,y,gear,grind,flags,updates,playing,total,phase,gain,buzz,rumble,wall,mask,unavailable,setupMs,peakMs,lockPercent,neutral,ready,limit,exitTenths,exitCap,pollRate,writeRate,startRate,skipRate,callUs,callKind,missing,statusError,refreshes,checkRate,explicitPoll,geometryPending,sourceSlot,crossPercent;}
 internal class Frame {
    public int gear=99,maxGear;
    internal int Limit(long now)=>Fresh(now)&&gear>=-1&&gear<=20?(gear==-1?-1:maxGear>0&&gear==maxGear?1:0):0;
    public long time; public double speed,clutch,rpm,max,throttle;
    public string reason,source;
    public bool Fresh(long now)=>reason==null && now>=time && now-time<=5000000;
 }
 internal static class Feed {
    static double Property(PluginManager pm,string key){
        try{object value=pm.GetPropertyValue("DataCorePlugin.GameData."+key);
            return value==null?double.NaN:Convert.ToDouble(value,System.Globalization.CultureInfo.InvariantCulture);}
        catch{return double.NaN;}
    }
    internal static Frame Get(PluginManager pluginManager,ref GameData data,long t,bool gamePedals=true){
        try{
            var d=data.NewData;
            bool fallback=false;
            double Read(string key,double value,double max=double.MaxValue){
                if(value>=0&&value<=max)return value;
                fallback=true;
                var alt=Property(pluginManager,key);
                return alt>=0&&alt<=max?alt:double.NaN;
            }
            string reason=!data.GameRunning?"No game":data.GamePaused?"Paused":data.GameInMenu?"Menu":
                 data.GameReplay?"Replay":d?.Spectating==true?"Spectating":d==null?"No game frame":null;
            var f=new Frame{time=t,reason=reason,
                speed=Read("SpeedKmh",d==null?double.NaN:d.SpeedKmh,999.999),
                rpm=Read("Rpms",d==null?double.NaN:d.Rpms),
                max=Read("MaxRpm",d==null||d.MaxRpm<=100?double.NaN:d.MaxRpm),
                clutch=gamePedals?Read("Clutch",d==null?double.NaN:d.Clutch,100):double.NaN,
                throttle=gamePedals?Read("Throttle",d==null?double.NaN:d.Throttle,100):double.NaN};
            f.source=fallback?"SimHub frame + DataCore fallback":"SimHub frame";
            string gear=d?.Gear;
            if(gear=="R"||gear=="-1")f.gear=-1;
            else if(gear=="N")f.gear=0;
            else if(int.TryParse(gear,out int g)&&g>=0&&g<=20)f.gear=g;
            if(f.gear>0&&f.gear<=20){
                double max=d?.CarSettings_MaxGears??0;
                if(!(max>=1&&max<=20))max=Property(pluginManager,"CarSettings_MaxGears");
                if(!(max>=1&&max<=20))max=Property(pluginManager,"CarSettings.MaxGears");
                if(max>=1&&max<=20&&max==Math.Truncate(max))f.maxGear=(int)max;
            }
            return f;
        }catch(Exception ex){return new Frame{time=t,source=ex.Message,reason="Telemetry error"};}
    }
 }
}
