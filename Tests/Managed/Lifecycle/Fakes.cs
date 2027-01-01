using System;
using System.IO;
using SimHub.Plugins;
using GameReaderCommon;
using System.Windows.Controls;
namespace System.Windows.Media {
    public class ImageSource {
    }
}
namespace System.Windows.Controls {
    public class Control {
    }
}
namespace GameReaderCommon {
    public struct GameData {
    }
}
namespace SimHub.Plugins {
    public interface IPlugin {
    }
    public interface IDataPlugin {
    }
    public interface IWPFSettingsV2 {
    }
    public interface IReusable {
        void FinalizePlugin();
    }
    public class PluginManager {
        public static PluginManager active;
        public static PluginManager GetInstance() => active;
        public IPlugin[] list = Array.Empty<IPlugin>();
        public System.Collections.Generic.IEnumerable<T> GetPlugins<T>() => System.Linq.Enumerable.OfType<T>(list);
        public bool IsApplicationExiting; public string GameName;
    }
    public class PluginName : Attribute {
        public PluginName(string text) {
        }
    }
    public class PluginAuthor : Attribute {
        public PluginAuthor(string text) {
        }
    }
    public class PluginDescription : Attribute {
        public PluginDescription(string text) {
        }
    }
}
namespace ShiftLab {
    static class DriverEvents {
        internal static readonly System.Threading.AutoResetEvent removed = new System.Threading.AutoResetEvent(false);
        internal static int count;
        internal static string last;
        public static void Record(string msg) {
            count++;
            last = msg;
            if (msg.StartsWith("Controller Remove"))
                removed.Set();
        }
    }
    public sealed partial class PluginSession {
        readonly Host registration;
        PluginManager PluginManager;
        public bool Compatible => true;

        ControllerOutput virtualOutput;
        public PluginSession(Host h) {
            registration = h;
        }
        public void Init(PluginManager pm) {
            PluginManager = pm;
            virtualOutput = new ControllerOutput(SimHubButtons.Open, RequestInstall);
        }
        public void DataUpdate(PluginManager pm, ref GameData data) {
        }
        public Control GetWPFSettingsControl(PluginManager pm) => null;
        public void End(PluginManager pm) {
            ended = true;
            virtualOutput.Dispose();
        }

    }
    internal static class ControllerRegistry {
        public static string ReadName(int product) => Fake.owner;
    }
}
namespace HidSharp {
    class DeviceList {
        public static DeviceList Local => new DeviceList();
        public Fake[] GetHidDevices(int vid, int pid) {
            if (vid != 0x8888 || pid != 0x9784)
                throw new Exception();
            return Fake.device == null ? Array.Empty<Fake>() : new[] { new Fake() };
        }
    }
}
namespace BA63Driver {
    class SimHubControllerRemapperBridgeState {
        public bool[] Buttons = new bool[128]; public void Reset() {
        }
    }
    class SimHubVirtualController {
        public static int ProductId(int slot) => 0x9780 + slot;
        public static SimHubVirtualController GetDevice(int slot, int start, bool axes) => new SimHubVirtualController();
        public void SendNeutral(object state) {
        }
        public void Clear() {
        }
        public void Dispose() {
        }
        public bool SendData(object state, bool force) => true;
    }
}
namespace SimHub.Plugins.OutputPlugins.VirtualControllers {
    enum VirtualControllersSetupState {
        None, Cancelled, Failed, RestartRequired
    }
    class VirtualControllersSync {
        public VirtualControllersSync(Func<int, string> names, int[] slots) {
            if (slots.Length != 1 || slots[0] != 4 || names(4) != "ShiftLab AB9")
                throw new Exception();
        }
        public string ApplyArguments(int count) => count == 1 ? "install" : "remove";
    }
    static class VirtualControllersSetup {
        public static bool IsInstalled => true;
        public static bool IsPresent(int slot) => Fake.device != null;
        public static VirtualControllersSetupState Apply(string command, out string error) {
            Fake.calls++;
            error = "";
            if (Fake.result == 0)
                Fake.owner = Fake.device = command == "install" ? "ShiftLab AB9" : null;
            return Fake.result;
        }
    }
}
