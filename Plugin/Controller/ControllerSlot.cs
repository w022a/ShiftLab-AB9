using System;
using System.Linq;
using SimHub.Plugins.OutputPlugins.VirtualControllers;
using BA63Driver;
using HidSharp;

namespace ShiftLab {
    internal enum SlotState {
        Free, Owned, MissingSupport, Reserved, Unavailable, Occupied
    }

    internal static class ControllerSlot {
        internal const int Slot = 4;
        internal const string Name = "ShiftLab AB9";

        internal static SlotState Inspect(bool removing = false) {
            if (!VirtualControllersSetup.IsInstalled)
                return SlotState.MissingSupport;
            int product = SimHubVirtualController.ProductId(Slot);
            var devices = DeviceList.Local.GetHidDevices(0x8888, product).ToArray();
            string owner = ControllerRegistry.ReadName(product);
            // Removal requires both the OEM registration and every matching HID name.
            if ((removing || !string.IsNullOrWhiteSpace(owner)) && owner != Name)
                return SlotState.Reserved;
            if (devices.Length == 0)
                return VirtualControllersSetup.IsPresent(Slot) ? SlotState.Unavailable : SlotState.Free;
            return devices.All(d => d.GetProductName() == Name) ? SlotState.Owned : SlotState.Occupied;
        }

        internal static string Explain(SlotState state) {
            switch (state) {
                case SlotState.MissingSupport:
                    return "SimHub virtual controller support is missing. Update or repair SimHub.";
                case SlotState.Reserved:
                    return $"Slot {Slot} is reserved for another controller. Nothing was changed.";
                case SlotState.Unavailable:
                    return $"Slot {Slot} is registered but unavailable. Restart Windows and check again.";
                case SlotState.Occupied:
                    return $"Slot {Slot} is occupied by another controller. Nothing was changed.";
                default:
                    throw new ArgumentOutOfRangeException(nameof(state));
            }
        }

        internal static string Configure(bool install, Func<bool> wanted) {
            var state = Inspect(!install);
            if (state == (install ? SlotState.Owned : SlotState.Free))
                return "";
            if (state != (install ? SlotState.Free : SlotState.Owned))
                return Explain(state);
            var setup = new VirtualControllersSync(_ => Name, new[] { Slot });
            if (!wanted())
                return "Setup cancelled because the session changed.";
            string error;
            var result = VirtualControllersSetup.Apply(setup.ApplyArguments(install ? 1 : 0), out error);
            switch (result) {
                case VirtualControllersSetupState.None:
                    for (int i = 0; i < 12; i++) {
                        if (VirtualControllersSetup.IsPresent(Slot) == install)
                            return install && Inspect() != SlotState.Owned ? $"Cannot verify {Name} in slot {Slot}." : "";
                        System.Threading.Thread.Sleep(250);
                    }
                    return "Controller change unconfirmed. Restart SimHub and check joy.cpl.";
                case VirtualControllersSetupState.RestartRequired:
                    return "Restart Windows to complete controller setup.";
                case VirtualControllersSetupState.Cancelled:
                    return "Controller setup cancelled. Re-enable ShiftLab to retry.";
                default:
                    return "Controller setup failed • " + (string.IsNullOrEmpty(error) ? result.ToString() : error);
            }
        }
    }
}
