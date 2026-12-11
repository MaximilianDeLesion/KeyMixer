using System.Runtime.InteropServices;
using KeyMixer.Native;

namespace KeyMixer.Services;

/// <summary>Разбор строки горячей клавиши вида «Ctrl+Shift+V», «Ctrl+Shift» или «F9».</summary>
public static class HotkeyParser
{
    /// <summary>
    /// Разбирает строку горячей клавиши.
    /// Для сочетаний только из модификаторов (например «Ctrl+Shift») vk будет равен 0 —
    /// такие сочетания регистрируются через ModifierComboMonitor, а не RegisterHotKey.
    /// </summary>
    public static bool TryParse(string input, out uint modifiers, out uint vk)
    {
        modifiers = 0;
        vk = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var parts = input.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return false;

        // Сочетание только из модификаторов: нужно минимум два (одиночный модификатор
        // нажат постоянно и годиться в горячие клавиши не может).
        if (parts.All(p => TryGetModifierBit(p, out _)))
        {
            foreach (var part in parts)
            {
                if (!TryGetModifierBit(part, out uint bit)) return false;
                modifiers |= bit;
            }
            return BitCount(modifiers) >= 2;
        }

        string keyPart = parts[^1];
        foreach (var part in parts[..^1])
        {
            if (!TryGetModifierBit(part, out uint bit)) return false;
            modifiers |= bit;
        }

        if (!TryParseKey(keyPart, out vk)) return false;

        // Одиночная клавиша без модификаторов разрешена только для F1–F24 и Pause:
        // иначе горячая клавиша срабатывала бы при обычном наборе текста.
        if (modifiers == 0 && (vk < 0x70 || vk > 0x87) && vk != 0x13) return false;

        return true;
    }

    private static bool TryGetModifierBit(string part, out uint bit)
    {
        switch (part.ToLowerInvariant())
        {
            case "ctrl" or "control": bit = NativeMethods.MOD_CONTROL; return true;
            case "alt": bit = NativeMethods.MOD_ALT; return true;
            case "shift": bit = NativeMethods.MOD_SHIFT; return true;
            case "win" or "windows" or "super": bit = NativeMethods.MOD_WIN; return true;
            default: bit = 0; return false;
        }
    }

    private static int BitCount(uint mask)
    {
        int count = 0;
        while (mask != 0) { count += (int)(mask & 1); mask >>= 1; }
        return count;
    }

    private static readonly Dictionary<string, uint> SpecialKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["space"] = 0x20, ["enter"] = 0x0D, ["tab"] = 0x09, ["esc"] = 0x1B,
        ["backspace"] = 0x08, ["delete"] = 0x2E, ["insert"] = 0x2D,
        ["home"] = 0x24, ["end"] = 0x23, ["pageup"] = 0x21, ["pagedown"] = 0x22,
        ["up"] = 0x26, ["down"] = 0x28, ["left"] = 0x25, ["right"] = 0x27,
        ["pause"] = 0x13,
    };

    private static bool TryParseKey(string key, out uint vk)
    {
        vk = 0;
        if (key.Length == 1)
        {
            char c = char.ToUpperInvariant(key[0]);
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                vk = c;
                return true;
            }
            return false;
        }

        if (SpecialKeys.TryGetValue(key, out vk)) return true;

        // Цифровой блок: Num0–Num9 (VK 0x60–0x69).
        if (key.Length >= 4 && key.StartsWith("num", StringComparison.OrdinalIgnoreCase)
            && key[3] is >= '0' and <= '9')
        {
            vk = (uint)(0x60 + (key[3] - '0'));
            return true;
        }

        if (key.Length >= 2 && key[0] == 'F' && int.TryParse(key[1..], out int n) && n is >= 1 and <= 24)
        {
            vk = (uint)(0x70 + n - 1);
            return true;
        }

        return false;
    }
}

/// <summary>Регистрация глобальных горячих клавиш.</summary>
public class HotkeyManager
{
    public const int IdToggleLayout = 1;
    public const int IdClipboard = 2;
    public const int IdConvertSelection = 3;

    private readonly NativeMessageWindow _window;
    private readonly ModifierComboMonitor _modifierMonitor = new();
    private readonly List<int> _registeredIds = new();

    public event Action<int>? Pressed;

    public HotkeyManager(NativeMessageWindow window)
    {
        _window = window;
        _window.HotkeyPressed += OnHotkey;
        _modifierMonitor.ComboPressed += OnModifierCombo;
    }

    private void OnHotkey(int id) => Pressed?.Invoke(id);

    private void OnModifierCombo(int id) => Pressed?.Invoke(id);

    public bool Register(int id, string hotkeyString, out string error)
    {
        Unregister(id);
        error = "";

        if (!HotkeyParser.TryParse(hotkeyString, out uint mods, out uint vk))
        {
            error = "неверный формат (примеры: Ctrl+Shift+V, Ctrl+Shift, F9)";
            return false;
        }

        if (vk == 0)
        {
            // Сочетание только из модификаторов — через клавиатурный хук.
            try
            {
                _modifierMonitor.Start();
                _modifierMonitor.SetCombo(id, mods);
                _registeredIds.Add(id);
                DebugLog.Write($"hotkey: id={id} '{hotkeyString}' -> monitor (mods=0x{mods:X})");
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        if (!NativeMethods.RegisterHotKey(_window.Handle, id, mods, vk))
        {
            error = new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message;
            DebugLog.Write($"hotkey: id={id} '{hotkeyString}' -> RegisterHotKey ОШИБКА: {error}");
            return false;
        }

        _registeredIds.Add(id);
        DebugLog.Write($"hotkey: id={id} '{hotkeyString}' -> RegisterHotKey OK (mods=0x{mods:X} vk=0x{vk:X2})");
        return true;
    }

    public void Unregister(int id)
    {
        NativeMethods.UnregisterHotKey(_window.Handle, id);
        _modifierMonitor.RemoveCombo(id);
        _registeredIds.Remove(id);
    }

    public void UnregisterAll()
    {
        foreach (var id in _registeredIds.ToList())
            Unregister(id);
    }

    public void Dispose()
    {
        UnregisterAll();
        _modifierMonitor.Dispose();
    }
}