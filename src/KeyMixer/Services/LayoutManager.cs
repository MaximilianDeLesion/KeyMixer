using System.Runtime.InteropServices;
using KeyMixer.Native;

namespace KeyMixer.Services;

/// <summary>
/// Управление раскладками: определение текущей, переключение,
/// а также «печатание» текста и клавиш через SendInput.
/// </summary>
public class LayoutManager
{
    /// <summary>Флаг: сейчас приложение само шлёт ввод (чтобы хук игнорировал свои же события).</summary>
    public static volatile bool IsInjecting;

    private IntPtr _ruLayout;
    private IntPtr _enLayout;

    public LayoutManager()
    {
        ResolveInstalledLayouts();
    }

    private void ResolveInstalledLayouts()
    {
        int count = NativeMethods.GetKeyboardLayoutList(0, null);
        if (count <= 0) return;
        var list = new IntPtr[count];
        NativeMethods.GetKeyboardLayoutList(count, list);
        foreach (var hkl in list)
        {
            int lang = hkl.ToInt32() & 0xFFFF;
            if (lang == 0x0419) _ruLayout = hkl;
            else if (lang == 0x0409 && _enLayout == IntPtr.Zero) _enLayout = hkl;
        }
    }

    /// <summary>Возвращает "ru", "en" или "other" по дескриптору раскладки.</summary>
    public static string GetLanguageFromLayout(IntPtr hkl)
    {
        int langId = hkl.ToInt32() & 0xFFFF;
        return langId switch
        {
            0x0419 => "ru",
            0x0409 => "en",
            _ => "other"
        };
    }

    /// <summary>Дескриптор раскладки потока, владеющего активным окном.</summary>
    public IntPtr GetForegroundKeyboardLayout()
    {
        IntPtr fg = NativeMethods.GetForegroundWindow();
        if (fg == IntPtr.Zero)
            return NativeMethods.GetKeyboardLayout(NativeMethods.GetCurrentThreadId());
        uint tid = NativeMethods.GetWindowThreadProcessId(fg, out _);
        return NativeMethods.GetKeyboardLayout(tid);
    }

    /// <summary>Переключает раскладку активного окна на другую установленную.</summary>
    public void ToggleLayout()
    {
        IntPtr fg = NativeMethods.GetForegroundWindow();
        if (fg == IntPtr.Zero) { DebugLog.Write("toggle: нет активного окна"); return; }

        uint tid = NativeMethods.GetWindowThreadProcessId(fg, out _);
        IntPtr current = NativeMethods.GetKeyboardLayout(tid);
        IntPtr target = GetOtherLayout(current);
        if (target == IntPtr.Zero) { DebugLog.Write($"toggle: нет другой раскладки (cur={GetLanguageFromLayout(current)})"); return; }

        // ActivateKeyboardLayout меняет раскладку вызывающего потока, а не потока
        // активного окна (AttachThreadInput здесь не помогает). Просьбу о смене
        // раскладки нужно передать именно активному окну.
        bool posted = NativeMethods.PostMessage(fg,
            NativeMethods.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, target);
        DebugLog.Write($"toggle: fg={fg} tid={tid} cur={GetLanguageFromLayout(current)} target={GetLanguageFromLayout(target)} posted={posted}");
    }

    /// <summary>Активирует конкретную раскладку в активном окне (для памяти раскладок по приложениям).</summary>
    public void ActivateLayoutInForeground(IntPtr hkl)
    {
        if (hkl == IntPtr.Zero) return;
        IntPtr fg = NativeMethods.GetForegroundWindow();
        if (fg == IntPtr.Zero) return;
        NativeMethods.PostMessage(fg,
            NativeMethods.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);
    }

    private IntPtr GetOtherLayout(IntPtr current)
    {
        int curLang = current.ToInt32() & 0xFFFF;
        if (curLang == 0x0419 && _enLayout != IntPtr.Zero) return _enLayout;
        if (curLang == 0x0409 && _ruLayout != IntPtr.Zero) return _ruLayout;

        // Если нет ни RU, ни EN — берём любую другую установленную раскладку.
        int count = NativeMethods.GetKeyboardLayoutList(0, null);
        if (count <= 0) return IntPtr.Zero;
        var list = new IntPtr[count];
        NativeMethods.GetKeyboardLayoutList(count, list);
        foreach (var hkl in list)
            if ((hkl.ToInt32() & 0xFFFF) != curLang)
                return hkl;
        return IntPtr.Zero;
    }

    // ---------- эмуляция ввода ----------

    /// <summary>Печатает текст посимвольно (Unicode-ввод).</summary>
    public void SendText(string text)
    {
        IsInjecting = true;
        try
        {
            foreach (char c in text)
                SendUnicodeKey(c);
        }
        finally
        {
            IsInjecting = false;
        }
    }

    /// <summary>Стирает слово: отправляет count нажатий Backspace.</summary>
    public void SendBackspace(int count)
    {
        if (count <= 0) return;
        IsInjecting = true;
        try
        {
            for (int i = 0; i < count; i++)
                SendVirtualKey(0x08);
        }
        finally
        {
            IsInjecting = false;
        }
    }

    /// <summary>Копирует выделенный текст: Ctrl+C.</summary>
    public void SendCopy()
    {
        IsInjecting = true;
        try
        {
            SendVirtualKey(0x11);              // Ctrl down
            SendVirtualKey(0x43);              // C down
            SendVirtualKey(0x43, keyUp: true); // C up
            SendVirtualKey(0x11, keyUp: true); // Ctrl up
        }
        finally
        {
            IsInjecting = false;
        }
    }

    /// <summary>Вставляет буфер обмена: Ctrl+V.</summary>
    public void SendPaste()
    {
        IsInjecting = true;
        try
        {
            SendVirtualKey(0x11);              // Ctrl down
            SendVirtualKey(0x56);              // V down
            SendVirtualKey(0x56, keyUp: true); // V up
            SendVirtualKey(0x11, keyUp: true); // Ctrl up
        }
        finally
        {
            IsInjecting = false;
        }
    }

    private static void SendUnicodeKey(char c)
    {
        var input = new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_KEYBOARD,
            U = new NativeMethods.InputUnion
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = 0,
                    wScan = c,
                    dwFlags = NativeMethods.KEYEVENTF_UNICODE
                }
            }
        };
        NativeMethods.SendInput(1, ref input, Marshal.SizeOf<NativeMethods.INPUT>());

        input.U.ki.dwFlags |= NativeMethods.KEYEVENTF_KEYUP;
        NativeMethods.SendInput(1, ref input, Marshal.SizeOf<NativeMethods.INPUT>());
    }

    private static void SendVirtualKey(ushort vk, bool keyUp = false)
    {
        var input = new NativeMethods.INPUT
        {
            type = NativeMethods.INPUT_KEYBOARD,
            U = new NativeMethods.InputUnion
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = vk,
                    dwFlags = keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0
                }
            }
        };
        NativeMethods.SendInput(1, ref input, Marshal.SizeOf<NativeMethods.INPUT>());
    }
}
