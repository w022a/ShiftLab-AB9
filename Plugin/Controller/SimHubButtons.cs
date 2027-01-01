using System;
using BA63Driver;
namespace ShiftLab {
    internal sealed class SimHubButtons : IButtonPort {
        internal static IButtonPort Open() => new SimHubButtons();
        readonly SimHubVirtualController device;
        readonly SimHubControllerRemapperBridgeState state = new SimHubControllerRemapperBridgeState();
        SimHubButtons() {
            var found = ControllerSlot.Inspect();
            if (found == SlotState.Free)
                throw new ControllerMissing();
            if (found != SlotState.Owned)
                throw new InvalidOperationException(ControllerSlot.Explain(found));
            device = SimHubVirtualController.GetDevice(ControllerSlot.Slot, 0, false);
            if (device == null)
                throw new InvalidOperationException("Cannot open ShiftLab AB9.");
            try {
                device.SendNeutral(state);
            } catch { device.Dispose(); throw; }
        }
        bool pressed;
        public void Send(int button) {
            // Use the driver neutral report on release, then verify a fresh zero-state write.
            if (button == 0 && pressed)
                device.Clear();
            state.Reset();
            if (button != 0)
                state.Buttons[button - 1] = true;
            if (!device.SendData(state, true))
                throw new InvalidOperationException("Virtual controller write failed. Check the device.");
            pressed = button != 0;
        }
        public void Dispose() {
            try {
                device.Clear();
            } finally { device.Dispose(); }
        }
    }
}
