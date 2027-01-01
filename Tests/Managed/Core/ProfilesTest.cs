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
            test(initial.Count==43&&initial["gateWidth"]==100&&initial["gain"]==5&&initial["seqGain"]==5&&
                initial["grindRpm"]==1800&&initial["bite"]==70&&initial["rpm"]==30&&initial["hz"]==150&&
                initial["push"]==1&&initial["layout"]==Layout.SixR&&initial["seqThrow"]==86&&initial["seqDetent"]==0,
                "clean installation and preset defaults");
            Profiles.Validate(initial);
            test(!prefs.Disabled&&!initial.ContainsKey("pluginDisabled"),"power enabled by default and excluded from profiles");
            prefs.SaveDisabled(true);prefs.Apply(initial);prefs.Finish();
            prefs=new Preferences(path);
            test(prefs.Disabled,"disabled across profile application and restart");
            prefs.SaveDisabled(false);prefs.Finish();prefs=new Preferences(path);
            test(!prefs.Disabled,"explicit re-enable persists");
            string favpath=Path.Combine(temp.FullName,"favorites.txt");
            var fp=new Preferences(favpath);
            test(Favorites.Read(fp)==((1<<Layout.SixR)|(1<<Layout.Seq))&&initial[Favorites.Key]==Favorites.Defaults,"default profile stars");
            fp.Set(Favorites.Key,0);profiles.Save("Empty",Profiles.Snapshot(fp),false);
            fp.Apply(initial);test(Favorites.Read(fp)==Favorites.Defaults,"restore default pair");
            fp.Apply(profiles.Load("Empty"));fp.Finish();profiles.Delete("Empty");
            fp=new Preferences(favpath);
            test(Favorites.Read(fp)==0,"no stars survives car profile and preferences reload");
            fp.Set(Favorites.Key,1<<Layout.LeftFour);fp.Finish();
            fp=new Preferences(favpath);
            test(Favorites.Read(fp)==(1<<Layout.LeftFour),"single favourite is preserved");fp.Finish();
            string migration=Path.Combine(temp.FullName,"migration.txt");
            File.WriteAllLines(migration,new[]{"rpmTenths=40","gateWidth=70"});
            test(Profiles.Snapshot(new Preferences(migration))["rpm"]==40,"saved 40 percent engine strength survives the 30 percent factory default");
            test(Profiles.Snapshot(new Preferences(migration))["gateWidth"]==75,"previous gate preference raised to 75 percent");
            File.WriteAllLines(migration,new[]{"rpmTenths=20","centre=35","resistance=20"});
            var previous=Profiles.Snapshot(new Preferences(migration));
            test(previous["rpm"]==20&&previous["centre"]==35&&previous["resistance"]==20,"1.22 saved tuning survives the new defaults");
            File.WriteAllLines(migration,new[]{"width=60","layout=13","channel=20","manualChannel=0"});
            var older=new Preferences(migration);
            test(Profiles.Snapshot(older)["channel"]==18,"linked 60 percent 6+R freezes at displayed 18 percent");
            older.Set("width",100);older.Set("layout",1);older.Finish();
            older=new Preferences(migration);
            test(Profiles.Snapshot(older)["channel"]==18&&Profiles.Snapshot(older)["manualChannel"]==1,
                "migrated neutral survives width and layout changes and restart");
            older.Set("channel",37);older.Finish();
            older=new Preferences(migration);
            test(Profiles.Snapshot(older)["channel"]==37,"manual neutral survives restart");
            older.Finish();
            var prior=Profiles.Snapshot();
            prior["seqDetent"]=41;
            profiles.Save("Previous",prior,false);
            test(profiles.Load("Previous")["seqDetent"]==41,"existing sequential detent strength survives 0.85 defaults");
            profiles.Delete("Previous");
            bool gates=true;
            foreach(int cols in new[]{3,4})
                for(int w=60;w<=100;w++)
                    for(int g=70;g<=120;g++){
                        double spacing=DesignerGeometry.TrackWidth*w*.01/(cols-1);
                        double expected=Math.Min(DesignerGeometry.TrackWidth*g/1000,.45*spacing);
                        gates &= Math.Abs(DesignerGeometry.HalfSlot(w,cols,g)-expected)<1e-8;
                    }
            test(gates&&DesignerGeometry.LegacyZone(65,4)==20,"gate drawing matches slot spacing cap and linked zone rounding");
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
                centres &= centre-half>=143.9999&&centre+half<=470.0001
                    &&Math.Abs(centre+DesignerGeometry.Centre(width,100-pos)-614)<.0001;
                if(width==100)centres &= centre==307;
            }
            test(centres,"position tracks the whole pattern and stays centred at full width");
            test(initial["channel"]==35&&initial["manualChannel"]==1&&initial["zone"]==45&&initial["size"]==40&&initial["centre"]==30&&
                initial["longitudinal"]==20&&initial["detent"]==50&&initial["resistance"]==25&&
                initial["friction"]==0&&initial["damper"]==30&&initial["retention"]==60&&initial["load"]==40,
                "1.29 independent neutral and H defaults");
            test(profiles.Names().SequenceEqual(new[]{"Default"}),"clean profile directory");
            int starsA=(1<<Layout.LeftSix)|(1<<Layout.LeftFive);
            int starsB=Favorites.LimitMask((1<<18)-1);
            var car=Profiles.Snapshot();car[ Favorites.Key ]=starsA;profiles.Save("A",car,false);
            car[Favorites.Key]=starsB;profiles.Save("B",car,false);
            test(profiles.Load("A")[Favorites.Key]==starsA&&profiles.Load("B")[Favorites.Key]==starsB,"independent favourites for two cars");
            profiles.Save("A",car,true);
            test(profiles.Load("A")[Favorites.Key]==starsB,"overwrite replaces favourites");
            profiles.Delete("A");profiles.Delete("B");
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
            values["manualChannel"]=1;values["grind"]=2;values["rpm"]=3;values["retention"]=4;values["layout"]=Layout.Seq;
            profiles.Save("Car – 6+R",values,false);
            var loaded=profiles.Load("Car – 6+R");
            prefs.Set("diagnosticsOpen",1);prefs.Set("pollMs",7);prefs.Set("properties",1);prefs.Set("invert",1);prefs.Set("monitorY",-100);
            prefs.Apply(loaded);prefs.Finish();
            prefs=new Preferences(path);
            foreach(var p in Profiles.Snapshot(prefs))test(p.Value==values[p.Key],"manual profile and settings restart "+p.Key);
            test(prefs.PollMs()==7&&prefs.Flag("diagnosticsOpen")&&!prefs.Flag("properties")&&!prefs.Flag("invert")&&prefs.Get("monitorY",0,-1000,1000)==-100,"global controls survive profile load");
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
            var file=Directory.GetFiles(Path.Combine(temp.FullName,"Profiles")).Single();
            var latest=File.ReadAllLines(file);
            test(latest[0]=="ShiftLab profile 12"&&!latest.Any(l=>l.StartsWith("seqUp=")||l.StartsWith("seqDown=")),"new profiles contain no output bindings");
            var v11=latest.Concat(new[]{"seqUp=9","seqDown=21"}).ToArray();
            v11[0]="ShiftLab profile 11";
            File.WriteAllLines(file,v11);
            test(profiles.Load("Car – 6+R")["seqGain"]==23,"import prior profile and ignore obsolete bindings");
            test(v11[0]=="ShiftLab profile 11"&&v11.Contains("favoriteLayouts=0"),"save no favourites explicitly");
            var v10=v11.Where(l=>!l.StartsWith("favoriteLayouts=")).ToArray();
            File.WriteAllLines(file,v10);
            test(Rejected(()=>profiles.Load("Car – 6+R")),"reject truncated v11");
            v10[0]="ShiftLab profile 10";
            File.WriteAllLines(file,v10);
            test(profiles.Load("Car – 6+R",1<<Layout.Seq)[Favorites.Key]==1<<Layout.Seq,"older profiles keep active stars");
            test(profiles.Load("Default",0)[Favorites.Key]==Favorites.Defaults,"built in restores defaults");
            foreach(int narrow in new[]{70,75,79}){
                File.WriteAllLines(file,v10.Select(l=>l.StartsWith("gateWidth=")?"gateWidth="+narrow:l));
                var gateProfile=profiles.Load("Car – 6+R");
                test(gateProfile["gateWidth"]==Math.Max(75,narrow)&&gateProfile["entranceShape"]==0,"1.14 narrow gate upgrade "+narrow);
            }
            test(v10[0]=="ShiftLab profile 10"&&v10.Contains("entranceShape=0")&&initial["entranceShape"]==3,"Dynamic default");
            var v9=v10.Select(l=>l.StartsWith("entranceShape=")?"shape=3":l.StartsWith("manualChannel=")?"manualChannel=1":l.StartsWith("channel=")?"channel=35":l).ToArray();
            v9[0]="ShiftLab profile 9";File.WriteAllLines(file,v9);
            var baseline=profiles.Load("Car – 6+R");
            test(baseline["entranceShape"]==1&&baseline["channel"]==35,"1.09 Round with manual 35% neutral");
            foreach(int shape in new[]{0,1,2,3}){
                baseline["entranceShape"]=shape;profiles.Save("Car – 6+R",baseline,true);
                test(profiles.Load("Car – 6+R")["entranceShape"]==shape,"Shape round trip "+shape);
            }
            test(v9[0]=="ShiftLab profile 9"&&v9.Length==45,"format 9 manual neutral zone");
            var v8=v9.Where(x=>!x.StartsWith("manualChannel=")).Select(x=>x.StartsWith("channel=")?"channel=33":x).ToArray();
            v8[0]="ShiftLab profile 8";File.WriteAllLines(file,v8);
            var oldZone=profiles.Load("Car – 6+R");
            test(oldZone["manualChannel"]==1&&oldZone["channel"]==DesignerGeometry.LegacyZone(oldZone["width"],Layout.All[Layout.LastH(oldZone["layout"])].Slots.Length/2)&&oldZone["rpm"]==values["rpm"],"1.08 ignores stale neutral value without rescaling vibration");
            test(v8[0]=="ShiftLab profile 8"&&v8.Length==44&&profiles.Load("Car – 6+R")["vibration"]==0,"muted vibration persists with saved strength");
            var v6=v8.Where(x=>!x.StartsWith("gateWidth=")).ToArray();
            v6[0]="ShiftLab profile 7";
            File.WriteAllLines(file,v6);
            var import7=profiles.Load("Car – 6+R");
            test(import7["gateWidth"]==100&&import7["rpm"]==Profiles.Snapshot(prefs)["rpm"],"v7 default gate width and unmodified vibration");
            foreach(int gate in new[]{69,70,74,75,79,80,100,120,121,125,126}){
                import7["gateWidth"]=gate;
                if(gate<75||gate>125)test(Rejected(()=>Profiles.Validate(import7)),"reject invalid gate width");
                else {profiles.Save("Car – 6+R",import7,true);test(profiles.Load("Car – 6+R")["gateWidth"]==gate,"gate width round trip "+gate);}
            }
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
                test(imported.Count==43&&imported["gateWidth"]==100&&imported["vibration"]==1&&imported.Where(p=>p.Key!=Favorites.Key&&p.Key!="entranceShape"&&p.Key!="manualChannel"&&p.Key!="channel"&&p.Key!="vibration"&&p.Key!="gateWidth").All(pair=>pair.Key=="rpm"?pair.Value==30:v4.Contains(pair.Key+"="+pair.Value)),"format 5 preserves every active setting "+choice);
            }
            File.WriteAllLines(file,v4);
            test(profiles.Load("Car – 6+R")["seqGain"]==23,"0.33 profile retained");
            var v3=v4.Concat(new[]{"invert=1"}).ToArray();
            v3[0]="ShiftLab profile 3";File.WriteAllLines(file,v3);
            test(!profiles.Load("Car – 6+R").ContainsKey("invert"),"0.31 profile drops obsolete inversion");
            var v2=v3.Select(l=>l.StartsWith("shape=")?"bias=-34":l).ToArray();
            v2[0]="ShiftLab profile 2";File.WriteAllLines(file,v2);
            prefs.Set("xTrim",3);prefs.Apply(profiles.Load("Car – 6+R"));
            test(Profiles.Snapshot(prefs)["entranceShape"]==1&&prefs.Get("xTrim",0,-15,15)==3,"legacy bias ignored, global trim preserved");
            test(Profiles.MaxChannel(100,40)==45&&Profiles.MaxChannel(65,40)==34,"channel reserves detent margin");
            var wide=Profiles.Snapshot();wide["manualChannel"]=1;wide["channel"]=45;wide["zone"]=45;wide["entranceShape"]=3;
            profiles.Save("Wide",wide,false);
            var saved=profiles.Load("Wide");
            test(saved["manualChannel"]==1&&saved["channel"]==45&&saved["zone"]==45&&saved["entranceShape"]==3&&initial["entranceShape"]==3,"Dynamic and 45 percent grind round trip, Dynamic default");
            profiles.Delete("Wide");
            wide["zone"]=46;test(Rejected(()=>Profiles.Validate(wide)),"grind above 45 rejected");wide["zone"]=45;
            wide["entranceShape"]=4;test(Rejected(()=>Profiles.Validate(wide)),"unknown gate shape rejected");wide["entranceShape"]=3;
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
            File.WriteAllText(path,"pollChoice=1\nsound=4\nvolume=100\nremote=0\ngain=44\nbreakaway=15\nmarkers=1\nvirtualOutput=1\nseqUp=1\nseqDown=2\nbinding0=1\nbinding7=2\nbinding11=3\nunknown=5");
            var migrated=new Preferences(path);migrated.Finish();
            test(migrated.PollMs()==2&&File.ReadAllLines(path).SequenceEqual(new[]{"gain=44","pollMs=2","unknown=5"}),"retired controller preferences and bindings removed without discarding unrelated settings");
            for(int n=0;n<16;n++)test(Profiles.CanLoad((n&1)>0,(n&2)>0,(n&4)>0,(n&8)>0)==(n==0),"load interlock "+n);
        }finally{temp.Delete(true);}
    }
}
