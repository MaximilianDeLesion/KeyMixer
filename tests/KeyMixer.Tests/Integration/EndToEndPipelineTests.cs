using KeyMixer.Core.Engine;
using KeyMixer.Core.Interfaces;
using KeyMixer.Core.Models;
using Xunit;

namespace KeyMixer.Tests.Integration;

public sealed class EndToEndPipelineTests
{
    private sealed class FakeHook : IKeyboardHook
    {
        public event EventHandler<KeyPressEvent>? KeyPressed;
        public event EventHandler? MouseClicked;
        public bool SuppressCurrentKey { get; set; }
        public void Start() { }
        public void Stop() { }
        public void Dispose() { }
    }

    private sealed class FakeSim : IInputSimulator
    {
        public List<string> Actions { get; } = [];
        public void SendBackspaces(int count) => Actions.Add($"BS:{count}");
        public void SendText(string text) => Actions.Add($"TXT:{text}");
        public void SendKey(int vk, KeyModifiers mods = KeyModifiers.None) => Actions.Add($"KEY:{mods}+{vk:X2}");
        public void SendLeftArrows(int count) => Actions.Add($"LEFT:{count}");
        public void SwitchLayout(nint hwnd, KeyboardLayout target) => Actions.Add($"LAYOUT:{target}");
        public void SetCapsLock(bool enabled) => Actions.Add($"CAPS:{enabled}");
    }

    private sealed class FakeContext : IWindowContextProvider
    {
        public WindowContext Current { get; set; } = new(1, "notepad.exe", "Draft", false, KeyboardLayout.En);
        public WindowContext GetActiveWindowContext() => Current;
        public (int X, int Y)? GetCaretOrCursorScreenPosition() => (10, 10);
    }

    private sealed class FakeClipboard : IClipboardService
    {
        public event EventHandler<string>? ClipboardTextChanged;
        public string? Value { get; set; }
        public void StartMonitoring() { }
        public void StopMonitoring() { }
        public string? GetText() => Value;
        public void SetText(string text)
        {
            Value = text;
            ClipboardTextChanged?.Invoke(this, text);
        }
        public object? BackupData() => Value;
        public void RestoreData(object? backup) => Value = backup as string;
        public void Dispose() { }
    }

    private sealed class FakeSound : ISoundService
    {
        public List<SoundEventType> Events { get; } = [];
        public void Play(SoundEventType eventType) => Events.Add(eventType);
    }

    private static KeyPressEvent Key(char ch, int vk = 0) =>
        new(vk == 0 ? char.ToUpperInvariant(ch) : vk, ch, KeyModifiers.None, true, false, false, DateTime.UtcNow);

    [Fact]
    public void FullScenario_AutoSwitch_Undo_AutoReplace_NumberToWords_DiaryAndClipboard()
    {
        var config = new AppConfig
        {
            DiaryEnabled = true,
            AutoLearnUndoThreshold = 2
        };
        config.AutoReplaceRules.Add(new AutoReplaceRule
        {
            Trigger = "пп",
            Replacement = "Привет!",
            CaseSensitive = false,
            Instant = false
        });

        var hook = new FakeHook();
        var sim = new FakeSim();
        var ctx = new FakeContext();
        var clip = new FakeClipboard { Value = "initial-clip" };
        var sound = new FakeSound();

        using var engine = new KeyMixerEngine(config, hook, sim, ctx, clip, sound);
        engine.Start();

        // 1. Auto-switch ghbdtn -> привет
        foreach (var ch in "ghbdtn") engine.HandleKeyPress(Key(ch));
        engine.HandleKeyPress(Key(' ', 0x20));
        Assert.Contains("LAYOUT:Ru", sim.Actions);
        Assert.Contains(sim.Actions, a => a.StartsWith("TXT:привет"));

        // 2. Undo auto-switch
        engine.ExecuteAction(HotkeyAction.ConvertLastWordOrUndo);
        Assert.Contains(sim.Actions, a => a.StartsWith("TXT:ghbdtn"));

        // 3. Auto-replace пп -> Привет!
        sim.Actions.Clear();
        ctx.Current = ctx.Current with { CurrentLayout = KeyboardLayout.Ru };
        foreach (var ch in "пп") engine.HandleKeyPress(Key(ch));
        engine.HandleKeyPress(Key(' ', 0x20));
        Assert.Contains(sim.Actions, a => a.StartsWith("TXT:Привет!"));

        // 4. Number to words on clipboard selection
        clip.SetText("1250");
        engine.ExecuteAction(HotkeyAction.NumberToWords);
        Assert.Equal("1250", clip.Value); // restored after paste

        // 5. Password field must not log to diary
        ctx.Current = new(2, "chrome.exe", "Login", IsPasswordField: true, KeyboardLayout.En);
        foreach (var ch in "secret") engine.HandleKeyPress(Key(ch));
        Assert.DoesNotContain(engine.Diary.Search(), e => e.Text.Contains("secret", StringComparison.OrdinalIgnoreCase));
    }
}
