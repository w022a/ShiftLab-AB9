using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
namespace ShiftLab {
    public sealed partial class PluginSession {
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int SlHideAB9();
        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)] static extern int SlRestoreAB9();
        int ChangeVisibility(bool hide) {
            try {
                if (IntPtr.Size == 4 && SlAbi() == 204)
                    return hide ? SlHideAB9() : SlRestoreAB9();
                DriverEvents.Record("Install both matching ShiftLab DLLs in 32-bit SimHub.");
            } catch (Exception e) { DriverEvents.Record(e.Message); }
            return 13;
        }
        bool HasBackup() => File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ShiftLab-AB9-Visibility", "baseline.txt"));
    }
}
