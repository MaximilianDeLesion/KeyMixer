using KeyMixer.Core.Clipboard;
using KeyMixer.Core.Diary;
using KeyMixer.Core.Engine;
using KeyMixer.Core.Interfaces;
using KeyMixer.Core.Models;
using Xunit;

namespace KeyMixer.Tests.Engine;

public sealed class KeyMixerEngineTests
{
    private sealed class FakeKeyboardHook : IKeyboardHook
    {
        public event EventHandler<KeyPressEvent>? KeyPressed;
        public event EventHandler? MouseClicked;
        public bool SuppressCurrentKey { get; set; }
        public void Start() { }
        public void Stop() { }
        public void Dispose() { }
        public void RaiseKey(KeyPressEvent e) => KeyPressed?.Invoke(this, e);
        public void RaiseMouse() => MouseClicked?.Invoke(this, EventArgs.Empty);
    }

    private sealed class FakeInputSimulator : IInputSimulator
    {
        public List<string> Actions { get; } = [];
        public void SendBackspaces(int count) => Actions.Add($"BS:{count}");
        public void SendText(string text) => Actions.Add($"TXT:{text}");
        public void SendKey(int vk, KeyModifiers mods = KeyModifiers.None) => Actions.Add($"KEY:{mods}+{vk:X2}");
        public void SendLeftArrows(int count) => Actions.Add($"LEFT:{count}");
        public void SwitchLayout(nint hwnd, KeyboardLayout target) => Actions.Add($"LAYOUT:{target}");
        public void SetCapsLock(bool enabled) => Actions.Add($"CAPS:{enabled}");
    }

    private sealed class FakeWindowContextProvider : IWindowContextProvider
    {
        public WindowContext Context { get; set; } = new(1, "notepad.exe", "Untitled", false, KeyboardLayout.En);
        public WindowContext GetActiveWindowContext() => Context;
        public (int X, int Y)? GetCaretOrCursorScreenPosition() => (100, 100);
    }

    private sealed class FakeClipboardService : IClipboardService
    {
        public event EventHandler<string>? ClipboardTextChanged;
        public string? CurrentText { get; set; }
        public List<string> SetTextHistory { get; } = [];
        public void StartMonitoring() { }
        public void StopMonitoring() { }
        public string? GetText() => CurrentText;
        public void SetText(string text)
        {
            CurrentText = text;
            SetTextHistory.Add(text);
            ClipboardTextChanged?.Invoke(this, text);
        }
        public object? BackupData() => CurrentText;
        public void RestoreData(object? backup) => CurrentText = backup as string;
        public void Dispose() { }
    }

    private sealed class FakeSoundService : ISoundService
    {
        public List<SoundEventType> Played { get; } = [];
        public void Play(SoundEventType eventType) => Played.Add(eventType);
    }

    private static KeyPressEvent CharKey(char ch, KeyModifiers mods = KeyModifiers.None, int vk = 0) =>
        new(vk == 0 ? char.ToUpperInvariant(ch) : vk, ch, mods, true, false, false, DateTime.UtcNow);

    [Fact]
    public void TypingWrongLayoutAndSpace_AutoSwitchesWord()
    {
        var config = new AppConfig();
        var hook = new FakeKeyboardHook();
        var sim = new FakeInputSimulator();
        var ctx = new FakeWindowContextProvider();
        var clip = new FakeClipboardService();
        var sound = new FakeSoundService();
        using var engine = new KeyMixerEngine(config, hook, sim, ctx, clip, sound);

        foreach (var c in "ghbdtn")
            engine.HandleKeyPress(CharKey(c));
        engine.HandleKeyPress(CharKey(' ', vk: 0x20));

        Assert.Contains("BS:6", sim.Actions);
        Assert.Contains("LAYOUT:Ru", sim.Actions);
        Assert.Contains(sim.Actions, a => a.StartsWith("TXT:привет"));
        Assert.Contains(SoundEventType.AutoSwitch, sound.Played);
    }

