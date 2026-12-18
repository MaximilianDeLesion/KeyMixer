using System.Runtime.InteropServices;
using System.Text;
using KeyMixer.Core.Interfaces;
using KeyMixer.Core.Models;
using KeyMixer.Windows.Native;

namespace KeyMixer.Windows.Hooks;

public sealed class Win32KeyboardHook : IKeyboardHook
{
    public const nuint SelfExtraInfoTag = 0x4B4D5852; // "KMXR"
    private const uint ToUnicodeDontChangeKeyboardState = 0x04;

    private readonly User32.LowLevelProc _keyboardProc;
    private readonly User32.LowLevelProc _mouseProc;
    private nint _keyboardHookHandle;
    private nint _mouseHookHandle;
    private bool _disposed;

    public event EventHandler<KeyPressEvent>? KeyPressed;
    public event EventHandler? MouseClicked;

    public bool SuppressCurrentKey { get; set; }

    public Win32KeyboardHook()
    {
        _keyboardProc = KeyboardHookCallback;
        _mouseProc = MouseHookCallback;
    }

    public void Start()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(Win32KeyboardHook));
        }

        if (_keyboardHookHandle != 0 || _mouseHookHandle != 0)
        {
            return;
        }

        nint moduleHandle = Kernel32.GetModuleHandle(null);
        _keyboardHookHandle = User32.SetWindowsHookEx(
            Win32Constants.WH_KEYBOARD_LL,
            _keyboardProc,
            moduleHandle,
            0);

        _mouseHookHandle = User32.SetWindowsHookEx(
            Win32Constants.WH_MOUSE_LL,
            _mouseProc,
            moduleHandle,
            0);
    }

    public void Stop()
    {
        if (_keyboardHookHandle != 0)
        {
            User32.UnhookWindowsHookEx(_keyboardHookHandle);
            _keyboardHookHandle = 0;
        }

        if (_mouseHookHandle != 0)
        {
            User32.UnhookWindowsHookEx(_mouseHookHandle);
            _mouseHookHandle = 0;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _disposed = true;
    }

    private nint KeyboardHookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0)
        {
            int message = (int)wParam;
            bool isKeyDown = message is Win32Constants.WM_KEYDOWN or Win32Constants.WM_SYSKEYDOWN;
            bool isKeyUp = message is Win32Constants.WM_KEYUP or Win32Constants.WM_SYSKEYUP;

            if (isKeyDown || isKeyUp)
            {
                var hookStruct = Marshal.PtrToStructure<User32.KBDLLHOOKSTRUCT>(lParam);
                bool isInjected = Win32InputFilter.IsInjectedEvent(
                    hookStruct.flags,
                    hookStruct.dwExtraInfo,
                    SelfExtraInfoTag);

                if (!isInjected)
                {
                    KeyModifiers modifiers = GetCurrentModifiers();
                    bool isCapsLockOn = (User32.GetKeyState(Win32Constants.VK_CAPITAL) & 1) != 0;
                    char? unicodeChar = isKeyDown
                        ? TranslateToUnicodeChar(hookStruct.vkCode, hookStruct.scanCode, modifiers, isCapsLockOn)
                        : null;

                    var keyEvent = new KeyPressEvent(
                        (int)hookStruct.vkCode,
                        unicodeChar,
                        modifiers,
                        isKeyDown,
                        isCapsLockOn,
                        false,
                        DateTime.UtcNow);

                    SuppressCurrentKey = false;
                    KeyPressed?.Invoke(this, keyEvent);

                    if (SuppressCurrentKey)
                    {
                        SuppressCurrentKey = false;
                        return 1;
                    }
                }
            }
        }

        return User32.CallNextHookEx(_keyboardHookHandle, nCode, wParam, lParam);
    }

    private nint MouseHookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0 && Win32InputFilter.ShouldResetWordOnMouseMessage((int)wParam))
        {
            MouseClicked?.Invoke(this, EventArgs.Empty);
        }

        return User32.CallNextHookEx(_mouseHookHandle, nCode, wParam, lParam);
    }

    private static KeyModifiers GetCurrentModifiers()
    {
        KeyModifiers modifiers = KeyModifiers.None;

        if (IsKeyDown(Win32Constants.VK_SHIFT))
        {
            modifiers |= KeyModifiers.Shift;
        }

        if (IsKeyDown(Win32Constants.VK_CONTROL))
        {
            modifiers |= KeyModifiers.Control;
        }

        if (IsKeyDown(Win32Constants.VK_MENU))
        {
            modifiers |= KeyModifiers.Alt;
        }

        if (IsKeyDown(Win32Constants.VK_LWIN) || IsKeyDown(Win32Constants.VK_RWIN))
        {
            modifiers |= KeyModifiers.Win;
        }

        return modifiers;
    }

    private static bool IsKeyDown(int virtualKeyCode) =>
        (User32.GetAsyncKeyState(virtualKeyCode) & 0x8000) != 0;

    private static char? TranslateToUnicodeChar(
        uint vkCode,
        uint scanCode,
        KeyModifiers modifiers,
        bool isCapsLockOn)
    {
        if ((modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Win)) != 0)
        {
            return null;
        }

        byte[] keyboardState = new byte[256];
        if ((modifiers & KeyModifiers.Shift) != 0)
        {
            keyboardState[Win32Constants.VK_SHIFT] = 0x80;
        }

        if (isCapsLockOn)
        {
            keyboardState[Win32Constants.VK_CAPITAL] = 0x01;
        }

        nint foregroundWindow = User32.GetForegroundWindow();
        uint threadId = foregroundWindow != 0
            ? User32.GetWindowThreadProcessId(foregroundWindow, out _)
            : 0;
        nint layoutHandle = User32.GetKeyboardLayout(threadId);

        var buffer = new StringBuilder(4);
        int result = User32.ToUnicodeEx(
            vkCode,
            scanCode,
            keyboardState,
            buffer,
            buffer.Capacity,
            ToUnicodeDontChangeKeyboardState,
            layoutHandle);

        if (result > 0 && buffer.Length > 0)
        {
            return buffer[0];
        }

        return null;
    }
}
