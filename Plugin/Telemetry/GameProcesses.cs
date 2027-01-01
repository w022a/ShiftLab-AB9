using System;
using System.Collections.Generic;
namespace ShiftLab {
 // Immutable after publication. Match whole process names, never prefixes.
 internal sealed class GameProcesses {
    internal static readonly GameProcesses Empty=new GameProcesses(null);
    readonly HashSet<string> names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    internal readonly object Manager;
    internal readonly string Game;
    internal GameProcesses(IEnumerable<string> values,object manager=null,string game=""){
        Manager=manager;Game=game;
        if(values==null)return;
        foreach(var value in values){
            string n=Normalize(value);
            if(n.Length>0)names.Add(n);
        }
    }
    internal static string Normalize(string raw){
        if(string.IsNullOrWhiteSpace(raw))return "";
        string n=raw.Trim().Trim('"');
        n=n.Substring(1+Math.Max(n.LastIndexOf('/'),n.LastIndexOf('\\')));
        if(n.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))n=n.Substring(0,n.Length-4);
        return n.IndexOfAny(new[]{'*','?',':','|','<','>','"','\0'})>=0||n=="."||n==".."?"":n;
    }
    internal bool Known=>names.Count!=0;
    internal bool Match(string exe)=>names.Contains(Normalize(exe));
    internal bool Same(GameProcesses other)=>ReferenceEquals(Manager,other.Manager)&&Game==other.Game&&names.SetEquals(other.names);

 }
}
