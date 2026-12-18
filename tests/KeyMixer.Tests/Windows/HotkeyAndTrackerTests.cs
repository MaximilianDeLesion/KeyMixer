using KeyMixer.Core.Models;
using KeyMixer.Windows.Services;
using Xunit;

namespace KeyMixer.Tests.Windows;

public sealed class HotkeyAndTrackerTests
{
    [Fact]
    public void HotkeyManager_MatchesDefaultHotkeysWithoutFalsePositives()
    {
        var manager = new HotkeyManager();
        var bindings = AppConfig.CreateDefaultHotkeys();

        Assert.Equal(HotkeyAction.ConvertLastWordOrUndo,
            manager.Match(new KeyPressEvent(0x13, null, KeyModifiers.None, true, false, false, DateTime.UtcNow), bindings));
        Assert.Equal(HotkeyAction.ConvertSelection,
            manager.Match(new KeyPressEvent(0x13, null, KeyModifiers.Shift, true, false, false, DateTime.UtcNow), bindings));
        Assert.Equal(HotkeyAction.SwitchCase,
            manager.Match(new KeyPressEvent(0x13, null, KeyModifiers.Alt, true, false, false, DateTime.UtcNow), bindings));
        Assert.Equal(HotkeyAction.Transliterate,
            manager.Match(new KeyPressEvent(0x91, null, KeyModifiers.Alt, true, false, false, DateTime.UtcNow), bindings));
        Assert.Equal(HotkeyAction.PastePlainText,
            manager.Match(new KeyPressEvent(0x56, 'v', KeyModifiers.Control | KeyModifiers.Alt, true, false, false, DateTime.UtcNow), bindings));

        Assert.Null(manager.Match(new KeyPressEvent(0x41, 'a', KeyModifiers.None, true, false, false, DateTime.UtcNow), bindings));
        Assert.Null(manager.Match(new KeyPressEvent(0x13, null, KeyModifiers.None, false, false, false, DateTime.UtcNow), bindings));
    }

    [Fact]
    public void PerWindowLayoutTracker_RemembersByHandleAndProcess()
    {
        var tracker = new PerWindowLayoutTracker();
        tracker.RecordLayout(100, "notepad.exe", KeyboardLayout.Ru);
        tracker.RecordLayout(200, "code.exe", KeyboardLayout.En);

        Assert.Equal(KeyboardLayout.Ru, tracker.GetRememberedLayout(100, "notepad.exe"));
        Assert.Equal(KeyboardLayout.En, tracker.GetRememberedLayout(200, "code.exe"));
        Assert.Equal(KeyboardLayout.En, tracker.GetRememberedLayout(300, "code.exe"));
        Assert.Null(tracker.GetRememberedLayout(400, "unknown.exe"));
    }
}
