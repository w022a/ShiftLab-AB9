using System;
using System.Threading;
namespace ShiftLab {
    public sealed partial class PluginSession {
        bool HasBackup() => backup;
        public PluginSession() {
        }
        bool Busy = false, blocked = false, connected = false, recovering = false, ended, powerOff, backup;
        long nextProbe;
        string status, trace = "";
        int hideResult = 11, restoreResult = 10;
        System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        ManualResetEventSlim pause = new ManualResetEventSlim(true), entered = new ManualResetEventSlim();
        void WakeMonitor() {
        }
        int ChangeVisibility(bool hide) {
            trace += hide ? "H" : "R";
            if (hide) {
                entered.Set();
                pause.Wait();
            }
            return hide ? hideResult : restoreResult;
        }
        void Init() {
            ScheduleStartup();
            if (!SpinWait.SpinUntil(() => !visibilityBusy, 3000))
                throw new Exception();
        }
        static void Test(bool b, string desc) {
            if (!b)
                throw new Exception(desc);
            Console.WriteLine("PASS " + desc);
        }
        internal static void CheckStartup() {
            var h = new PluginSession { backup = true };
            h.Init();
            h.RestoreVisibility();
            Test(h.trace == "HR" && !h.visibilityUnsafe, "owned hide and restore");
            h = new PluginSession();
            h.Init();
            h.RestoreVisibility();
            Test(h.trace == "H", "no restore without backup");
            h = new PluginSession { hideResult = 15 };
            h.Init();
            Test(h.awaitingBase && !h.visibilityUnsafe && h.nextProbe >= 3000, "missing base waits");
            int logs = DriverEvents.count;
            h.Init();
            Test(DriverEvents.count == logs && DriverEvents.last == "Waiting for AB9", "absent retry stays quiet");
            h.hideResult = 11;
            h.Init();
            Test(h.trace == "HHH" && !h.awaitingBase && DriverEvents.count == logs + 1 && DriverEvents.last.Contains("detected"), "base connected");
            h = new PluginSession { hideResult = 13 };
            h.Init();
            Test(h.visibilityUnsafe && h.visibilityStarted, "unverified hide blocks monitoring");
            h = new PluginSession { powerOff = true, backup = true };
            h.Init();
            h.RestoreVisibility();
            Test(h.trace == "R", "disabled startup restores pending change");
            h = new PluginSession { backup = true, restoreResult = 15 };
            h.RestoreVisibility();
            Test(h.visibilityUnsafe && h.visibilityText.Contains(".cmd"), "offline restore points to recovery");
            h = new PluginSession { backup = true, Busy = true };
            h.RestoreVisibility();
            Test(h.trace == "" && h.visibilityUnsafe, "live worker prevents write");
            h = new PluginSession { ended = true };
            h.Init();
            Test(h.trace == "", "late startup ignored");
            h = new PluginSession { backup = true };
            h.pause.Reset();
            h.ScheduleStartup();
            if (!h.entered.Wait(3000))
                throw new TimeoutException();
            h.ended = true;
            var t = new Thread(h.RestoreVisibility);
            t.Start();
            h.pause.Set();
            if (!t.Join(3000))
                throw new TimeoutException();
            Test(h.trace == "HR", "shutdown serialised with startup");
        }
    }
}
