using KeyMixer.Core.Models;

namespace KeyMixer.Windows.Services;

/// <summary>
/// Запоминает раскладку клавиатуры по окну: сначала по дескриптору окна,
/// при его отсутствии — по имени процесса (регистронезависимо).
/// </summary>
public sealed class PerWindowLayoutTracker
{
    private readonly Dictionary<nint, KeyboardLayout> _layoutsByHandle = new();
    private readonly Dictionary<string, KeyboardLayout> _layoutsByProcess =
        new(StringComparer.OrdinalIgnoreCase);

    public void RecordLayout(nint windowHandle, string processName, KeyboardLayout layout)
    {
        _layoutsByHandle[windowHandle] = layout;
        if (!string.IsNullOrEmpty(processName))
        {
            _layoutsByProcess[processName] = layout;
        }
    }

    public KeyboardLayout? GetRememberedLayout(nint windowHandle, string processName)
    {
        if (_layoutsByHandle.TryGetValue(windowHandle, out var byHandle))
        {
            return byHandle;
        }

        if (!string.IsNullOrEmpty(processName) &&
            _layoutsByProcess.TryGetValue(processName, out var byProcess))
        {
            return byProcess;
        }

        return null;
    }

    public void Forget(nint windowHandle) => _layoutsByHandle.Remove(windowHandle);

    public void Clear()
    {
        _layoutsByHandle.Clear();
        _layoutsByProcess.Clear();
    }
}