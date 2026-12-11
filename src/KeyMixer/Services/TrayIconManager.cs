using System.Runtime.InteropServices;
using System.Windows.Threading;
using KeyMixer.Native;

namespace KeyMixer.Services;

/// <summary>Трей-иконка приложения (Shell_NotifyIcon) с контекстным меню.</summary>
public class TrayIconManager : IDisposable
{
    public const int CmdSettings = 1001;
    public const int CmdClipboard = 1002;
    public const int CmdToggleAuto = 1003;
    public const int CmdExit = 1004;

    private readonly NativeMessageWindow _window;
    private readonly DispatcherTimer _retryTimer;
    private NativeMethods.NOTIFYICONDATA _nid;
    private int _retryCount;
    private bool _disposed;

    public event Action? LeftClick;
    public event Action? DoubleClick;
    public event Action<int>? MenuCommand;

    public TrayIconManager(NativeMessageWindow window)
    {
        _window = window;
        _nid = new NativeMethods.NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NativeMethods.NOTIFYICONDATA>(),
            hWnd = window.Handle,
            uID = 1,
            uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP,
            uCallbackMessage = NativeMethods.WM_TRAYICON,
            hIcon = NativeMethods.LoadIcon(IntPtr.Zero, (IntPtr)32512), // IDI_APPLICATION
            szTip = "KeyMixer"
        };

        _retryTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        _retryTimer.Tick += (_, _) =>
        {
            if (_disposed || ++_retryCount > 20 || TryAddIcon())
                _retryTimer.Stop();
        };

        if (!TryAddIcon())
            _retryTimer.Start();

        window.TrayLeftClick += () => LeftClick?.Invoke();
        window.TrayDoubleClick += () => DoubleClick?.Invoke();
        window.TrayRightClick += () => MenuCommand?.Invoke(ShowMenu());
        window.TaskbarCreated += OnTaskbarCreated;
    }

    private bool TryAddIcon()
    {
        if (_disposed) return false;
        return NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_ADD, ref _nid);
    }

    private void OnTaskbarCreated()
    {
        if (_disposed) return;
        _retryCount = 0;
        if (!TryAddIcon())
            _retryTimer.Start();
    }

    private int ShowMenu()
    {
        IntPtr hMenu = NativeMethods.CreatePopupMenu();
        NativeMethods.AppendMenu(hMenu, NativeMethods.MF_STRING, new UIntPtr(CmdSettings), "Настройки");
        NativeMethods.AppendMenu(hMenu, NativeMethods.MF_STRING, new UIntPtr(CmdClipboard), "История буфера обмена");
        NativeMethods.AppendMenu(hMenu, NativeMethods.MF_STRING, new UIntPtr(CmdToggleAuto), "Автопереключение вкл/выкл");
        NativeMethods.AppendMenu(hMenu, NativeMethods.MF_SEPARATOR, UIntPtr.Zero, null);
        NativeMethods.AppendMenu(hMenu, NativeMethods.MF_STRING, new UIntPtr(CmdExit), "Выход");

        NativeMethods.GetCursorPos(out var pt);
        NativeMethods.SetForegroundWindow(_window.Handle);
        int cmd = NativeMethods.TrackPopupMenu(
            hMenu,
            NativeMethods.TPM_RETURNCMD | NativeMethods.TPM_RIGHTBUTTON,
            pt.x, pt.y, 0, _window.Handle, IntPtr.Zero);
        NativeMethods.PostMessage(_window.Handle, NativeMethods.WM_NULL, IntPtr.Zero, IntPtr.Zero);

        NativeMethods.DestroyMenu(hMenu);
        return cmd;
    }

    public void UpdateTip(string tip)
    {
        if (_disposed) return;
        _nid.szTip = tip.Length > 127 ? tip[..127] : tip;
        if (!NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_MODIFY, ref _nid))
            TryAddIcon();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _retryTimer.Stop();
        _window.TaskbarCreated -= OnTaskbarCreated;
        NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_DELETE, ref _nid);
    }
}
