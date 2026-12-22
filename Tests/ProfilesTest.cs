using System;
using System.IO;
using System.Linq;
using ShiftLab;
internal static class ProfilesTest {
    internal static void Run(Action<bool,string> test){
        var temp=Directory.CreateTempSubdirectory();
        try{
            string path=Path.Combine(temp.FullName,"settings.txt");
            var prefs=new Preferences(path);
            var profiles=prefs.Cars;
            var initial=Profiles.Snapshot(prefs);
            test(initial.Count==42&&initial["gain"]==5&&initial["seqGain"]==5&&
                initial["grindRpm"]==1800&&initial["bite"]==70&&initial["rpm"]==50&&initial["hz"]==150&&
                initial["push"]==1&&initial["layout"]==Layout.SixR&&initial["seqThrow"]==86&&initial["seqDetent"]==0,
                "clean installation and preset defaults");
            Profiles.Validate(initial);
            var prior=Profiles.Snapshot();
            prior["seqDetent"]=41;
            profiles.Save("Previous",prior,false);
            test(profiles.Load("Previous")["seqDetent"]==41,"existing sequential detent strength survives 0.85 defaults");
            profiles.Delete("Previous");
            bool geometry=true;
            for(int travel=20;travel<=100;travel++)for(int size=5;size<=40;size++)for(int reset=10;reset<=85;reset++){
                int threshold=32767*travel*(100-size)/10000;
                int rearm=threshold*reset/100;
                double shiftY=DesignerGeometry.Shift(travel,size);
                double resetY=DesignerGeometry.Reset(travel,size,reset);
                geometry &= resetY>0&&resetY<shiftY&&shiftY<DesignerGeometry.Stroke(travel)
                    &&Math.Abs(shiftY-threshold*164.0/32767)<.006
                    &&Math.Abs(resetY-rearm*164.0/32767)<.011;
            }
            test(geometry,"sequential handle positions match native shift and rearm distances across all slider combinations");
            bool centres=true;
            for(int width=60;width<=100;width++)for(int pos=0;pos<=100;pos++){
                double centre=DesignerGeometry.Centre(width,pos);
                double half=326*width/200.0;
                centres &= centre-half>=133.9999&&centre+half<=460.0001
                    &&Math.Abs(centre+DesignerGeometry.Centre(width,100-pos)-594)<.0001;
                if(width==100)centres &= centre==297;
            }
            test(centres,"position tracks the whole pattern and stays centred at full width");
            test(initial["channel"]==38&&initial["zone"]==39&&initial["size"]==35&&initial["centre"]==30&&
                initial["longitudinal"]==15&&initial["detent"]==75&&initial["resistance"]==15&&
                initial["friction"]==0&&initial["damper"]==25&&initial["retention"]==40&&initial["load"]==30,
                "Nordschleife defaults");
            test(profiles.Names().SequenceEqual(new[]{"Default"}),"clean profile directory");
            foreach(int savedRpm in new[]{1500,1550,1800,12000}){
                var copy=Profiles.Snapshot();copy["grindRpm"]=savedRpm;
                profiles.Save("Frequency",copy,false);
                test(profiles.Load("Frequency")["grindRpm"]==savedRpm,"frequency profile round-trip "+savedRpm);
                profiles.Delete("Frequency");
            }
            test(initial["reverseLock"]==1&&initial["reverseSpeed"]==16&&Layout.All[Layout.SixR].Name=="6+R","6+R defaults");
            bool Lock(double speed,bool prior=false,bool fresh=true)=>Layout.ReverseRequest(13,true,prior,speed,fresh,16);
            test(!Lock(15.99)&&Lock(16)&&Lock(12,true)&&!Lock(11.99,true),"reverse threshold and release hysteresis");
            test(Lock(0,true,false)&&Lock(double.NaN,true)&&!Lock(120,false,false)&&Lock(-30),"stale speed holds state and signed speed supported");
            test(!Layout.ReverseRequest(13,false,true,120,true,16)&&!Layout.ReverseRequest(0,true,true,120,true,16),"reverse lock opt out and 5+R/6 isolation");
            foreach(int retired in new[]{4,5,6,7,8,9,10,11,15}){
                var retiredProfile=Profiles.Snapshot();retiredProfile["layout"]=retired;
                bool rejected=false;
                try{Profiles.Validate(retiredProfile);}catch(InvalidDataException){rejected=true;}
                test(rejected,"discontinued profile rejected "+retired);
            }
            foreach(var layout in Layout.Menu){
                int id=Array.IndexOf(Layout.All,layout);
                var profile=Profiles.Snapshot(prefs);profile["layout"]=id;
                string name="Pattern "+id;
                profiles.Save(name,profile,false);
                int savedLayout=profiles.Load(name)["layout"];
                test(savedLayout==id&&Layout.All[savedLayout].Name==layout.Name,"savedLayout pattern "+id);
                profiles.Delete(name);
            }
            var values=Profiles.Fields.ToDictionary(p=>p.Key,p=>p.Value.Initial==p.Value.Min?p.Value.Max:p.Value.Min);
            values["grind"]=2;values["rpm"]=3;values["retention"]=4;values["seqDown"]=21;values["seqUp"]=9;values["layout"]=Layout.Seq;
            profiles.Save("Car – 6+R",values,false);
            var loaded=profiles.Load("Car – 6+R");
            prefs.Set("diagnosticsOpen",1);prefs.Set("pollMs",7);prefs.Set("keys",0);prefs.Set("properties",1);prefs.Set("invert",1);prefs.Set("monitorY",-100);
            prefs.Apply(loaded);prefs.Finish();
            prefs=new Preferences(path);
            foreach(var p in Profiles.Snapshot(prefs))test(p.Value==values[p.Key],"manual profile and settings restart "+p.Key);
            test(prefs.PollMs()==7&&prefs.Flag("diagnosticsOpen")&&!prefs.Flag("keys",true)&&!prefs.Flag("properties")&&!prefs.Flag("invert")&&prefs.Get("monitorY",0,-1000,1000)==-100,"global controls survive profile load");
            prefs.Set("seqGain",23);
            test(profiles.Load("Car – 6+R")["seqGain"]!=23,"edits do not overwrite a saved profile");
            profiles.Save("Car – 6+R",Profiles.Snapshot(prefs),true);
            test(profiles.Load("Car – 6+R")["seqGain"]==23,"explicit overwrite");
            bool Rejected(Action action){
                try{action();return false;}catch(Exception e)when(e is IOException||e is InvalidDataException||e is ArgumentException){return true;}
            }
            test(Rejected(()=>profiles.Save("Default",initial,true))&&Rejected(()=>profiles.Delete("Default")),"default immutable");
            test(Rejected(()=>profiles.Save("../bad",initial,false))&&Rejected(()=>profiles.Save("CAR – 6+R",initial,false)),"invalid and duplicate names rejected");
            loaded["gain"]=101;
            test(Rejected(()=>prefs.Apply(loaded))&&Profiles.Snapshot(prefs)["seqGain"]==23,"no partial application of bad settings");
            loaded["gain"]=3;loaded["seqUp"]=loaded["seqDown"];
            test(Rejected(()=>profiles.Save("Bad",loaded,false)),"duplicate sequential bindings rejected");
            var file=Directory.GetFiles(Path.Combine(temp.FullName,"Profiles")).Single();
            var v6=File.ReadAllLines(file);
            test(v6[0]=="ShiftLab profile 7"&&v6.Length==43&&profiles.Load("Car – 6+R")["vibration"]==0,"muted vibration persists with saved strength");
            foreach(int oldStrength in new[]{1,5,10,20,100}){
                int expected=Math.Min(oldStrength,10)*10;
                var oldSettings=Path.Combine(temp.FullName,"old.txt");
                File.WriteAllText(oldSettings,"rpm="+oldStrength);
                var first=new Preferences(oldSettings);first.Finish();
                var second=new Preferences(oldSettings);
                test(Profiles.Snapshot(second)["rpm"]==expected,"migrate settings once "+oldStrength);
                second.Finish();
                File.WriteAllLines(file,v6.Select(x=>x.StartsWith("rpm=")?"rpm="+oldStrength:x).Skip(1).Prepend("ShiftLab profile 6"));
                var migratedVibration=profiles.Load("Car – 6+R");
                test(migratedVibration["rpm"]==expected&&migratedVibration["vibration"]==0,"migrate muted v6 profile "+oldStrength);
            }
            var v4=v6.Where(x=>!x.StartsWith("vibration=")).ToArray();v4[0]="ShiftLab profile 4";
            File.WriteAllLines(file,v4.Select(x=>x.StartsWith("rpm=")?"rpm=0":x.StartsWith("grind=")?"grind=0":x.StartsWith("retention=")?"retention=0":x.StartsWith("push=")?"push=1":x.StartsWith("torque=")?"torque=1":x));
            var muted=profiles.Load("Car – 6+R");
            test(muted["vibration"]+muted["push"]+muted["torque"]==0&&muted["rpm"]>0&&muted["grind"]>0&&muted["retention"]>0,"legacy zeros stay disabled");
            test(v4[0]=="ShiftLab profile 4"&&v4.Length==42,"legacy 41-field profile");
            foreach(int choice in new[]{0,1,2,3,4}){
                var v5=v4.Concat(new[]{"sound="+choice,"volume=100"}).ToArray();
                v5[0]="ShiftLab profile 5";File.WriteAllLines(file,v5);
                var imported=profiles.Load("Car – 6+R");
                test(imported.Count==42&&imported["vibration"]==1&&imported.Where(p=>p.Key!="vibration").All(pair=>pair.Key=="rpm"?pair.Value==30:v4.Contains(pair.Key+"="+pair.Value)),"format 5 preserves every active setting "+choice);
            }
            File.WriteAllLines(file,v4);
            test(profiles.Load("Car – 6+R")["seqGain"]==23,"0.33 profile retained");
            var v3=v4.Concat(new[]{"invert=1"}).ToArray();
            v3[0]="ShiftLab profile 3";File.WriteAllLines(file,v3);
            test(!profiles.Load("Car – 6+R").ContainsKey("invert"),"0.31 profile drops obsolete inversion");
            var v2=v3.Select(l=>l.StartsWith("shape=")?"bias=-34":l).ToArray();
            v2[0]="ShiftLab profile 2";File.WriteAllLines(file,v2);
            prefs.Set("xTrim",3);prefs.Apply(profiles.Load("Car – 6+R"));
            test(Profiles.Snapshot(prefs)["shape"]==0&&prefs.Get("xTrim",0,-15,15)==3,"legacy bias ignored, global trim preserved");
            test(Profiles.MaxChannel(100,40)==45&&Profiles.MaxChannel(65,40)==34,"channel reserves detent margin");
            var wide=Profiles.Snapshot();wide["channel"]=45;wide["zone"]=45;wide["shape"]=3;
            profiles.Save("Wide",wide,false);
            var saved=profiles.Load("Wide");
            test(saved["zone"]==45&&saved["shape"]==3&&initial["shape"]==3,"Angled Wide and 45 percent grind round trip, Angled Wide default");
            profiles.Delete("Wide");
            wide["zone"]=46;test(Rejected(()=>Profiles.Validate(wide)),"grind above 45 rejected");wide["zone"]=45;
            wide["shape"]=4;test(Rejected(()=>Profiles.Validate(wide)),"unknown gate shape rejected");wide["shape"]=3;
            wide["depth"]=65;wide["size"]=40;
            test(Rejected(()=>Profiles.Validate(wide)),"oversized neutral rejected");
            var old=v2.Where(x=>!x.StartsWith("reverse")).ToArray();
            old[0]="ShiftLab profile 1";File.WriteAllLines(file,old);
            var legacy=profiles.Load("Car – 6+R");
            test(legacy["seqGain"]==23&&legacy["reverseLock"]==1&&legacy["reverseSpeed"]==16,"0.20 profiles migrate");
            File.WriteAllText(file,"ShiftLab profile 1\ngain=90");
            test(Rejected(()=>profiles.Load("Car – 6+R")),"truncated file rejected");
            profiles.Delete("Car – 6+R");
            test(profiles.Names().Length==1&&Profiles.Snapshot(prefs)["seqGain"]==23,"delete preserves working settings");
            prefs.Apply(profiles.Load("Default"));prefs.Finish();
            test(Profiles.Snapshot(new Preferences(path)).All(p=>initial[p.Key]==p.Value),"built-in default restores all tuning");
            File.WriteAllText(path,"pollChoice=1\nsound=4\nvolume=100\nremote=0\ngain=44\nbreakaway=15\nmarkers=1\nunknown=5");
            var migrated=new Preferences(path);migrated.Finish();
            test(migrated.PollMs()==2&&File.ReadAllLines(path).SequenceEqual(new[]{"gain=44","pollMs=2","unknown=5"}),"obsolete keys retired without discarding unrelated settings");
            for(int n=0;n<16;n++)test(Profiles.CanLoad((n&1)>0,(n&2)>0,(n&4)>0,(n&8)>0)==(n==0),"load interlock "+n);
        }finally{temp.Delete(true);}
    }
}
