// GPL-3.0. Page-only notification. No installer or network access in the driver.
using System;
using System.IO;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace ShiftLab {
 internal static class ReleaseCheck {
    const string Repository="w022a/ShiftLab-AB9";
    [DataContract]
    sealed class Release {
        [DataMember(IsRequired=true)] public string tag_name {get;set;}
        [DataMember(IsRequired=true)] public bool draft {get;set;}
        [DataMember(IsRequired=true)] public bool prerelease {get;set;}
    }
    internal static string DisplayVersion=>Installed.Major+"."+Installed.Minor.ToString("D2");
    internal static Version Installed=>typeof(ReleaseCheck).Assembly.GetName().Version;
    internal static string Link(string tag)=> "https://github.com/"+Repository+"/releases/tag/"+tag;
    static async Task<string> Fetch(){
        using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})){
            client.Timeout=TimeSpan.FromSeconds(5);
            client.MaxResponseContentBufferSize=262144;
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ShiftLab-AB9");
            return await client.GetStringAsync("https://api.github.com/repos/"+Repository+"/releases/latest").ConfigureAwait(false);
        }
    }
    static string Newer(string tag,Version local){
        if(tag==null||tag.Length>22||!Regex.IsMatch(tag,@"\Av[0-9]+\.[0-9]+\z"))return null;
        if(!Version.TryParse(tag.Substring(1),out var v))return null;
        return v>new Version(local.Major,local.Minor)?tag:null;
    }
    internal static Task<string> Check(){
        var dir=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Check(Path.Combine(dir,"ShiftLab","release-check.txt"),Installed,Fetch);
    }
    internal static async Task<string> Check(string path,Version local,Func<Task<string>> fetch){
        try{
            var age=DateTime.UtcNow-File.GetLastWriteTimeUtc(path);
            if(age>=TimeSpan.Zero&&age<TimeSpan.FromDays(1))
                return Newer(File.ReadAllText(path),local);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            // Timestamp failed attempts too, so opening the tab never causes a retry loop.
            File.WriteAllText(path,"");
            var json=await fetch().ConfigureAwait(false);
            using(var stream=new MemoryStream(Encoding.UTF8.GetBytes(json))){
                var release=(Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(stream);
                if(release.draft||release.prerelease)return null;
                var tag=Newer(release.tag_name,local);
                if(tag!=null)File.WriteAllText(path,tag);
                return tag;
            }
        }catch(Exception){return null;}
    }
 }
}
