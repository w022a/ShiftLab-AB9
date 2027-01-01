using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace ShiftLab {
    public sealed partial class PluginSession {
        string incompatible;
        static string CheckSimHub() {
            const string message = "ShiftLab AB9 disabled. SimHub " + SimHubVersion.Minimum + " or later is required. Update SimHub and restart it.";
            try {
                // Resolve at runtime so an older host can display the upgrade message.
                var version = typeof(SimHub.Plugins.Configuration).GetProperty("SimHubVersion")?.GetValue(null);
                string value = version?.GetType().GetProperty("Version")?.GetValue(version)?.ToString();
                if (!SimHubVersion.Supported(value))
                    return message + " Detected version: " + (value ?? "unknown");
                if (typeof(SimHub.Plugins.PluginManager).Assembly.GetType(
                   "SimHub.Plugins.OutputPlugins.VirtualControllers.VirtualControllersSync") == null)
                    return message + " Virtual controller support is missing.";
                return null;
            } catch (Exception e) { return message + " Version check failed. " + e.GetBaseException().Message; }
        }
        void CloseController() {
            lock (outputGate) {
                var output = virtualOutput;
                virtualOutput = null;
                output?.Dispose();
            }
        }
        internal bool Compatible => incompatible == null;
        Action ControllerSetup(Panel parent) {
            var info = new TextBlock {
                Margin = new Thickness(8, 4, 8, 4),
                Visibility = Visibility.Collapsed,
                Foreground = Brushes.AliceBlue,
                FontSize = 15,
                TextWrapping = TextWrapping.Wrap
            };
            parent.Children.Add(info);
            return () => {
                var output = virtualOutput;
                string message = Suspended || output == null || output.Ready ? "" : output.Missing ?
                    registration.setupError : output.Status.StartsWith("Controller offline") ? output.Status : "";
                info.Text = message;
                info.Visibility = message.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            };
        }
    }
}
