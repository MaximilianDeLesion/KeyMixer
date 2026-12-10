using System.Windows.Threading;
using KeyMixer.Native;

namespace KeyMixer.Services;

/// <summary>
/// Запоминает раскладку клавиатуры для каждого приложения:
/// при возврате в окно автоматически восстанавливает его раскладку.
/// </summary>
public class FocusTracker : IDisposable
{
    private readonly DispatcherTimer _timer;
    private readonly LayoutManager _layout;
    private readonly Action _onFocusChanged;
    private readonly Dictionary<uint, (uint tid, IntPtr hkl)> _saved = new();

    private uint _currentPid;
    private uint _currentTid;
    private bool _enabled;

    private readonly uint _ownPid = NativeMethods.GetCurrentProcessId();

    public FocusTracker(LayoutManager layout, Action onFocusChanged)
    {
        _layout = layout;
        _onFocusChanged = onFocusChanged;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
    }

    public bool Enabled
    {
        set
        {
            if (_enabled == value) return;
            _enabled = value;
            if (!value) SaveCurrentLayout();
        }
    }

    private void Tick()
    {
        if (!_enabled) return;

        IntPtr fg = NativeMethods.GetForegroundWindow();
        if (fg == IntPtr.Zero) return;

        uint pid = 0;
        uint tid = NativeMethods.GetWindowThreadProcessId(fg, out pid);
        if (pid == _currentPid) return;

        // Запоминаем раскладку предыдущего окна.
        SaveCurrentLayout();
        _currentPid = pid;
        _currentTid = tid;
        _onFocusChanged();

        // Свои окна не трогаем.
        if (pid == _ownPid) return;

        if (_saved.TryGetValue(pid, out var entry))
        {
            IntPtr cur = NativeMethods.GetKeyboardLayout(tid);
            if (cur != entry.hkl)
                _layout.ActivateLayoutInForeground(entry.hkl);
        }
    }

    private void SaveCurrentLayout()
    {
        if (_currentPid == 0) return;
        IntPtr hkl = NativeMethods.GetKeyboardLayout(_currentTid);
        _saved[_currentPid] = (_currentTid, hkl);
    }

    public void Dispose()
    {
        _timer.Stop();
    }
}
