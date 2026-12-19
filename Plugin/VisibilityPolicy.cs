using System;
using System.IO;
using System.Globalization;
namespace ShiftLab {
 internal enum VisibilityAction { None, Enable, Cancel, Restore }
 internal static class VisibilityPolicy {
    internal static string Status(int state,bool checking,bool uncertain){
        if(uncertain)return "Unconfirmed";
        if(checking)return "Checking…";
        return state==11?"Hidden":state==10||state==14?"Visible":"Unverified";
    }
    internal static VisibilityAction Action(int state,bool optedIn){
        if(state==11)return VisibilityAction.Restore;
        if(state==10||state==14)return optedIn?VisibilityAction.Cancel:VisibilityAction.Enable;
        return optedIn?VisibilityAction.Cancel:VisibilityAction.None;
    }
    // Never infer permission from an absent legacy keep-visible marker.
    // Store the requesting process start time so a plugin reload cannot apply it.
    static string OptPath(string file)=>file+".auto-hide";
    internal static long RequestTime(string file){
        try{
            try{File.GetAttributes(file);return 0;}
            catch(FileNotFoundException){}
            catch(DirectoryNotFoundException){}
            long when;
            return long.TryParse(File.ReadAllText(OptPath(file)),NumberStyles.None,CultureInfo.InvariantCulture,out when)
                &&when>0&&when<=DateTime.MaxValue.Ticks?when:0;
        }catch{return 0;}
    }
    internal static bool Due(long requested,long started)=>requested>0&&started>requested;
    internal static void Choose(string file,bool visible,long started){
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        if(visible){
            File.WriteAllText(file,"1");
            File.Delete(OptPath(file));
        }else{
            if(started<=0)throw new ArgumentOutOfRangeException(nameof(started));
            string path=OptPath(file);
            File.WriteAllText(path+".tmp",started.ToString(CultureInfo.InvariantCulture));
            if(File.Exists(path))File.Replace(path+".tmp",path,null);
            else File.Move(path+".tmp",path);
            File.Delete(file);
        }
        if(RequestTime(file)!=(visible?0:started))throw new IOException("Visibility preference could not be verified");
    }
    internal static bool MayChange(bool game,bool released,bool ended,bool uncertain)
        => !game && released && !ended && !uncertain;
 }
}
