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

        ActivateLayoutInForeground(target);
        DebugLog.Write($"toggle: fg={fg} tid={tid} cur={GetLanguageFromLayout(current)} target={GetLanguageFromLayout(target)}");
    }

    /// <summary>Переключает раскладку активного окна на указанный язык ("ru" или "en").</summary>
    public void SwitchToLanguage(string lang)
    {
        IntPtr target = lang == "ru" ? _ruLayout : lang == "en" ? _enLayout : IntPtr.Zero;
        if (target != IntPtr.Zero)
            ActivateLayoutInForeground(target);
    }

    /// <summary>Активирует конкретную раскладку в активном окне.</summary>
    public void ActivateLayoutInForeground(IntPtr hkl)
    {
        if (hkl == IntPtr.Zero) return;
        IntPtr fg = NativeMethods.GetForegroundWindow();
        if (fg == IntPtr.Zero) return;

        uint tid = NativeMethods.GetWindowThreadProcessId(fg, out _);
        var gti = new NativeMethods.GUITHREADINFO { cbSize = Marshal.SizeOf<NativeMethods.GUITHREADINFO>() };
        IntPtr targetHwnd = NativeMethods.GetGUIThreadInfo(tid, ref gti) && gti.hwndFocus != IntPtr.Zero
            ? gti.hwndFocus
            : fg;

        NativeMethods.PostMessage(targetHwnd, NativeMethods.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);
        if (targetHwnd != fg)
            NativeMethods.PostMessage(fg, NativeMethods.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);

        // Если окно (например, UWP/WinUI/Chromium) проигнорировало WM_INPUTLANGCHANGEREQUEST,
        // переключаем через системное сочетание Win+Space (работает при 2 раскладках).
        Thread.Sleep(25);
        IntPtr now = NativeMethods.GetKeyboardLayout(tid);
        if ((now.ToInt32() & 0xFFFF) != (hkl.ToInt32() & 0xFFFF))
            SendWinSpace();
    }

    private void SendWinSpace()
    {
        IsInjecting = true;
        try
        {
            var inputs = new[]
            {
                CreateVirtualKeyInput(0x5B, keyUp: false), // LWin down
                CreateVirtualKeyInput(0x20, keyUp: false), // Space down
                CreateVirtualKeyInput(0x20, keyUp: true),  // Space up
                CreateVirtualKeyInput(0x5B, keyUp: true),  // LWin up
            };
            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
        }
        finally
        {
            IsInjecting = false;
        }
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
        if (string.IsNullOrEmpty(text)) return;
        IsInjecting = true;
        try
        {
            var inputs = new NativeMethods.INPUT[text.Length * 2];
            int idx = 0;
            foreach (char c in text)
            {
                inputs[idx++] = CreateUnicodeInput(c, keyUp: false);
                inputs[idx++] = CreateUnicodeInput(c, keyUp: true);
            }
            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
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
            var inputs = new NativeMethods.INPUT[count * 2];
            int idx = 0;
            for (int i = 0; i < count; i++)
            {
                inputs[idx++] = CreateVirtualKeyInput(0x08, keyUp: false);
                inputs[idx++] = CreateVirtualKeyInput(0x08, keyUp: true);
            }
            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
        }
        finally
        {
            IsInjecting = false;
        }
    }

    /// <summary>Отпускает зажатые клавиши-модификаторы (перед эмуляцией Ctrl+C / Ctrl+V).</summary>
    public void ReleaseModifiers()
    {
        int[] modVks = { 0x10, 0xA0, 0xA1, 0x11, 0xA2, 0xA3, 0x12, 0xA4, 0xA5, 0x5B, 0x5C };
        var list = new List<NativeMethods.INPUT>();
        foreach (int vk in modVks)
        {
            if ((NativeMethods.GetAsyncKeyState(vk) & 0x8000) != 0)
                list.Add(CreateVirtualKeyInput((ushort)vk, keyUp: true));
        }
        if (list.Count == 0) return;
        IsInjecting = true;
        try
        {
            var arr = list.ToArray();
            NativeMethods.SendInput((uint)arr.Length, arr, Marshal.SizeOf<NativeMethods.INPUT>());
        }
        finally
        {
            IsInjecting = false;
        }
    }

    /// <summary>Копирует выделение в буфер обмена: Ctrl+C.</summary>
    public void SendCopy() => SendCtrlCombo(0x43); // C

    /// <summary>Вставляет буфер обмена: Ctrl+V.</summary>
    public void SendPaste() => SendCtrlCombo(0x56); // V

    private void SendCtrlCombo(ushort vk)
    {
        IsInjecting = true;
        try
        {
            var inputs = new[]
            {
                CreateVirtualKeyInput(0x11, keyUp: false), // Ctrl down
                CreateVirtualKeyInput(vk, keyUp: false),
                CreateVirtualKeyInput(vk, keyUp: true),
                CreateVirtualKeyInput(0x11, keyUp: true),  // Ctrl up
            };
            NativeMethods.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeMethods.INPUT>());
        }
        finally
        {
            IsInjecting = false;
        }
    }

    private static NativeMethods.INPUT CreateUnicodeInput(char c, bool keyUp) => new()
    {
        type = NativeMethods.INPUT_KEYBOARD,
        U = new NativeMethods.InputUnion
        {
            ki = new NativeMethods.KEYBDINPUT
            {
                wVk = 0,
                wScan = c,
                dwFlags = NativeMethods.KEYEVENTF_UNICODE | (keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0)
            }
        }
    };

    private static NativeMethods.INPUT CreateVirtualKeyInput(ushort vk, bool keyUp) => new()
    {
        type = NativeMethods.INPUT_KEYBOARD,
        U = new NativeMethods.InputUnion
        {
            ki = new NativeMethods.KEYBDINPUT
            {
                wVk = vk,
                wScan = (ushort)NativeMethods.MapVirtualKey(vk, 0),
                dwFlags = (keyUp ? NativeMethods.KEYEVENTF_KEYUP : 0) |
                          (vk is 0x5B or 0x5C ? NativeMethods.KEYEVENTF_EXTENDEDKEY : 0)
            }
        }
    };
}
