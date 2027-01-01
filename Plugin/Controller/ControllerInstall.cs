namespace ShiftLab {
    public sealed partial class PluginSession {
        void RequestInstall() {
            if (ended || powerOff || registration.installAttempted)
                return;
            System.Threading.ThreadPool.QueueUserWorkItem(_ => registration.ChangeController(true,
                () => !ended && !powerOff && !PluginManager.IsApplicationExiting && virtualOutput?.Ready != true));
        }
    }
}