    [Fact]
    public void PauseAfterAutoSwitch_UndoesAndSecondUndoLearnsRule()
    {
        var config = new AppConfig { AutoLearnUndoThreshold = 2 };
        var hook = new FakeKeyboardHook();
        var sim = new FakeInputSimulator();
        var ctx = new FakeWindowContextProvider();
        var clip = new FakeClipboardService();
        var sound = new FakeSoundService();
        using var engine = new KeyMixerEngine(config, hook, sim, ctx, clip, sound);

        foreach (var c in "ghbdtn")
            engine.HandleKeyPress(CharKey(c));
        engine.HandleKeyPress(CharKey(' ', vk: 0x20));

        engine.ExecuteAction(HotkeyAction.ConvertLastWordOrUndo);
        Assert.Contains(sim.Actions, a => a.StartsWith("TXT:ghbdtn"));
        Assert.DoesNotContain(config.SwitchRules, r => r.Pattern.Equals("ghbdtn", StringComparison.OrdinalIgnoreCase));

        sim.Actions.Clear();
        ctx.Context = ctx.Context with { CurrentLayout = KeyboardLayout.En };
        foreach (var c in "ghbdtn")
            engine.HandleKeyPress(CharKey(c));
        engine.HandleKeyPress(CharKey(' ', vk: 0x20));
        engine.ExecuteAction(HotkeyAction.ConvertLastWordOrUndo);

        Assert.Contains(config.SwitchRules, r =>
            r.Pattern.Equals("ghbdtn", StringComparison.OrdinalIgnoreCase) &&
            r.Mode == SwitchRuleMode.NeverSwitch);
    }

    [Fact]
    public void ExcludedProcessAndPasswordField_DoNotSwitchOrLogDiary()
    {
        var config = new AppConfig { DiaryEnabled = true };
        var hook = new FakeKeyboardHook();
        var sim = new FakeInputSimulator();
        var ctx = new FakeWindowContextProvider
        {
            Context = new(2, "keepass.exe", "Vault", false, KeyboardLayout.En)
        };
        var clip = new FakeClipboardService();
        var sound = new FakeSoundService();
        using var engine = new KeyMixerEngine(config, hook, sim, ctx, clip, sound);

        foreach (var c in "ghbdtn")
            engine.HandleKeyPress(CharKey(c));
        engine.HandleKeyPress(CharKey(' ', vk: 0x20));
        Assert.Empty(sim.Actions);
        Assert.Empty(engine.Diary.Search());

        ctx.Context = new(3, "chrome.exe", "Login", IsPasswordField: true, KeyboardLayout.En);
        foreach (var c in "ghbdtn")
            engine.HandleKeyPress(CharKey(c));
        engine.HandleKeyPress(CharKey(' ', vk: 0x20));
        Assert.Empty(sim.Actions);
        Assert.Empty(engine.Diary.Search());
    }

    [Fact]
    public void HotkeyPress_ConvertSelection_SuppressesKeyAndConvertsSelectedText()
    {
        var config = new AppConfig();
        var convertBinding = config.Hotkeys.First(h => h.Action == HotkeyAction.ConvertSelection);
        convertBinding.Modifiers = KeyModifiers.Shift | KeyModifiers.Control;
        convertBinding.VirtualKeyCode = 0x20;
        convertBinding.Enabled = true;

        var hook = new FakeKeyboardHook();
        var sim = new FakeInputSimulator();
        var ctx = new FakeWindowContextProvider
        {
            Context = new(1, "notepad.exe", "Untitled", false, KeyboardLayout.Ru)
        };
        var clip = new FakeClipboardService { CurrentText = "ghbdtn" };
        var sound = new FakeSoundService();
        using var engine = new KeyMixerEngine(config, hook, sim, ctx, clip, sound);
        engine.Start();

        hook.RaiseKey(new KeyPressEvent(0x20, null, KeyModifiers.Shift | KeyModifiers.Control, true, false, false, DateTime.UtcNow));

        Assert.True(hook.SuppressCurrentKey);
        Assert.Contains("KEY:Control+43", sim.Actions);
        Assert.Contains("KEY:Control+56", sim.Actions);
        Assert.Contains("LAYOUT:Ru", sim.Actions);
        Assert.Contains("привет", clip.SetTextHistory);
        Assert.Equal("ghbdtn", clip.CurrentText);
        Assert.Contains(SoundEventType.ManualConvert, sound.Played);
    }

