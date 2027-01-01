using System;
using System.Linq;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Media;
using GameReaderCommon;
using SimHub.Plugins;

namespace ShiftLab {
    [PluginName("ShiftLab AB9")]
    [PluginAuthor("ShiftLab")]
    [PluginDescription("H-pattern and sequential shifter for the MOZA AB9. Disable in SimHub to remove the virtual controller.")]
    public sealed partial class Host : IPlugin, IDataPlugin, IWPFSettingsV2, IReusable {
        public PluginManager PluginManager {
            get; set;
        }
        public ImageSource PictureIcon => null;
        public string LeftMenuTitle => "ShiftLab AB9";

        // SimHub can reuse the plugin. Each Init still gets fresh device and UI state.
        PluginSession session;
        PluginManager lastManager;
        bool supported;
        internal volatile string setupError = "";
        internal volatile bool installAttempted;
        public void Init(PluginManager manager) {
            PluginManager = lastManager = manager;
            session = new PluginSession(this);
            session.Init(manager);
            supported = session.Compatible;
        }
        public void DataUpdate(PluginManager manager, ref GameData data) {
            session?.DataUpdate(manager, ref data);
        }
        public Control GetWPFSettingsControl(PluginManager manager) {
            return session?.GetWPFSettingsControl(manager);
        }
        public void End(PluginManager manager) {
            lastManager = manager;
            Interlocked.Exchange(ref session, null)?.End(manager);
        }
        public void FinalizePlugin() {
            var previous = lastManager;
            try {
                if (!supported || session != null || previous == null || previous.IsApplicationExiting)
                    return;
                var current = PluginManager.GetInstance();
                // During disablement SimHub has already published the replacement plugin list.
                bool Disabled() => current != null && !current.IsApplicationExiting && !previous.IsApplicationExiting &&
                    ReferenceEquals(current, PluginManager.GetInstance()) && current.GetPlugins<IPlugin>().Any() &&
                    !current.GetPlugins<Host>().Any();
                if (!Disabled())
                    return;
                ThreadPool.QueueUserWorkItem(_ => ChangeController(false, Disabled));
            } catch (Exception e) { DriverEvents.Record("Removal skipped • " + e.GetBaseException().Message); } finally { lastManager = null; }
        }
        static readonly object setupGate = new object();
        internal void ChangeController(bool install, Func<bool> wanted) {
            string action = install ? "Install" : "Remove";
            try {
                lock (setupGate) {
                    if (!wanted() || (install && installAttempted))
                        return;
                    if (install)
                        installAttempted = true;
                    var error = ControllerSlot.Configure(install, wanted);
                    if (install)
                        setupError = error;
                    DriverEvents.Record("Controller " + action + " • " + (error == "" ? "complete" : error));
                }
            } catch (Exception e) {
                string error = "Controller setup failed • " + e.GetBaseException().Message;
                if (install)
                    setupError = error;
                DriverEvents.Record("Controller " + action + " • " + error);
            }
        }
    }
}
