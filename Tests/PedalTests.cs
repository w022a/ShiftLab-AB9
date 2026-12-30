using System;
using System.IO;
using ShiftLab;
static class PedalTests {
    public static void Run(Action<bool,string> test){
        var dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        string path=Path.Combine(dir,"pedals-v1.txt");
        try{
            test(!PedalConfig.Load(path).axes,"pedals default to game");
            var cfg=new PedalConfig{axes=true,clutch="USB A • Slider 0",clutchMotion=2,throttle="USB B, X",throttleMotion=1};
            cfg.Save(path);var copy=PedalConfig.Load(path);
            test(copy.axes&&copy.clutch==cfg.clutch&&copy.throttle==cfg.throttle&&copy.clutchMotion==2&&copy.throttleMotion==1,"axis names and directions reload");
            copy.axes=false;copy.Save(path);copy=PedalConfig.Load(path);
            test(!copy.axes&&copy.clutch==cfg.clutch&&copy.throttle==cfg.throttle,"game selection retains both assignments");
            copy.axes=true;copy.throttle=null;copy.Save(path);copy=PedalConfig.Load(path);
            test(copy.axes&&copy.throttle==""&&copy.clutch==cfg.clutch,"optional throttle cleared separately");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        long now=20000000;
        var frame=new Frame{time=now,clutch=70,throttle=94,speed=50,rpm=3500};
        var axes=new AxisSnapshot(now,new PedalValues(PedalValues.Percent(.35),PedalValues.Percent(.45)));
        var value=AxisSnapshot.Select(null,frame,now);
        test(value.Bite(70)==100&&value.Load==94,"game defaults preserve live pedals");
        value=AxisSnapshot.Select(axes,frame,now);
        test(value.Bite(70)==50&&value.Load==45&&frame.rpm==3500&&frame.speed==50,"axes win in game without altering frame");
        frame.reason="No game";
        value=AxisSnapshot.Select(null,frame,now);
        test(!value.HasClutch&&value.Bite(70)==100&&value.Load==0,"game selection suppresses unavailable inputs");
        value=AxisSnapshot.Select(axes,null,now);
        test(value.Bite(70)==50&&value.Load==45,"controller pedals work without a frame");
        frame.reason=null;
        value=AxisSnapshot.Select(new AxisSnapshot(now,new PedalValues(double.NaN,80)),frame,now);
        test(!value.HasClutch&&value.Bite(70)==100&&value.Load==80,"missing clutch cannot substitute live telemetry");
        value=AxisSnapshot.Select(new AxisSnapshot(now,new PedalValues(0,double.NaN)),frame,now);
        test(value.HasClutch&&value.Bite(70)==0&&value.Load==0,"missing throttle leaves clutch active");
        test(!AxisSnapshot.Select(axes,frame,now+5000001).HasClutch&&!AxisSnapshot.Select(axes,frame,now-1).HasClutch,"stale and future axis readings unavailable");
        test(!AxisSnapshot.Select(AxisSnapshot.Empty,frame,now).HasClutch,"no silent fallback before first sample");
        test(double.IsNaN(PedalValues.Percent(null))&&double.IsNaN(PedalValues.Percent(-1))&&double.IsNaN(PedalValues.Percent(1.1))&&PedalValues.Display(double.NaN)=="—","invalid readings show a dash");
        test(PedalValues.Percent(0)==0&&PedalValues.Percent(1)==100,"controller endpoints");
    }
}
