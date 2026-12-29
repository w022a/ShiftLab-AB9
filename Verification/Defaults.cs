using System;using System.IO;using System.Reflection;using System.Collections.Generic;
class Check{
 static void Main(string[] paths){
 foreach(string path in paths){
 var a=Assembly.LoadFile(Path.GetFullPath(path));var t=a.GetType("ShiftLab.Profiles",true);var flags=BindingFlags.NonPublic|BindingFlags.Instance;
 var o=Activator.CreateInstance(t,flags,null,new object[]{Path.GetFullPath("scratchcars")},null);
 var load=t.GetMethod("Load",flags);
 var d=(Dictionary<string,int>)load.Invoke(o,new object[]{"Default"});
 Console.WriteLine(a.GetName().Version+" "+d.Count+" "+d["detent"]+" "+d["retention"]+" "+d["load"]);
 if(a.GetName().Version.Minor==26){
 if(d["rpm"]!=30||d["centre"]!=40||d["resistance"]!=25||d["detent"]!=50||d["retention"]!=60||d["load"]!=40)throw new Exception();
 d["centre"]=35;d["resistance"]=20;d["rpm"]=20;d["detent"]=75;d["retention"]=40;d["load"]=30;
 t.GetMethod("Save",flags).Invoke(o,new object[]{"Saved",d,false});
 var x=(Dictionary<string,int>)load.Invoke(o,new object[]{"Saved"});
 foreach(var k in d.Keys)if(x[k]!=d[k])throw new Exception(k);
 Console.WriteLine("Saved profile preserved");}
 }}}
