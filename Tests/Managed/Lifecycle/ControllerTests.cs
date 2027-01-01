using System;
using System.Threading;
using SimHub.Plugins;
using ShiftLab;
using SimHub.Plugins.OutputPlugins.VirtualControllers;
class Fake : IPlugin {
    public static volatile string owner, device;
    public static volatile int calls;
    public static VirtualControllersSetupState result;
    public string GetProductName() => device;
    static void Assert(bool value, string name) {
        if (!value)
            throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }
    static PluginManager Active(params IPlugin[] list) => PluginManager.active = new PluginManager { list = list };
    static Host Start() {
        var h = new Host();
        var pm = Active(new Fake(), h);
        h.Init(pm);
        return h;
    }
    static void Finish(Host h, bool removal = false) {
        h.End(h.PluginManager);
        h.FinalizePlugin();
        if (removal && !DriverEvents.removed.WaitOne(3000))
            throw new TimeoutException("Removal did not complete");
    }
    static void WaitForError(Host h) {
        if (!SpinWait.SpinUntil(() => h.setupError.Length > 0, 3000))
            throw new TimeoutException("Expected setup error");
    }
    static void Main() {
        PluginSession.CheckStartup();
        const string name = "ShiftLab AB9";
        var h = Start();
        Assert(SpinWait.SpinUntil(() => device == name, 2000) && calls == 1, "automatic install on first enable");
        h.End(h.PluginManager);
        h.Init(Active(new Fake(), h));
        Thread.Sleep(100);
        Assert(calls == 1, "game switch retains slot");
        h.PluginManager.IsApplicationExiting = true;
        Finish(h);
        Assert(calls == 1, "normal exit");
        h = Start();
        Finish(h);
        Assert(calls == 1, "shutdown without exit flag still registered");
        h = Start();
        Active();
        Finish(h);
        Assert(calls == 1, "empty manager blocks removal");
        h = Start();
        Active(new Fake(), new Host());
        Finish(h);
        Assert(calls == 1, "replacement host protected");
        h = Start();
        Active(new Fake()).IsApplicationExiting = true;
        Finish(h);
        Assert(calls == 1, "new manager exiting");
        h = Start();
        Active(new Fake());
        Finish(h, true);
        Assert(calls == 2 && device == null, "explicit disable removes slot");
        h = Start();
        Assert(SpinWait.SpinUntil(() => device == name, 2000) && calls == 3, "automatic reinstall");
        owner = "Other";
        Active(new Fake());
        Finish(h, true);
        Assert(calls == 3, "OEM conflict protected");
        owner = name;
        device = "Other";
        h = Start();
        Active(new Fake());
        Finish(h, true);
        Assert(calls == 3, "HID conflict protected");
        owner = null;
        device = name;
        h = Start();
        Active(new Fake());
        Finish(h, true);
        Assert(calls == 3, "unconfirmed owner protected");
        owner = "Other";
        device = null;
        h = Start();
        Thread.Sleep(120);
        Finish(h);
        Assert(calls == 3, "reserved empty slot protected");
        owner = null;
        result = VirtualControllersSetupState.Cancelled;
        h = Start();
        WaitForError(h);
        Thread.Sleep(1100);
        Assert(calls == 4 && h.setupError.Contains("cancelled"), "cancelled UAC no repeated prompts");
        h.End(h.PluginManager);
        h.Init(Active(new Fake(), h));
        Thread.Sleep(120);
        Finish(h);
        Assert(calls == 4, "game switch does not re-prompt");
        result = VirtualControllersSetupState.RestartRequired;
        h = Start();
        WaitForError(h);
        Finish(h);
        Assert(calls == 5 && h.setupError.Contains("Restart Windows"), "restart information");
        result = VirtualControllersSetupState.Failed;
        h = Start();
        WaitForError(h);
        Finish(h);
        Assert(calls == 6 && h.setupError.Contains("failed"), "setup failure information");
    }
}
