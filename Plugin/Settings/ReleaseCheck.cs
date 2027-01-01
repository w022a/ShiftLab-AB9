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
    static Version Parse(string tag){
        if(tag==null||tag.Length>22||!Regex.IsMatch(tag,@"\Av[0-9]+\.[0-9]+\z"))return null;
        if(!Version.TryParse(tag.Substring(1),out var v))return null;
        return v;
    }
    static string Newer(string tag,Version local){
        var v=Parse(tag);
        return v!=null&&v>new Version(local.Major,local.Minor)?tag:null;
    }
    internal static Task<string> Check(){
        var dir=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Check(Path.Combine(dir,"ShiftLab","release-check.txt"),Installed,Fetch);
    }
    internal static async Task<string> Check(string path,Version local,Func<Task<string>> fetch){
        // Keep the tag readable by older builds on downgrade. A missing version
        // stamp (including a legacy cache) always prompts a fresh lookup.
        string stamp=path+".version",version=local.ToString(),cached=null;
        try{
            if(File.Exists(path)){
                cached=File.ReadAllText(path);
                if(Parse(cached)==null)cached=null;
                var age=DateTime.UtcNow-File.GetLastWriteTimeUtc(stamp);
                if(age>=TimeSpan.Zero&&age<TimeSpan.FromHours(6)&&File.Exists(stamp)){
                    var state=File.ReadAllText(stamp);
                    if((state==version&&cached!=null)||(state==version+" failed"&&age<TimeSpan.FromMinutes(15)))
                        return Newer(cached,local);
                }
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if(!File.Exists(path))File.WriteAllText(path,"");
            File.WriteAllText(stamp,version+" failed");
            var json=await fetch().ConfigureAwait(false);
            using(var stream=new MemoryStream(Encoding.UTF8.GetBytes(json))){
                var release=(Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(stream);
                if(release.draft||release.prerelease||Parse(release.tag_name)==null)return Newer(cached,local);
                cached=release.tag_name;
                File.WriteAllText(path,cached);
                File.WriteAllText(stamp,version);
            }
        }catch(Exception){ /* Keep a previously validated stable tag when offline. */ }
        return Newer(cached,local);
    }
 }
}
