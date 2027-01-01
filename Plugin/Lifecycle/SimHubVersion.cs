using System;
using System.Text.RegularExpressions;
namespace ShiftLab {
 internal static class SimHubVersion {
    internal const string Minimum="9.13.15";
    internal static bool Supported(string value){
        var match=Regex.Match(value??"",@"^\s*[vV]?(\d+\.\d+\.\d+)(?=$|[.\s+-])");
        return match.Success&&Version.TryParse(match.Groups[1].Value,out Version actual)&&actual>=new Version(Minimum);
    }
 }
}
