namespace ShiftLab {
    internal static class ControllerRegistry {
        internal static string ReadName(int productId) {
            string path = @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\MediaProperties\PrivateProperties\Joystick\OEM\VID_8888&PID_" + productId.ToString("X4");
            return Microsoft.Win32.Registry.GetValue(path, "OEMName", null) as string;
        }
    }
}
