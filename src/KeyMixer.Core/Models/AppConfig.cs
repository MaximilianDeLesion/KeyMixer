namespace KeyMixer.Core.Models;

public sealed class AppConfig
{
    public string ProfileName { get; set; } = "Default";
    public bool AutoSwitchEnabled { get; set; } = true;
    public bool SwitchOnDelimiterOnly { get; set; } = true;
    public int AutoLearnUndoThreshold { get; set; } = 2;
    public bool FixDoubleCapitals { get; set; } = true;
    public bool FixAccidentalCapsLock { get; set; } = true;
    public bool AutoTurnOffCapsLock { get; set; } = true;
    public int ClipboardHistoryLimit { get; set; } = 30;
    public bool ClipboardMonitorEnabled { get; set; } = true;
    public bool DiaryEnabled { get; set; }
    public bool FloatingIndicatorEnabled { get; set; }
    public bool PerWindowLayoutEnabled { get; set; } = true;
    public bool SoundsEnabled { get; set; } = true;
    public bool AutostartEnabled { get; set; }
    public KeyboardLayout? StartupDefaultLayout { get; set; }

    public Dictionary<SoundEventType, bool> SoundEvents { get; set; } = new()
    {
        [SoundEventType.AutoSwitch] = true,
        [SoundEventType.ManualConvert] = true,
        [SoundEventType.LayoutChanged] = false,
        [SoundEventType.TypoFix] = true,
        [SoundEventType.KeyPress] = false
    };

    public List<HotkeyBinding> Hotkeys { get; set; } = CreateDefaultHotkeys();
    public List<SwitchRule> SwitchRules { get; set; } = new();
    public List<AutoReplaceRule> AutoReplaceRules { get; set; } = new();
    public List<AppExclusionRule> AppExclusions { get; set; } = CreateDefaultExclusions();
    public List<AppDefaultLayoutRule> AppDefaultLayouts { get; set; } = new();

    public static List<HotkeyBinding> CreateDefaultHotkeys() =>
    [
        new() { Action = HotkeyAction.ConvertLastWordOrUndo, VirtualKeyCode = 0x13, Modifiers = KeyModifiers.None, Enabled = true }, // Pause/Break
        new() { Action = HotkeyAction.ConvertSelection, VirtualKeyCode = 0x13, Modifiers = KeyModifiers.Shift, Enabled = true }, // Shift+Pause
        new() { Action = HotkeyAction.SwitchCase, VirtualKeyCode = 0x13, Modifiers = KeyModifiers.Alt, Enabled = true }, // Alt+Pause
        new() { Action = HotkeyAction.Transliterate, VirtualKeyCode = 0x91, Modifiers = KeyModifiers.Alt, Enabled = true }, // Alt+ScrollLock
        new() { Action = HotkeyAction.PastePlainText, VirtualKeyCode = 0x56, Modifiers = KeyModifiers.Control | KeyModifiers.Alt, Enabled = true } // Ctrl+Alt+V
    ];

    public static List<AppExclusionRule> CreateDefaultExclusions() =>
    [
        new() { ProcessName = "mstsc.exe", DisableAutoSwitch = true, DisableHotkeys = true, DisableDiary = true },
        new() { ProcessName = "keepass.exe", DisableAutoSwitch = true, DisableHotkeys = true, DisableDiary = true },
        new() { ProcessName = "1password.exe", DisableAutoSwitch = true, DisableHotkeys = true, DisableDiary = true },
        new() { ProcessName = "bitwarden.exe", DisableAutoSwitch = true, DisableHotkeys = true, DisableDiary = true }
    ];
}
