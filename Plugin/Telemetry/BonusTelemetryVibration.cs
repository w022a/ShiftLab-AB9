// Redline frequency law from AZOM Ab9EngineVibrationWorker and EngineVibrationMath.
// DirectInput takes microseconds. No native MOZA stream is opened.
using System;
namespace MozaPlugin.Devices.Ab9Flight {
 internal struct BonusVibrationFrame {
    public int Magnitude,PeriodMicroseconds;
    public bool Enabled=>Magnitude>0;
 }
 internal static class BonusTelemetryVibration {
    internal static double Redline(double max)=>max>100 && max<100000 ? max : 8000;
    internal static BonusVibrationFrame Calculate(double rpm,double max,int strength,int hz,int influence,bool fresh){
        if(!fresh || !(rpm>100 && rpm<100000) || strength<=0 || hz<=0)
            return new BonusVibrationFrame{PeriodMicroseconds=40000};
        double fraction=Math.Min(1,rpm/Redline(max));
        double pitch=Math.Max(20,Math.Min(200,hz)*fraction);
        // 100 slider steps span 0–1000 of DirectInput’s 10000 magnitude units.
        double amplitude=1-(1-fraction)*Math.Max(0,Math.Min(100,influence))*.01;
        return new BonusVibrationFrame{Magnitude=(int)Math.Round(Math.Min(100,strength)*10*amplitude),PeriodMicroseconds=(int)Math.Round(1e6/pitch)};
    }
    internal static int Pedal(double pedal,int threshold,bool valid){
        if(!valid || !(pedal>=0&&pedal<=100) || threshold<1)return 100;
        return pedal>=threshold?100:(int)Math.Floor(100*pedal/threshold);
    }
 }
}
