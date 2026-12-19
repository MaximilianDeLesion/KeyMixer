using KeyMixer.Core.Models;

namespace KeyMixer.Windows.Native;

public static class Win32Constants
{
    public const int WH_KEYBOARD_LL = 13;
    public const int WH_MOUSE_LL = 14;
    public const int WM_KEYDOWN = 0x0100;
    public const int WM_KEYUP = 0x0101;
    public const int WM_SYSKEYDOWN = 0x0104;
    public const int WM_SYSKEYUP = 0x0105;
    public const int WM_LBUTTONDOWN = 0x0201;
    public const int WM_RBUTTONDOWN = 0x0204;
    public const int WM_MBUTTONDOWN = 0x0207;
    public const int WM_INPUTLANGCHANGEREQUEST = 0x0050;
    public const int WM_CLIPBOARDUPDATE = 0x031D;

    public const uint LLKHF_INJECTED = 0x00000010;
    public const uint LLKHF_LOWER_IL_INJECTED = 0x00000002;

    public const uint INPUT_KEYBOARD = 1;
    public const uint KEYEVENTF_KEYUP = 0x0002;
    public const uint KEYEVENTF_UNICODE = 0x0004;

    public const int VK_BACK = 0x08;
    public const int VK_CAPITAL = 0x14;
    public const int VK_SHIFT = 0x10;
    public const int VK_CONTROL = 0x11;
    public const int VK_MENU = 0x12;
    public const int VK_LSHIFT = 0xA0;
    public const int VK_RSHIFT = 0xA1;
    public const int VK_LCONTROL = 0xA2;
    public const int VK_RCONTROL = 0xA3;
    public const int VK_LMENU = 0xA4;
    public const int VK_RMENU = 0xA5;
    public const int VK_LWIN = 0x5B;
    public const int VK_RWIN = 0x5C;
    public const int VK_LEFT = 0x25;

    public const int GWL_STYLE = -16;
    public const int GWL_EXSTYLE = -20;
    public const int ES_PASSWORD = 0x0020;
    public const int WS_EX_NOACTIVATE = 0x08000000;
    public const int WS_EX_TOPMOST = 0x00000008;
    public const int WS_EX_TRANSPARENT = 0x00000020;
}

public static class Win32InputFilter
{
    public static bool IsInjectedEvent(uint flags, nuint extraInfo, nuint selfTag) =>
        (flags & Win32Constants.LLKHF_INJECTED) != 0 ||
        (flags & Win32Constants.LLKHF_LOWER_IL_INJECTED) != 0 ||
        (selfTag != 0 && extraInfo == selfTag);

    public static bool ShouldResetWordOnMouseMessage(int message) =>
        message is Win32Constants.WM_LBUTTONDOWN
            or Win32Constants.WM_RBUTTONDOWN
            or Win32Constants.WM_MBUTTONDOWN;

    public static bool IsPasswordStyle(int windowStyle) =>
        (windowStyle & Win32Constants.ES_PASSWORD) != 0;
}
