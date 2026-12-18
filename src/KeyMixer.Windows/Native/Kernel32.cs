using System.Runtime.InteropServices;

namespace KeyMixer.Windows.Native;

public static class Kernel32
{
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern nint GetModuleHandle(string? lpModuleName);
}
