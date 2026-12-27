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
            test(Check(null,new Version(0,75),false)==null&&calls==1,"updated installation ignores cached notice");
            File.SetLastWriteTimeUtc(file,DateTime.UtcNow.AddHours(-25));
            test(Check(null,null,false)==null&&Check(data,null,false)==null&&calls==2,"expired cache, silent timeout and retry limit");
            test(Check(data.Replace("75","74"))==null&&Check(data.Replace("75","69"))==null,"current and older releases hidden");
            test(Check(data.Replace("75","100"))=="v0.100","numeric release comparison");
            test(Check(data.Replace("false","true"))==null&&Check(data.Replace("75","75-rc"))==null,"unpublished and preview releases ignored");
            test(Check("invalid")==null&&Check("{}")==null&&Check(data.Replace("75","75/evil"))==null,"invalid JSON and unsafe tags ignored");
        }finally{dir.Delete(true);}
    }
}
