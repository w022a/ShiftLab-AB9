using System.Threading;
namespace ShiftLab {
    public sealed partial class PluginSession {
        volatile bool visibilityStarted, visibilityBusy, visibilityUnsafe, awaitingBase;
        volatile string visibilityText = "Waiting for startup check";
        readonly object visibilityGate = new object();
        void ScheduleStartup() {
            visibilityBusy = true;
            ThreadPool.QueueUserWorkItem(_ => {
                lock (visibilityGate) {
                    try {
                        if (ended || powerOff)
                            return;
                        bool wasWaiting = awaitingBase;
                        int rc = ChangeVisibility(true);
                        awaitingBase = rc == 15;
                        visibilityUnsafe = rc != 11 && !awaitingBase;
                        visibilityText = rc == 11 ? "Verified" : awaitingBase ? "Waiting for AB9" : "Hide unconfirmed • check AB9-report.txt";
                        if (awaitingBase)
                            nextProbe = clock.ElapsedMilliseconds + 3000;
                        if (rc != 11)
                            status = visibilityText;
                        if (!wasWaiting || !awaitingBase)
                            DriverEvents.Record(awaitingBase ? "Waiting for AB9" :
                                (wasWaiting ? "AB9 detected • " : "AB9 • ") + visibilityText + " • " + rc);
                    } finally { visibilityStarted = true; visibilityBusy = false; }
                }
                if (!ended && !awaitingBase)
                    WakeMonitor();
            });
        }
        void RestoreVisibility() {
            lock (visibilityGate) {
                visibilityUnsafe = false;
                if (!HasBackup())
                    return;
                int rc = Busy || connected || blocked || recovering ? 13 : ChangeVisibility(false);
                visibilityUnsafe = rc != 10;
                visibilityText = rc == 10 ? "Visible" : (rc == 15 ? "Reconnect the AB9. " : "Restore unconfirmed. ") +
                    "Exit SimHub and run restore-ab9-visibility.cmd.";
                DriverEvents.Record("AB9 restore • " + rc + " • " + visibilityText);
            }
        }
    }
}
