using System;
namespace ShiftLab {
    // Display only. Preserve the original diagnostics for logs and Copy report.
    internal static class MonitorText {
        internal static string Format(string text){
            var lines=text.Split('\n');
            for(int i=0;i<lines.Length;i++){
                var line=lines[i].Replace("   •   "," • ").Replace("  •  "," • ");
                if(line.StartsWith("DI/s • ")){
                    int peak=line.LastIndexOf(" • peak ",StringComparison.Ordinal);
                    if(peak>0 && i>0 && lines[i-1].StartsWith("DI 0x")){
                        lines[i-1]+=line.Substring(peak);
                        line=line.Substring(0,peak);
                    }
                    line=line.Replace(" status calls ("," checks • ").Replace(" ms delay)"," ms delay")
                             .Replace(" • 1 checks • "," • 1 check • ");
                }
                if(line.StartsWith("Last preparation • AB9 ") && line.Contains("base effects verified zero"))
                    line=line.Substring("Last preparation • ".Length).Replace("base effects verified zero","effects zero")
                             .Replace(" intensity "," • intensity ").Replace(" game "," • game ");
                if(line.StartsWith("Engine "))line=line.Replace("below threshold","below bite");
                lines[i]=line;
            }
            return string.Join("\n",lines);
        }
    }
}
