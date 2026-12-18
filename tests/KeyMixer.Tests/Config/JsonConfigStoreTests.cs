using KeyMixer.Core.Config;
using KeyMixer.Core.Models;
using Xunit;

namespace KeyMixer.Tests.Config;

public sealed class JsonConfigStoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _configPath;

    public JsonConfigStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"KeyMixerTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _configPath = Path.Combine(_tempDir, "config.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaultConfigWithDefaultHotkeys()
    {
        var store = new JsonConfigStore(_configPath);

        var config = store.Load();

        Assert.True(config.AutoSwitchEnabled);
        Assert.Equal(30, config.ClipboardHistoryLimit);
        Assert.Contains(config.Hotkeys, h => h.Action == HotkeyAction.ConvertLastWordOrUndo && h.VirtualKeyCode == 0x13 && h.Modifiers == KeyModifiers.None);
        Assert.Contains(config.Hotkeys, h => h.Action == HotkeyAction.ConvertSelection && h.VirtualKeyCode == 0x13 && h.Modifiers == KeyModifiers.Shift);
        Assert.Contains(config.Hotkeys, h => h.Action == HotkeyAction.SwitchCase && h.VirtualKeyCode == 0x13 && h.Modifiers == KeyModifiers.Alt);
        Assert.Contains(config.Hotkeys, h => h.Action == HotkeyAction.Transliterate && h.VirtualKeyCode == 0x91 && h.Modifiers == KeyModifiers.Alt);
        Assert.Contains(config.Hotkeys, h => h.Action == HotkeyAction.PastePlainText && h.VirtualKeyCode == 0x56 && h.Modifiers == (KeyModifiers.Control | KeyModifiers.Alt));
    }

    [Fact]
    public void SaveAndLoad_RoundTrip_PreservesRulesAndExclusions()
    {
        var store = new JsonConfigStore(_configPath);
        var original = new AppConfig
        {
            ProfileName = "Work",
            DiaryEnabled = true,
            AutoLearnUndoThreshold = 3
        };
        original.SwitchRules.Add(new SwitchRule { Pattern = "linux", Mode = SwitchRuleMode.AlwaysEn, MatchType = RuleMatchType.Exact });
        original.AutoReplaceRules.Add(new AutoReplaceRule { Trigger = "адр", Replacement = "г. Москва", Instant = false });
        original.AppExclusions.Add(new AppExclusionRule { ProcessName = "code.exe", DisableAutoSwitch = true });

        store.Save(original);
        var loaded = store.Load();

        Assert.Equal("Work", loaded.ProfileName);
        Assert.True(loaded.DiaryEnabled);
        Assert.Equal(3, loaded.AutoLearnUndoThreshold);
        Assert.Contains(loaded.SwitchRules, r => r.Pattern == "linux" && r.Mode == SwitchRuleMode.AlwaysEn);
        Assert.Contains(loaded.AutoReplaceRules, r => r.Trigger == "адр" && r.Replacement == "г. Москва");
        Assert.Contains(loaded.AppExclusions, e => e.ProcessName == "code.exe");
    }
}
