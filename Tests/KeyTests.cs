using System;
using System.IO;
using ShiftLab;
using MozaPlugin.Devices.Ab9Flight;
using MozaPlugin.Devices.StalksTruckSim;
using Mode=ShiftLab.KeySession.State;
static class KeyTests {
    internal static void Run(Action<bool,string> check){
        Host.CheckTargets(check);
        var folder=Directory.CreateTempSubdirectory();
        try{
            string file=Path.Combine(folder.FullName,"prefs");
            var p=new Preferences(file);
            var m=KeyMap.Load(p);
            check(m[0]=="9"&&m[11]=="0"&&m[8]==""&&m.Codes[9]==219&&m.Codes[10]==221,"new default gear and sequential bindings");
            m.Codes[9]=49;m.Codes[10]=50;check(KeyMap.Error(m.Codes)==""&&m[9]==m[1]&&m[10]==m[2],"cross-mode overlap accepted");
            var duplicate=new KeyMap();duplicate.Codes[10]=duplicate.Codes[9];
            check(KeyMap.Error(duplicate.Codes)!="","duplicate sequential pair refused");
            var old=new[]{56,49,50,51,52,53,54,55,57,90,65};
            for(int i=0;i<old.Length;i++)p.Set("binding"+i,old[i]);
            check(KeyMap.Load(p)[11]=="","legacy map keeps neutral silent");
            check(KeyMap.Load(p)[0]=="8"&&KeyMap.Load(p)[8]=="","explicit prior mappings retained");
            p.Finish();File.Delete(file);p=new Preferences(file);
            p.Set("seqDown",21);p.Set("seqUp",9);
            check(KeyMap.Load(p)[9]=="V"&&KeyMap.Load(p)[10]=="J","migrate sequential pair");
            m.Codes[1]=m.Codes[2];check(KeyMap.Error(m.Codes)!="","reject duplicate keys");
            m.Codes[1]=27;check(KeyMap.Error(m.Codes)!="","reject Escape");
            m.Codes[1]=112;m.Codes[2]=96;m.Codes[10]=75;
            p.SaveBindings(m.Codes);
            p.Apply(Profiles.Snapshot());p.Finish();
            p=new Preferences(file);m=KeyMap.Load(p);
            check(m[1]=="F1"&&m[2]=="Num 0"&&m[10]=="K","saved across profile switch and restart");
            for(int i=0;i<256;i++)if(KeyMap.Valid(i)&&KeyMap.Code(KeyMap.Name(i))!=i)throw new Exception("key mismatch");
            check(true,"all supported key names round-trip");
            foreach(int n in new[]{8,9,13,32,33,34,35,36,37,38,39,40,45,46,106,107,109,110,111,186,187,188,189,190,191,192,219,220,221,222,223,226})
                check(KeyMap.Valid(n)&&KeyMap.Code(KeyMap.Name(n))==n,"additional binding "+n);
            check(KeyMap.Extended(37)&&KeyMap.Extended(111)&&KeyMap.Extended(46)&&!KeyMap.Extended(107)&&!KeyMap.Extended(187),"navigation and keypad extended flags");
            foreach(int n in new[]{16,17,18,27,91,92,255})check(!KeyMap.Valid(n),"reserved key "+n);
            m.Codes[1]=189;m.Codes[2]=187;m.Codes[9]=189;m.Codes[10]=107;m.Codes[11]=226;
            p.SaveBindings(m.Codes);p.Finish();p=new Preferences(file);m=KeyMap.Load(p);
            check(m.Codes[1]==189&&m.Codes[2]==187&&m.Codes[9]==189&&m.Codes[10]==107&&m.Codes[11]==226,"OEM, mode overlap and numpad plus persist");
            m.Codes[11]=m.Codes[0]=0;p.SaveBindings(m.Codes);p.Finish();
            p=new Preferences(file);
            check(KeyMap.Load(p)[11]==""&&KeyMap.Load(p)[0]=="","cleared keys survive restart");
            p.SaveBindings(KeyMap.Defaults);check(KeyMap.Load(p)[0]=="9"&&KeyMap.Load(p).Codes[9]==219,"restore new defaults");p.Finish();
        }finally{folder.Delete(true);}
        foreach(bool seqMode in new[]{false,true}){
            var keys=new KeyboardSender();
            var live=new BonusGearKeyboardRouter(new BonusAzomKeySink(keys,seqMode?Layout.Seq:Layout.SixR));
            var session=new KeySession(live);
            int index=seqMode?10:3;
            live.Map.Codes[index]=65;
            void Move(int g)=>session.Update(7,Mode.Drive,500,seqMode,g,g==0,0,true,false,false,true);
            Move(0);Move(seqMode?1:3);
            var nextMap=new KeyMap(live.Map.Codes);nextMap.Codes[index]=66;
            session.ApplyBindings(nextMap);Move(seqMode?1:3);
            check(keys.Events=="A+A-","live edit releases old mapping without replay, sequential="+seqMode);
            Move(0);Move(seqMode?1:3);
            check(keys.Events=="A+A-B+","next shift sends new mapping, sequential="+seqMode);
        }
        var output=new KeyboardSender();
        var router=new BonusGearKeyboardRouter(new BonusAzomKeySink(output,0));
        router.Map.Codes[3]=114;
        var route=new KeySession(router);
        void Step(long t,int g,Mode mode=Mode.Drive,uint pid=7,bool valid=true,double speed=88){
            route.Update(pid,mode,t,false,g,g==0,speed,valid,false,false,true);
        }
        Step(0,0,pid:0);Step(1,3,pid:0);Step(2,3);check(output.Events=="","background shifts never replay");
        Step(3,0);Step(4,3);Step(5,3,valid:false);
        check(output.Events=="F3+","no telemetry needed and no repeats on lost speed");
        Step(6,3,Mode.Paused);Step(10,3);Step(159,3);
        check(output.Events=="F3+F3-","pause releases and waits");
        Step(160,3);Step(999,3);
        check(output.Events=="F3+F3-F3+","one resume at 150ms");
        Step(1000,3,pid:0);Step(1100,3);Step(1250,3);
        check(output.Events.EndsWith("F3-F3+"),"focus restored in original game");
        Step(1300,3,Mode.Paused);Step(1400,0,Mode.Paused);Step(1500,3);Step(1800,3);
        check(router.Presses==3,"movement through neutral cancels pending key");
        Step(2000,0);Step(2001,-1);Step(2010,-1,Mode.Menu);Step(2100,-1,valid:false);Step(2250,-1,speed:0);
        check(output.Events.EndsWith("6+6-6+"),"sixth retained through menu without reinterpretation");
        Step(2300,-1,pid:0);Step(2310,-1,pid:9);Step(2600,-1,pid:9);
        check(output.Events.EndsWith("6-"),"different game process cannot inherit key");
        Step(2700,0,Mode.Menu,9,false);Step(2701,4,Mode.Menu,9,false);
        check(output.Events.EndsWith("4+"),"intentional controls-menu shift without speed");
        Step(2702,0,Mode.Menu,9,false);Step(2703,-1,Mode.Menu,9,false);
        check(output.Events.EndsWith("4-"),"no ambiguous reverse binding without speed");
        for(int delay=1;delay<=10;delay++){
            for(int dwell=0;dwell<=230;dwell++){
                output=new KeyboardSender();
                router=new BonusGearKeyboardRouter(new BonusAzomKeySink(output,0));
                route=new KeySession(router);
                Step(0,0);Step(500,0);Step(510,4);
                for(int t=0;t<dwell;t+=delay)Step(520+t,0);
                Step(520+dwell,3);Step(900,3);
                bool sent=((50+delay-1)/delay)*delay<dwell;
                if(output.Events!=(dwell==0?"4+":sent?"4+4-0+0-3+":"4+4-3+"))
                    throw new Exception("crossing "+delay+" / "+dwell+" "+output.Events);
            }
            check(true,"4 to 3 timing and release order, 231 dwell times at "+delay+" ms");
        }
        output=new KeyboardSender();
        router=new BonusGearKeyboardRouter(new BonusAzomKeySink(output,0));
        route=new KeySession(router);
        void Outside(long t)=>route.Update(7,Mode.Drive,t,false,0,false,0,true,false,false,true);
        Step(0,0);Step(1,2);Outside(2);Outside(500);Step(501,0);Outside(550);
        Step(660,0);Step(709,0);
        check(output.Events=="2+2-","slot exit releases immediately, channel departure resets dwell");
        Step(710,0);Step(779,0);
        check(output.Events=="2+2-0+","one neutral pulse after 50 ms");
        Step(780,0);Step(2000,0);Outside(2100);Step(2200,0);Step(2600,0);
        check(output.Events=="2+2-0+0-","70 ms release, no repeat on neutral jitter");
        foreach(var state in new[]{Mode.Menu,Mode.Paused,Mode.Away}){
            Step(0,0);Step(1,1);Step(2,0);Step(145,0,state);Step(400,0);Step(850,0);
            check(output.Events.EndsWith("1+1-")&&output.Events.Split('0').Length==3,"cancel pending neutral on "+state);
        }
        Step(900,2);Step(901,0);Step(1100,0,pid:8);Step(1300,0,pid:8);
        check(output.Events.EndsWith("2+2-"),"no pending neutral to different game");
        Step(1400,0);Step(1410,1);Step(1420,0);
        route.Update(7,Mode.Drive,1600,false,0,true,0,true,true,true,true);
        Step(1900,0);check(output.Events.EndsWith("1+1-"),"no delayed neutral after driver flush");
        Step(2000,5);Step(2010,0);Step(2160,0);router.Disable();
        check(output.Events.EndsWith("5+5-0+0-"),"stop releases active neutral");
        router.Enable();router.Map.Codes[11]=0;router.Map.Codes[2]=0;
        Step(2200,0);Step(2210,4);Step(2220,0);Step(2600,0);Step(2700,2);
        check(output.Events.EndsWith("4+4-"),"cleared neutral and second emit nothing");
        router.Map.Codes[11]=49;
        check(KeyMap.Error(router.Map.Codes)!="","neutral conflicts with first");
        router.Map.Codes[11]=0;
        check(KeyMap.Error(router.Map.Codes)=="","multiple cleared assignments allowed");
        output=new KeyboardSender();
        router=new BonusGearKeyboardRouter(new BonusAzomKeySink(output,0));
        route=new KeySession(router);
        Step(0,0);Step(5,4);Step(50,0);Step(100,0);Step(125,3);
        Step(180,0);Step(230,0);Step(250,2);
        check(output.Events=="4+4-0+0-3+3-0+0-2+","75 and 70 ms crossings interrupt neutral before each new gear");
        foreach(bool cleared in new[]{false,true}){
            output=new KeyboardSender();
            router=new BonusGearKeyboardRouter(new BonusAzomKeySink(output,0));
            if(cleared)router.Map.Codes[KeyMap.Neutral]=0;
            route=new KeySession(router);
            Step(0,0);Step(5,4);Step(50,0);Step(99,0);Step(100,3);
            Step(180,0);Step(225,0);Step(229,2);
            check(output.Events=="4+4-3+3-2+","4 to 3 to 2 without intermediate neutral, cleared="+cleared);
            Step(300,0);Step(350,0);Step(355,1);
            check(output.Events.EndsWith(cleared?"2-1+":"2-0+0-1+"),"next gear wins during pulse, cleared="+cleared);
            Step(400,0);Step(450,0);Step(520,0);Step(900,0);Step(905,2);
            check(output.Events.EndsWith(cleared?"1-2+":"1-0+0-2+"),"deliberate neutral then second, cleared="+cleared);
        }
        output=new KeyboardSender();
        router=new BonusGearKeyboardRouter(new BonusAzomKeySink(output,Layout.Seq));
        route=new KeySession(router);
        void Seq(long t,int g,Mode mode)=>route.Update(7,mode,t,true,g,g==0,0,false,false,false,true);
        Seq(0,0,Mode.Drive);Seq(1,1,Mode.Drive);Seq(2,1,Mode.Paused);
        Seq(50,1,Mode.Drive);Seq(500,1,Mode.Drive);
        check(router.Presses==1,"no sequential replay on resume");
        Seq(501,0,Mode.Drive);Seq(502,-1,Mode.Drive);
        check(router.Presses==2&&output.Events.EndsWith("OEM 4+"),"fresh sequential input accepted");
        Seq(550,0,Mode.Drive);Seq(900,0,Mode.Drive);
        router.Map.Codes[10]=0;Seq(930,1,Mode.Drive);
        check(router.Presses==2,"sequential centre and cleared upshift send nothing");
    }
}
