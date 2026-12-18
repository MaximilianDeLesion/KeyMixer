using KeyMixer.App.Tray;
using KeyMixer.Core.Models;
using Xunit;

namespace KeyMixer.Tests.App;

public sealed class TrayStateTests
{
    [Fact]
    public void From_ReturnsExpectedBadgeAndTooltip()
    {
        var ru = TrayIndicatorState.From(KeyboardLayout.Ru, isPaused: false);
        Assert.Equal("RU", ru.BadgeText);
        Assert.False(ru.IsPaused);
        Assert.Contains("RU", ru.Tooltip);

        var en = TrayIndicatorState.From(KeyboardLayout.En, isPaused: false);
        Assert.Equal("EN", en.BadgeText);
        Assert.False(en.IsPaused);

        var paused = TrayIndicatorState.From(KeyboardLayout.Ru, isPaused: true);
        Assert.Equal("||", paused.BadgeText);
        Assert.True(paused.IsPaused);
        Assert.Contains("пауза", paused.Tooltip, StringComparison.OrdinalIgnoreCase);
    }
}
