// GPL-3.0. Local fixtures only. No GitHub traffic in the test suite.
using System;
using System.IO;
using System.Threading.Tasks;
using ShiftLab;
static class ReleaseTests {
    internal static void Run(Action<bool,string> test){
        var dir=Directory.CreateTempSubdirectory();
        try{
            string file=Path.Combine(dir.FullName,"release-check.txt");
            Version installed=new Version(0,74,0,0);
            string data="{\"tag_name\":\"v0.75\",\"draft\":false,\"prerelease\":false}";
            int calls=0;
            string Check(string json,Version v=null,bool fresh=true){
                if(fresh)File.Delete(file);
                return ReleaseCheck.Check(file,v??installed,()=>{
                    calls++;
                    return json==null?Task.FromException<string>(new TimeoutException()):Task.FromResult(json);
                }).GetAwaiter().GetResult();
            }
            test(Check(data.Replace("v0.75","v1.00"),new Version(0,99))=="v1.00"&&
                 Check(data.Replace("v0.75","v1.01"),new Version(1,0))=="v1.01","two-digit release rollover");
            calls=0;
            var tag=Check(data);
            test(tag=="v0.75"&&ReleaseCheck.Link(tag)=="https://github.com/w022a/ShiftLab-AB9/releases/tag/v0.75","new stable release and exact GitHub destination");
            test(Check(null,null,false)==tag&&calls==1,"cache reused across page openings");
            test(Check(data,new Version(0,75),false)==null&&calls==2&&File.ReadAllText(file)==tag,"upgrade refreshes and stores current stable tag");
            test(Check(data,null,false)==tag&&calls==3,"downgrade within cache window refreshes");
            File.SetLastWriteTimeUtc(file+".version",DateTime.UtcNow.AddHours(-7));
            test(Check(null,null,false)==tag&&Check(data,null,false)==tag&&calls==4,"timeout keeps stable notice and backs off");
            File.SetLastWriteTimeUtc(file+".version",DateTime.UtcNow.AddMinutes(-16));
            test(Check(data,null,false)==tag&&calls==5,"failed lookup retries after 15 minutes");
            File.WriteAllText(file,"");File.Delete(file+".version");
            test(Check(data,null,false)==tag&&calls==6,"empty legacy cache refreshed");
            test(Check(data.Replace("75","74"))==null&&Check(data.Replace("75","69"))==null,"current and older releases hidden");
            test(Check(data.Replace("75","100"))=="v0.100","numeric release comparison");
            test(Check(data.Replace("false","true"))==null&&Check(data.Replace("75","75-rc"))==null,"unpublished and preview releases ignored");
            test(Check("invalid")==null&&Check("{}")==null&&Check(data.Replace("75","75/evil"))==null,"invalid JSON and unsafe tags ignored");
        }finally{dir.Delete(true);}
    }
}
