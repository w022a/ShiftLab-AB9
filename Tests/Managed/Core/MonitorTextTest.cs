using System;
using System.Linq;
using ShiftLab;
static class MonitorTextTest {
    internal static void Run(Action<bool,string> test){
        string sample="FULL PATTERN • 6+R   •   gain 100/100%   •   X 25842   Y 32254   •   Sent • all released\n"+
          "DI 0x2   •   8 effects   •   52080 reads   •   setup 78 ms   •   peak tick 16 ms\n"+
          "DI/s • 181 reads • Poll skipped • 1 status calls (5 ms delay) • 0 sets • 2 starts • 181 skipped • peak Status 2384 µs\n"+
          "Engine waiting   •   grind 0% (2 entries)   •   push 0%   •   clutch below threshold\n"+
          "DirectInput • Hidden AB9 open • Verified • COM5 reserved\n"+
          "Last preparation • AB9 1.1.6.2 • base effects verified zero (0 cleared) • torque 100% intensity 100% game 100%";
        var lines=MonitorText.Format(sample).Split('\n');
        Console.WriteLine(string.Join("\n",lines));
        test(lines.Length==6&&lines.Max(l=>l.Length)<=95&&lines[1].EndsWith("2384 µs")&&lines[0].EndsWith("all released")&&lines[2].Contains("1 check •"),"monitor screenshot fits 95 columns");
        string busy=sample.Replace("52080","1234567890").Replace("181","1000").Replace("2384","123456").Replace("all released","sent 1234567").Replace("0 sets","1000 sets").Replace("1 status","100 status").Replace("2 starts","120 starts");
        test(MonitorText.Format(busy).Split('\n').Max(l=>l.Length)<=105,"monitor larger counters fit 105 columns");
        string warning="STOP UNCONFIRMED • Cut device power. Restart only after investigating shutdown.\nFault • AB9 setup • AB9 framing";
        test(MonitorText.Format(warning)==warning,"preserve complete stop and fault messages");
    }
}
