using System.IO;
using System.Runtime.InteropServices;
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
    private NativeMethods.NOTIFYICONDATA _nid;
    private bool _disposed;
    private bool _ownsIcon;

    public event Action? LeftClick;
    public event Action? DoubleClick;
    public event Action<int>? MenuCommand;

    public TrayIconManager(NativeMessageWindow window)
    {
        _window = window;
        string iconPath = Path.Combine(AppContext.BaseDirectory, "Resources", "KeyMixer.ico");
        IntPtr icon = NativeMethods.LoadImage(IntPtr.Zero, iconPath,
            NativeMethods.IMAGE_ICON, 0, 0,
            NativeMethods.LR_LOADFROMFILE | NativeMethods.LR_DEFAULTSIZE);
        _ownsIcon = icon != IntPtr.Zero;
        if (icon == IntPtr.Zero)
            icon = NativeMethods.LoadIcon(IntPtr.Zero, (IntPtr)32512); // IDI_APPLICATION

        _nid = new NativeMethods.NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NativeMethods.NOTIFYICONDATA>(),
            hWnd = window.Handle,
            uID = 1,
            uFlags = NativeMethods.NIF_MESSAGE | NativeMethods.NIF_ICON | NativeMethods.NIF_TIP,
            uCallbackMessage = NativeMethods.WM_TRAYICON,
            hIcon = icon,
            szTip = "KeyMixer"
        };
        NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_ADD, ref _nid);

        window.TrayLeftClick += () => LeftClick?.Invoke();
        window.TrayDoubleClick += () => DoubleClick?.Invoke();
        window.TrayRightClick += () => MenuCommand?.Invoke(ShowMenu());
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
        int cmd = NativeMethods.TrackPopupMenu(
            hMenu,
            NativeMethods.TPM_RETURNCMD | NativeMethods.TPM_RIGHTBUTTON,
            pt.x, pt.y, 0, _window.Handle, IntPtr.Zero);

        NativeMethods.DestroyMenu(hMenu);
        return cmd;
    }

    public void UpdateTip(string tip)
    {
        if (_disposed) return;
        _nid.szTip = tip;
        NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_MODIFY, ref _nid);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        NativeMethods.Shell_NotifyIcon(NativeMethods.NIM_DELETE, ref _nid);
        if (_ownsIcon) NativeMethods.DestroyIcon(_nid.hIcon);
    }
}
