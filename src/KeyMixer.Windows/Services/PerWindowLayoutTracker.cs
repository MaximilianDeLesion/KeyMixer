using KeyMixer.Core.Models;

namespace KeyMixer.Windows.Services;

public sealed class PerWindowLayoutTracker
{
    public void RecordLayout(nint windowHandle, string processName, KeyboardLayout layout) =>
        throw new NotImplementedException();

    public KeyboardLayout? GetRememberedLayout(nint windowHandle, string processName) =>
        throw new NotImplementedException();
}
