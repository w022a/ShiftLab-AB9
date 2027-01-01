// Shift Lab 0.20, 2026-12-15. Manual car profiles. GPL-3.0.
using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;

namespace ShiftLab {
 internal sealed class Profiles {
    // Store the original RPM value, including legacy fractional-Hz ticks.
    internal static double GrindHz(int rpm)=>rpm/60.0;
    internal static int GrindRpm(double hz)=>(int)Math.Round(hz*60);
    internal const string BuiltIn="Default";
    const string Header="ShiftLab profile 12";
    internal static int LegacyStrength(int value)=>Math.Min(10,Math.Max(0,value))*10;
    readonly string folder;
    internal Profiles(string parent){folder=Path.Combine(parent,"Profiles");}
    internal sealed class Field {
        internal readonly int Min,Max,Initial;
        internal Field(int min,int max,int initial){Min=min;Max=max;Initial=initial;}
        internal bool Accept(int value)=>value>=Min&&value<=Max;
    }
    internal static readonly Dictionary<string,Field> Fields=new Dictionary<string,Field>{
        {Favorites.Key,new Field(0,(1<<(Layout.Classic+1))-1,Favorites.Defaults)},
        {"layout",new Field(0,Layout.Classic,Layout.SixR)},
        {"push",new Field(0,1,1)},
        {"torque",new Field(0,1,1)},
        {"gain",new Field(1,100,5)},
        {"reverseLock",new Field(0,1,1)},
        {"reverseSpeed",new Field(5,80,16)},
        {"speed",new Field(1,80,16)},
        {"bite",new Field(1,100,70)},
        {"grind",new Field(0,100,100)},
        {"grindRpm",new Field(600,12000,1800)},
        {"retention",new Field(0,100,60)},
        {"load",new Field(0,100,40)},
        {"vibration",new Field(0,1,1)},
        {"rpm",new Field(0,100,30)},
        {"hz",new Field(20,200,150)},
        {"influence",new Field(0,100,0)},
        {"channel",new Field(5,45,35)},
        {"manualChannel",new Field(0,1,1)},
        {"gateWidth",new Field(75,125,100)},
        {"width",new Field(60,100,100)},
        {"depth",new Field(65,100,100)},
        {"position",new Field(0,100,50)},
        {"centre",new Field(0,100,30)},
        {"longitudinal",new Field(0,100,20)},
        {"entranceShape",new Field(0,3,3)},
        {"detent",new Field(0,100,50)},
        {"resistance",new Field(0,100,25)},
        {"zone",new Field(10,45,45)},
        {"size",new Field(5,40,40)},
        {"seqGain",new Field(1,100,5)},
        {"seqThrow",new Field(20,100,86)},
        {"seqSize",new Field(5,40,25)},
        {"seqReset",new Field(10,85,50)},
        {"seqCentre",new Field(0,100,30)},
        {"seqDetent",new Field(0,100,0)},
        {"seqDrag",new Field(0,100,26)},
        {"seqDamper",new Field(0,100,20)},
        {"seqInertia",new Field(0,100,0)},
        {"seqFriction",new Field(0,100,0)},
        {"damper",new Field(0,100,30)},
        {"inertia",new Field(0,100,0)},
        {"friction",new Field(0,100,0)},
    };
    static int UpgradeGate(int value)=>value>=70 && value<75?75:value;
    internal static Dictionary<string,int> Snapshot(Preferences prefs=null){
        var values=Fields.ToDictionary(x=>x.Key,x=>prefs==null?x.Value.Initial:
            prefs.Get(x.Key,x.Value.Initial,x.Value.Min,x.Value.Max));
        if(prefs!=null)values["gateWidth"]=UpgradeGate(prefs.Get("gateWidth",100,70,125));
        if(!Layout.Supported(values["layout"]))values["layout"]=Layout.SixR;
        values[Favorites.Key]=Favorites.LimitMask(values[Favorites.Key]);
        Normalize(values);
        return values;
    }
    static void Normalize(Dictionary<string,int> values){
        // Pre-1.09 preferences contain a dormant channel value. Do not activate it.
        if(values["manualChannel"]==0){
            // Freeze the old displayed clearance once, before changing layouts.
            int id=Layout.LastH(values["layout"]);
            values["channel"]=DesignerGeometry.LegacyZone(values["width"],Layout.All[id].Slots.Length/2);
            values["manualChannel"]=1;
        }
        values["channel"]=Math.Min(values["channel"],MaxChannel(values["depth"],values["size"]));
        void Upgrade(string id,string flag){
            if(values[id]!=0)return;
            values[flag]=0;
            values[id]=Fields[id].Initial;
        }
        Upgrade("rpm","vibration");Upgrade("grind","push");Upgrade("retention","torque");
    }
    internal static bool CanLoad(bool active,bool pending,bool fault,bool closed)
        => !active&&!pending&&!fault&&!closed;
    internal static int MaxChannel(int depth,int size)=>Math.Min(45,depth*(100-size)/100-5);
    internal static void Validate(Dictionary<string,int> values){
        if(values.Count!=Fields.Count||Fields.Any(x=>!values.TryGetValue(x.Key,out int n)||!x.Value.Accept(n)))
            throw new InvalidDataException("Incomplete or out-of-range profile.");
        if(Favorites.LimitMask(values[Favorites.Key])!=values[Favorites.Key])throw new InvalidDataException("Invalid layout favourites.");
        if(!Layout.Supported(values["layout"]))throw new InvalidDataException("This profile uses a discontinued shift pattern.");
        if(values["channel"]>MaxChannel(values["depth"],values["size"]))
            throw new InvalidDataException("Neutral zone too wide for this length and detent point.");
    }
    static bool DefaultName(string name)=>string.Equals(name,BuiltIn,StringComparison.OrdinalIgnoreCase);
    static bool Legal(string name)=>!string.IsNullOrWhiteSpace(name)&&name.Length<=60&&name==name.Trim()&&
        !name.EndsWith(".")&&!DefaultName(name)&&!name.Any(c=>char.IsControl(c)||"<>:\"/\\|?*".Contains(c));
    string FileFor(string name){
        if(!Legal(name))throw new ArgumentException("Use a unique name of 1–60 characters without file path symbols. Default is reserved.");
        return Path.Combine(folder,"car-"+name+".txt");
    }
    internal string[] Names(){
        var names=new List<string>{BuiltIn};
        if(Directory.Exists(folder))names.AddRange(Directory.GetFiles(folder,"car-*.txt")
            .Select(f=>Path.GetFileNameWithoutExtension(f).Substring(4)).Where(Legal).OrderBy(n=>n,StringComparer.OrdinalIgnoreCase));
        return names.ToArray();
    }
    internal void Save(string name,Dictionary<string,int> values,bool overwrite){
        var path=FileFor(name);
        Validate(values);
        Directory.CreateDirectory(folder);
        if(!overwrite&&Names().Contains(name,StringComparer.OrdinalIgnoreCase))
            throw new IOException("That profile already exists. Select it and use Save to replace it.");
        var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllLines(tmp,new[]{Header}.Concat(values.OrderBy(p=>p.Key).Select(p=>p.Key+"="+p.Value.ToString(CultureInfo.InvariantCulture))));
            if(overwrite)File.Replace(tmp,path,null);
            else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    internal Dictionary<string,int> Load(string name,int currentFavorites=Favorites.Defaults){
        if(DefaultName(name))return Snapshot();
        var path=FileFor(name);
        if(new FileInfo(path).Length>16384)throw new InvalidDataException("Profile too large.");
        string[] lines=File.ReadAllLines(path);
        int previousFields=Fields.Count+1;
        bool current=lines.Length==Fields.Count+1&&lines[0]==Header;
        bool v11=current||(lines.Length==Fields.Count+3&&lines[0]=="ShiftLab profile 11");
        int oldCount=previousFields-3;
        bool legacy=lines.Length==oldCount&&lines[0]=="ShiftLab profile 1";
        bool v2=lines.Length==oldCount+2&&lines[0]=="ShiftLab profile 2";
        bool v3=lines.Length==oldCount+2&&lines[0]=="ShiftLab profile 3";
        bool v5=lines.Length==oldCount+3&&lines[0]=="ShiftLab profile 5";
        bool v4=lines.Length==oldCount+1&&lines[0]=="ShiftLab profile 4";
        bool modern=v11||(lines.Length==previousFields+1&&lines[0]=="ShiftLab profile 10");
        bool v9=lines.Length==previousFields+1&&lines[0]=="ShiftLab profile 9";
        bool v8=lines.Length==previousFields&&lines[0]=="ShiftLab profile 8";
        bool v7=lines.Length==previousFields-1&&lines[0]=="ShiftLab profile 7";
        bool v6=lines.Length==previousFields-1&&lines[0]=="ShiftLab profile 6";
        if(!legacy&&!v2&&!v3&&!v4&&!v5&&!v6&&!v7&&!v8&&!modern&&!v9)throw new InvalidDataException("Unsupported profile format.");
        var values=new Dictionary<string,int>();
        if(!v11)values.Add(Favorites.Key,currentFavorites);
        if(!modern&&!v9)values.Add("manualChannel",0);
        if(!modern&&!v9&&!v8)values.Add("gateWidth",100);
        if(legacy)foreach(var key in new[]{"reverseLock","reverseSpeed"})values.Add(key,Fields[key].Initial);
        foreach(var line in lines.Skip(1)){
            var pair=line.Split('=');
            if(pair.Length!=2||values.ContainsKey(pair[0])||
                !int.TryParse(pair[1],NumberStyles.Integer,CultureInfo.InvariantCulture,out int value))
                throw new InvalidDataException("Invalid profile entry.");
            values.Add(pair[0],value);
        }
        if(!current&&(!values.Remove("seqDown")||!values.Remove("seqUp")))throw new InvalidDataException("Incomplete legacy profile.");
        // 0.34–0.36 only. Discard retired keys before validating the common schema.
        if(v5&&(!values.Remove("sound")||!values.Remove("volume")))throw new InvalidDataException("Incomplete format 5 profile.");
        if((legacy||v2||v3)&&!values.Remove("invert"))throw new InvalidDataException("Invalid legacy profile.");
        if(legacy||v2){
            if(!values.Remove("bias")||values.ContainsKey("shape"))throw new InvalidDataException("Invalid legacy profile.");
            values.Add("shape",0);
        }
        if(legacy||v2||v3||v4||v5){
            if(values.ContainsKey("vibration"))throw new InvalidDataException("Invalid legacy vibration field.");
            values.Add("vibration",1);
        }
        // Old shape values were dormant. Preserve the active 1.09 response.
        if(!modern){
            if(!values.TryGetValue("shape",out int oldShape)||oldShape<0||oldShape>3||values.ContainsKey("entranceShape"))
                throw new InvalidDataException("Invalid legacy entrance shape.");
            values.Remove("shape");
            values.Add("entranceShape",1);
        }
        if(values.TryGetValue("gateWidth",out int oldGate))values["gateWidth"]=UpgradeGate(oldGate);
        Validate(values);
        if(!modern&&!v9&&!v8&&!v7)values["rpm"]=LegacyStrength(values["rpm"]);
        Normalize(values);return values;
    }
    internal void Delete(string name){File.Delete(FileFor(name));}
 }
}
