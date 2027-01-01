namespace ShiftLab {
 internal static class Conflict {
    internal static bool CanArmButton(bool listening,bool fault,bool stopping,long age) =>
        listening && !fault && !stopping && age>=0 && age<=500;
    internal static bool CanMonitor(bool wanted,bool ended,bool blocked,bool fault,bool busy) =>
        wanted&&!ended&&!blocked&&!fault&&!busy;
 }
}
