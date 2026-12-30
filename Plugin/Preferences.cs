// Per-user settings. The worker never touches disk or restores an armed session.
using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
namespace ShiftLab {
 internal sealed class Preferences {
    readonly string path;
    // Global to this Windows user. Never include this key in a car profile.
    internal bool Disabled=>Flag("pluginDisabled");
    internal void SaveDisabled(bool value)=>Commit(new Dictionary<string,int>{{"pluginDisabled",value?1:0}});
    internal Profiles Cars=>new Profiles(Path.GetDirectoryName(path));
    internal void Apply(Dictionary<string,int> values){
        Profiles.Validate(values);
        Commit(values);
    }
    internal void SaveBindings(int[] codes){
        string error=KeyMap.Error(codes);
        if(error!="")throw new ArgumentException(error);
        Commit(Enumerable.Range(0,codes.Length).ToDictionary(i=>"binding"+i,i=>codes[i]));
    }
    void Commit(Dictionary<string,int> values){
        lock(data){
            if(finished)throw new InvalidOperationException("Settings already closed.");
            var before=new Dictionary<string,int>(data);
            bool wasDirty=dirty;
            foreach(var pair in values)data[pair.Key]=pair.Value;
            dirty=true;Flush();
            if(dirty){
                data.Clear();foreach(var pair in before)data[pair.Key]=pair.Value;
                dirty=wasDirty;
                throw new IOException(Error);
            }
        }
    }
    readonly Dictionary<string,int> data=new Dictionary<string,int>();
    readonly Timer delay;
    bool dirty,finished;
    internal volatile string Error="";
    internal Preferences(string filename=null){
        path=filename??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShiftLab","settings-v1.txt");
        delay=new Timer(_=>Flush(),null,Timeout.Infinite,Timeout.Infinite);
        try{
            if(!File.Exists(path))return;
            foreach(var line in File.ReadAllLines(path)){
                var pair=line.Split('=');
                if(pair.Length==2&&int.TryParse(pair[1],NumberStyles.Integer,CultureInfo.InvariantCulture,out int n))data[pair[0]]=n;
            }
            if(data.TryGetValue("manualChannel",out int mode) ? mode==0 : data.ContainsKey("channel")&&data.ContainsKey("width")){
                data["manualChannel"]=0;
                data["channel"]=Profiles.Snapshot(this)["channel"];
                data["manualChannel"]=1;dirty=true;
            }
            // Persist the new units under a distinct key so 0.83 cannot read 50 as 50% output.
            if(data.TryGetValue("rpmTenths",out int strength)){
                data["rpm"]=strength;
                data.Remove("rpmTenths");
            }else if(data.TryGetValue("rpm",out int legacyStrength)){
                data["rpm"]=Profiles.LegacyStrength(legacyStrength);
                dirty=true;
            }
            // Migrate old polling choices before retiring superseded controls.
            if(!data.ContainsKey("pollMs")&&data.TryGetValue("pollChoice",out int old)&&old>=0&&old<=2)data["pollMs"]=1<<old;
            foreach(string retired in new[]{"sound","volume","invert","properties","autoRecover","remote","breakaway","markers","hold","restore","vertical","pollChoice"})
                if(data.Remove(retired))dirty=true;
        }catch(Exception ex){Error="Settings read failed • "+ex.Message;}
    }
    internal int Get(string key,int fallback,int lo,int hi){
        lock(data)return data.TryGetValue(key,out int n)&&n>=lo&&n<=hi?n:fallback;
    }
    internal const int DefaultPoll=5,DefaultTrim=0;
    internal int PollMs()=>Get("pollMs",DefaultPoll,1,10);
    internal bool Flag(string key,bool fallback=false)=>Get(key,fallback?1:0,0,1)==1;
    internal void Set(string key,int value){
        lock(data){
            if(finished)return; if(data.TryGetValue(key,out int n)&&n==value)return;
            data[key]=value;dirty=true;delay.Change(250,Timeout.Infinite);
        }
    }
    internal void Flush(){
        lock(data){
            if(!dirty)return;
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var tmp=path+".tmp";
                File.WriteAllLines(tmp,data.OrderBy(p=>p.Key).Select(p=>(p.Key=="rpm"?"rpmTenths":p.Key)+"="+p.Value.ToString(CultureInfo.InvariantCulture)));
                if(File.Exists(path))File.Replace(tmp,path,null);
                else File.Move(tmp,path);
                dirty=false;Error="";
            }catch(Exception ex){Error="Settings save failed • "+ex.Message;}
        }
    }
    internal void Finish(){lock(data){finished=true;delay.Dispose();Flush();}}
 }
}