    [Fact]
    public void ConvertSelection_InfersTargetLayoutFromSelectedTextBeforeWindowLayout()
    {
        var config = new AppConfig();
        var hook = new FakeKeyboardHook();
        var sim = new FakeInputSimulator();
        var ctx = new FakeWindowContextProvider
        {
            Context = new(1, "notepad.exe", "Untitled", false, KeyboardLayout.Ru)
        };
        var clip = new FakeClipboardService { CurrentText = "ghbdtn" };
        var sound = new FakeSoundService();
        using var engine = new KeyMixerEngine(config, hook, sim, ctx, clip, sound);

        engine.ExecuteAction(HotkeyAction.ConvertSelection);
        Assert.Contains("привет", clip.SetTextHistory);
        Assert.Contains("LAYOUT:Ru", sim.Actions);

        sim.Actions.Clear();
        clip.SetTextHistory.Clear();
        ctx.Context = ctx.Context with { CurrentLayout = KeyboardLayout.En };
        clip.CurrentText = "привет";

        engine.ExecuteAction(HotkeyAction.ConvertSelection);
        Assert.Contains("ghbdtn", clip.SetTextHistory);
        Assert.Contains("LAYOUT:En", sim.Actions);
    }

    [Fact]
    public void HotkeyPress_DisabledOrExcluded_DoesNotTriggerConvertSelection()
    {
        var config = new AppConfig();
        var convertBinding = config.Hotkeys.First(h => h.Action == HotkeyAction.ConvertSelection);
        convertBinding.Modifiers = KeyModifiers.Shift | KeyModifiers.Control;
        convertBinding.VirtualKeyCode = 0x20;
        convertBinding.Enabled = false;

        var hook = new FakeKeyboardHook();
        var sim = new FakeInputSimulator();
        var ctx = new FakeWindowContextProvider
        {
            Context = new(1, "notepad.exe", "Untitled", false, KeyboardLayout.En)
        };
        var clip = new FakeClipboardService { CurrentText = "ghbdtn" };
        var sound = new FakeSoundService();
        using var engine = new KeyMixerEngine(config, hook, sim, ctx, clip, sound);
        engine.Start();

        hook.RaiseKey(new KeyPressEvent(0x20, null, KeyModifiers.Shift | KeyModifiers.Control, true, false, false, DateTime.UtcNow));
        Assert.False(hook.SuppressCurrentKey);
        Assert.Empty(sim.Actions);

        convertBinding.Enabled = true;
        config.AppExclusions.Add(new AppExclusionRule
        {
            ProcessName = "notepad.exe",
            DisableHotkeys = true
        });

        hook.RaiseKey(new KeyPressEvent(0x20, null, KeyModifiers.Shift | KeyModifiers.Control, true, false, false, DateTime.UtcNow));
        Assert.False(hook.SuppressCurrentKey);
        Assert.Empty(sim.Actions);
    }

    [Fact]
    public void ConvertLastWord_AlsoConvertsTrailingPunctuationDelimiter()
    {
        var config = new AppConfig { AutoSwitchEnabled = false };
        var hook = new FakeKeyboardHook();
        var sim = new FakeInputSimulator();
        var ctx = new FakeWindowContextProvider
        {
            Context = new(1, "notepad.exe", "Untitled", false, KeyboardLayout.En)
        };
        var clip = new FakeClipboardService();
        var sound = new FakeSoundService();
        using var engine = new KeyMixerEngine(config, hook, sim, ctx, clip, sound);

        foreach (var c in "rfr")
            engine.HandleKeyPress(CharKey(c));
        engine.HandleKeyPress(CharKey('&', KeyModifiers.Shift, vk: 0x37));

        engine.ExecuteAction(HotkeyAction.ConvertLastWordOrUndo);

        Assert.Contains("BS:4", sim.Actions);
        Assert.Contains("LAYOUT:Ru", sim.Actions);
        Assert.Contains("TXT:как?", sim.Actions);
    }
}
