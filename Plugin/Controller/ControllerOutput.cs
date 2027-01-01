using System;
using System.Threading;
namespace ShiftLab {
    internal interface IButtonPort : IDisposable {
        void Send(int button);
    }
    internal sealed class ControllerMissing : Exception {
        internal ControllerMissing() : base("Waiting for ShiftLab AB9 virtual controller.") { }
    }
    internal sealed class ControllerOutput : IDisposable {
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly Thread thread;
        readonly Func<IButtonPort> open;
        readonly Action missing;
        readonly object gate = new object();
        volatile bool stopping;
        int wanted;
        bool suppressPulse;
        internal volatile bool Ready, Missing;
        internal volatile string Status = "Connecting to ShiftLab AB9…";
        internal volatile string Report = "Waiting for controller";
        internal ControllerOutput(Func<IButtonPort> connect, Action onMissing = null) {
            missing = onMissing;
            open = connect;
            thread = new Thread(Run) { IsBackground = true, Name = "ShiftLab • virtual buttons" };
            thread.Start();
        }
        internal bool Set(int button) {
            lock (gate) {
                if (stopping)
                    return false;
                // A pulse that began on the previous connection must never be replayed.
                if (button < 9)
                    suppressPulse = false;
                if (!Ready) {
                    suppressPulse = button >= 9;
                    return false;
                }
                if (suppressPulse)
                    return false;
                if (wanted != button) {
                    wanted = button;
                    wake.Set();
                }
                return true;
            }
        }
        void Run() {
            int delay = 1000;
            while (!stopping) {
                try {
                    using (var port = open()) {
                        try {
                            port.Send(0);
                            lock (gate) {
                                if (stopping)
                                    return;
                                wanted = 0;
                                Missing = false;
                                Status = "ShiftLab AB9 connected";
                                Report = "Sent • all released";
                                Ready = true;
                            }
                            int last = 0;
                            while (!stopping) {
                                // Refresh the complete steady report, including neutral.
                                // Only a new input may change a sequential pulse.
                                bool changed = wake.WaitOne(last <= 8 ? 1000 : Timeout.Infinite);
                                int next;
                                lock (gate) {
                                    if (stopping)
                                        return;
                                    next = wanted;
                                }
                                if (next == last) {
                                    if (!changed)
                                        port.Send(next);
                                    continue;
                                }
                                if (last != 0 && next != 0)
                                    port.Send(0);
                                port.Send(next);
                                last = next;
                                delay = 1000;
                                Report = next == 0 ? "Sent • all released" : "Sent • button " + next + " down";
                            }
                        } finally {
                            lock (gate) {
                                Ready = false;
                                suppressPulse = wanted >= 9;
                                wanted = 0;
                            }
                            try {
                                port.Send(0);
                            } catch (Exception e) { DriverEvents.Record("Controller release unconfirmed • " + e.Message); }
                        }
                    }
                } catch (Exception ex) {
                    if (stopping)
                        return;
                    if (ex is ControllerMissing && !Missing) {
                        try {
                            missing?.Invoke();
                        } catch (Exception setup) { DriverEvents.Record(setup.Message); }
                    }
                    Missing = ex is ControllerMissing;
                    var reason = ex.GetBaseException().Message;
                    string message = Missing ? reason : "Controller offline • retrying • " + reason;
                    if (Status != message)
                        DriverEvents.Record(message);
                    Status = message;
                    Report = "Buttons offline";
                    wake.WaitOne(delay);
                    delay = Math.Min(4000, delay * 2);
                }
            }
        }
        public void Dispose() {
            lock (gate) {
                stopping = true;
                Ready = false;
                wake.Set();
            }
            if (thread.Join(1000))
                wake.Dispose();
            else
                throw new TimeoutException("Controller release pending. Restart SimHub.");
        }
    }
}
