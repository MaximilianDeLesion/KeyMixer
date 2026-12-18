using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using KeyMixer.Core.Interfaces;
using KeyMixer.Core.Models;
using KeyMixer.Windows.Native;

namespace KeyMixer.Windows.Context;

public sealed class Win32WindowContextProvider : IWindowContextProvider
{
    private const int EnLangId = 0x0409;
    private const int RuLangId = 0x0419;

    public WindowContext GetActiveWindowContext()
    {
        nint hwnd = User32.GetForegroundWindow();
        if (hwnd == 0)
        {
            return new WindowContext(0, string.Empty, string.Empty, false, KeyboardLayout.Unknown);
        }

        uint threadId = User32.GetWindowThreadProcessId(hwnd, out uint processId);
        string processName = GetProcessName(processId);
        string windowTitle = GetWindowTitle(hwnd);
        KeyboardLayout layout = GetLayoutForThread(threadId);
        bool isPassword = DetectPasswordField(hwnd, threadId);

        return new WindowContext(hwnd, processName, windowTitle, isPassword, layout);
    }

    public (int X, int Y)? GetCaretOrCursorScreenPosition()
    {
        nint hwnd = User32.GetForegroundWindow();
        if (hwnd != 0)
        {
            uint threadId = User32.GetWindowThreadProcessId(hwnd, out _);
            var guiInfo = new User32.GUITHREADINFO
            {
                cbSize = (uint)Marshal.SizeOf<User32.GUITHREADINFO>()
            };

            if (User32.GetGUIThreadInfo(threadId, ref guiInfo) && guiInfo.hwndCaret != 0)
            {
                var caretRect = guiInfo.rcCaret;
                if (caretRect.Left != 0 || caretRect.Top != 0 || caretRect.Right != 0 || caretRect.Bottom != 0)
                {
                    var point = new User32.POINT
                    {
                        X = caretRect.Left,
                        Y = caretRect.Bottom
                    };

                    if (User32.ClientToScreen(guiInfo.hwndCaret, ref point))
                    {
                        return (point.X, point.Y);
                    }
                }
            }
        }

        if (User32.GetCursorPos(out User32.POINT cursor))
        {
            return (cursor.X, cursor.Y);
        }

        return null;
    }

    private static string GetProcessName(uint processId)
    {
        if (processId == 0)
        {
            return string.Empty;
        }

        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string GetWindowTitle(nint hwnd)
    {
        int length = User32.GetWindowTextLength(hwnd);
        if (length <= 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder(length + 1);
        int copied = User32.GetWindowText(hwnd, builder, builder.Capacity);
        return copied > 0 ? builder.ToString() : string.Empty;
    }

    private static KeyboardLayout GetLayoutForThread(uint threadId)
    {
        nint hkl = User32.GetKeyboardLayout(threadId);
        int langId = (int)((long)hkl & 0xFFFF);

        return langId switch
        {
            RuLangId => KeyboardLayout.Ru,
            EnLangId => KeyboardLayout.En,
            _ => KeyboardLayout.Unknown
        };
    }

    private static bool DetectPasswordField(nint hwnd, uint threadId)
    {
        nint focusHwnd = hwnd;
        var guiInfo = new User32.GUITHREADINFO
        {
            cbSize = (uint)Marshal.SizeOf<User32.GUITHREADINFO>()
        };

        if (User32.GetGUIThreadInfo(threadId, ref guiInfo) && guiInfo.hwndFocus != 0)
        {
            focusHwnd = guiInfo.hwndFocus;
        }

        int style = User32.GetWindowLong(focusHwnd, Win32Constants.GWL_STYLE);
        if (Win32InputFilter.IsPasswordStyle(style))
        {
            return true;
        }

        try
        {
            AutomationElement? focusedElement = AutomationElement.FocusedElement;
            if (focusedElement is not null && focusedElement.Current.IsPassword)
            {
                return true;
            }
        }
        catch
        {
            // UI Automation can throw on elevated, hung, or closing windows.
        }

        return false;
    }
}
