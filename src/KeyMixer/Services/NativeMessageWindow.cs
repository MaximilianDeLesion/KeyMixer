using System.Windows.Interop;

namespace KeyMixer.Services;

/// <summary>
/// Скрытое окно со своим оконным процедуром: принимает сообщения
/// о горячих клавишах, изменениях буфера обмена и кликах по трей-иконке.
/// </summary>
public class NativeMessageWindow : IDisposable
{
    public event Action<int>? HotkeyPressed;
    public event Action? ClipboardUpdated;
    public event Action? TrayLeftClick;
    public event Action? TrayRightClick;
    public event Action? TrayDoubleClick;

    private readonly HwndSource _source;

    public IntPtr Handle => _source.Handle;

    public NativeMessageWindow()
    {
        var ps = new HwndSourceParameters("KeyMixerMessageWindow")
        {
            Width = 0,
            Height = 0
        };
        _source = new HwndSource(ps);
        _source.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        switch (msg)
        {
            case Native.NativeMethods.WM_HOTKEY:
                DebugLog.Write($"msg-window: WM_HOTKEY id={wParam.ToInt32()}");
                HotkeyPressed?.Invoke(wParam.ToInt32());
                handled = true;
                break;

            case Native.NativeMethods.WM_CLIPBOARDUPDATE:
                ClipboardUpdated?.Invoke();
                handled = true;
                break;

            case (int)Native.NativeMethods.WM_TRAYICON:
                int mouseMsg = lParam.ToInt32() & 0xFFFF;
                switch (mouseMsg)
                {
                    case 0x0202: // WM_LBUTTONDBLCLK
                        TrayDoubleClick?.Invoke();
                        handled = true;
                        break;
                    case 0x0205: // WM_RBUTTONUP
                        TrayRightClick?.Invoke();
                        handled = true;
                        break;
                    case 0x0203: // WM_LBUTTONUP
                        TrayLeftClick?.Invoke();
                        handled = true;
                        break;
                }
                break;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }
}
