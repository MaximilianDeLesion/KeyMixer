using System.Runtime.InteropServices;
using System.Text;
using KeyMixer.Native;

namespace KeyMixer.Services;

/// <summary>
/// Низкоуровневый клавиатурный хук (WH_KEYBOARD_LL).
/// Накапливает набираемое «слово» и при его завершении (пробел/знак препинания/Enter)
/// решает: заменить по правилам, переключить раскладку или запомнить слово.
/// </summary>
public class KeyboardHook : IDisposable
{
    private readonly NativeMethods.LowLevelKeyboardProc _proc;
    private IntPtr _hookId;

    private readonly StringBuilder _buffer = new();
    private readonly object _bufferLock = new();

    private readonly LayoutManager _layout;
    private readonly WordAnalyzer _analyzer;
    private readonly AutoReplacer _replacer;
    private readonly Func<AppSettings> _settings;

    // Символы, завершающие слово.
    private static readonly HashSet<char> WordDelimiters = new(" .,;:!?-");
    // Символы, сбрасывающие буфер (открывающие скобки и т.п.).
    private static readonly HashSet<char> ResetChars = new("([{");

    // Виртуальные коды модификаторов.
    private static readonly HashSet<int> ModifierKeys =
        new() { 0x11, 0x12, 0xA0, 0xA1, 0xA2, 0xA3, 0x5B, 0x5C }; // Ctrl, Alt, Win

    public KeyboardHook(LayoutManager layout, WordAnalyzer analyzer, AutoReplacer replacer, Func<AppSettings> settings)
    {
        _layout = layout;
        _analyzer = analyzer;
        _replacer = replacer;
        _settings = settings;
        _proc = HookCallback;
    }

    public void Start()
    {
        if (_hookId != IntPtr.Zero) return;
        _hookId = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL, _proc,
            NativeMethods.GetModuleHandle(null), 0);

        if (_hookId == IntPtr.Zero)
        {
            var err = new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            DebugLog.Write($"keyboard-hook: ОШИБКА установки хука: {err.Message}");
            throw new InvalidOperationException($"Не удалось установить клавиатурный хук: {err.Message}");
        }
        DebugLog.Write($"keyboard-hook: хук установлен id={_hookId}");
    }

    public void Stop()
    {
        if (_hookId != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
        }
    }

    /// <summary>Сбрасывает накопленное слово (при смене окна, переключении раскладки и т.п.).</summary>
    public void ResetBuffer()
    {
        lock (_bufferLock) _buffer.Clear();
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode == NativeMethods.HC_ACTION)
        {
            int msg = (int)wParam;
            if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
            {
                try { HandleKeyDown(lParam); }
                catch { /* хук никогда не должен ломать цепочку ввода */ }
            }
        }
        return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    private void HandleKeyDown(IntPtr lParam)
    {
        if (LayoutManager.IsInjecting) return; // игнорируем собственный эмулированный ввод

        var info = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
        int vk = (int)info.vkCode;
        DebugLog.Write($"hook: down vk=0x{vk:X2} scan=0x{info.scanCode:X2} flags=0x{info.flags:X2}");

        if (ModifierKeys.Contains(vk))
        {
            ResetBuffer();
            return;
        }

        // Системные сочетания с Ctrl/Alt не трогаем.
        bool ctrl = (NativeMethods.GetKeyState(0x11) & 0x8000) != 0;
        bool alt = (NativeMethods.GetKeyState(0x12) & 0x8000) != 0;
        if (ctrl || alt)
        {
            ResetBuffer();
            return;
        }

        IntPtr hkl = _layout.GetForegroundKeyboardLayout();
        string lang = LayoutManager.GetLanguageFromLayout(hkl);

        // В WH_KEYBOARD_LL GetKeyboardState не отражает Shift/CapsLock активного окна,
        // поэтому заполняем состояние модификаторов вручную через GetKeyState.
        byte[] state = new byte[256];
        if ((NativeMethods.GetKeyState(0x10) & 0x8000) != 0) state[0x10] = 0x80;
        if ((NativeMethods.GetKeyState(0xA0) & 0x8000) != 0) state[0xA0] = 0x80;
        if ((NativeMethods.GetKeyState(0xA1) & 0x8000) != 0) state[0xA1] = 0x80;
        if ((NativeMethods.GetKeyState(0x14) & 0x0001) != 0) state[0x14] = 0x01;

        var sb = new StringBuilder(4);
        int res = NativeMethods.ToUnicodeEx((uint)vk, (uint)info.scanCode, state, sb, 4, 0, hkl);
        if (res <= 0) return;
        char ch = sb[0];

        if (char.IsLetter(ch) || (lang == "en" && LayoutConverter.IsEnKeyForRuLetter(ch)))
        {
            lock (_bufferLock) _buffer.Append(ch);
            return;
        }

        if (vk == 0x08) // Backspace
        {
            lock (_bufferLock)
                if (_buffer.Length > 0)
                    _buffer.Remove(_buffer.Length - 1, 1);
            return;
        }

        if (WordDelimiters.Contains(ch) || vk == 0x0D || vk == 0x09) // завершили слово
        {
            string word;
            lock (_bufferLock)
            {
                word = _buffer.ToString();
                _buffer.Clear();
            }
            if (word.Length > 0) ProcessWord(word, lang);
            return;
        }

        if (ResetChars.Contains(ch))
        {
            ResetBuffer();
            return;
        }

        // Цифры и прочие символы продолжаем считать частью слова.
        if (!char.IsControl(ch))
        {
            lock (_bufferLock) _buffer.Append(ch);
        }
    }

    private void ProcessWord(string word, string lang)
    {
        var settings = _settings();
        DebugLog.Write($"hook: слово '{word}' (раскладка={lang})");

        // 1. Пользовательские автозамены.
        if (settings.AutoReplacementsEnabled && _replacer.TryGetReplacement(word, out var replacement))
        {
            DebugLog.Write($"hook: автозамена -> '{replacement}'");
            _layout.SendBackspace(word.Length);
            _layout.SendText(replacement);
            return;
        }

        if (!settings.AutoSwitchEnabled) { DebugLog.Write("hook: автосwitch выключен"); return; }

        // 2. Анализ раскладки (сначала целиком, затем без завершающей пунктуации вроде "," или ".").
        if (TrySwitchWord(word, "", lang)) return;

        int end = word.Length;
        while (end > 0 && WordDelimiters.Contains(word[end - 1]))
            end--;
        if (end > 0 && end < word.Length)
        {
            string stem = word[..end];
            string trailing = word[end..];
            if (TrySwitchWord(stem, trailing, lang)) return;
        }

        // 3. Обучение: запоминаем незнакомое слово текущего языка.
        if (settings.LearnWords)
            _analyzer.LearnWord(end > 0 ? word[..end] : word, lang);
    }

    private bool TrySwitchWord(string word, string trailing, string lang)
    {
        bool shouldSwitch = _analyzer.ShouldSwitch(word, lang);
        DebugLog.Write($"hook: ShouldSwitch('{word}')={shouldSwitch}");
        if (!shouldSwitch) return false;

        string converted = _analyzer.ConvertWord(word, lang) + trailing;
        _layout.SendBackspace(word.Length + trailing.Length);
        _layout.ToggleLayout();
        _layout.SendText(converted);
        return true;
    }

    public void Dispose() => Stop();
}
