// GPLv3. Small per-user diagnostic log. No key values or telemetry on disk.
using System;
using System.IO;
using System.Threading;
using System.Collections.Generic;
namespace ShiftLab {
 internal static class DriverEvents {
    static readonly Queue<string> pending=new Queue<string>();
    static bool writing;
    public static volatile string error="";
    internal static void Record(string message){
#if OFFLINE_TEST
        if(message!=null)return;
#endif
        lock(pending){
            if(pending.Count>=128)pending.Dequeue();
            pending.Enqueue(DateTimeOffset.Now.ToString("o")+"  "+message.Replace("\r"," ").Replace("\n"," ")+"\r\n");
            if(writing)return;
            writing=true;
            ThreadPool.QueueUserWorkItem(Drain);
        }
    }
    static void Drain(object unused){
        for(;;){
            string line;
            lock(pending){
                if(pending.Count==0){writing=false;return;}
                line=pending.Dequeue();
            }
            try{
                string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ShiftLab");
                Directory.CreateDirectory(dir);
                string path=Path.Combine(dir,"driver.log");
                if(File.Exists(path)&&new FileInfo(path).Length>=262144){
                   File.Delete(path+".1");File.Move(path,path+".1");
                }
                File.AppendAllText(path,line);
            }catch(Exception e){error="Log unavailable • "+e.Message;}
        }
    }
 }
 internal static class Deadline {
    internal static int State(long age)=>age>=1000?2:age>=150?1:0;
 }
}
