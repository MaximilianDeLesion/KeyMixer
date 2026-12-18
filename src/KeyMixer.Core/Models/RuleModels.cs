namespace KeyMixer.Core.Models;

public sealed class SwitchRule
{
    public string Pattern { get; set; } = string.Empty;
    public SwitchRuleMode Mode { get; set; } = SwitchRuleMode.NeverSwitch;
    public RuleMatchType MatchType { get; set; } = RuleMatchType.Exact;
    public bool CaseSensitive { get; set; }
    public bool Enabled { get; set; } = true;
}

public sealed class AutoReplaceRule
{
    public string Trigger { get; set; } = string.Empty;
    public string Replacement { get; set; } = string.Empty;
    public bool CaseSensitive { get; set; }
    public bool Instant { get; set; }
    public bool Enabled { get; set; } = true;
}

public sealed class AppExclusionRule
{
    public string ProcessName { get; set; } = string.Empty;
    public string? WindowTitleContains { get; set; }
    public bool DisableAutoSwitch { get; set; } = true;
    public bool DisableHotkeys { get; set; }
    public bool DisableDiary { get; set; } = true;
}

public sealed class AppDefaultLayoutRule
{
    public string ProcessName { get; set; } = string.Empty;
    public KeyboardLayout DefaultLayout { get; set; } = KeyboardLayout.En;
}

public sealed class HotkeyBinding
{
    public HotkeyAction Action { get; set; }
    public int VirtualKeyCode { get; set; }
    public KeyModifiers Modifiers { get; set; } = KeyModifiers.None;
    public bool Enabled { get; set; } = true;
}
