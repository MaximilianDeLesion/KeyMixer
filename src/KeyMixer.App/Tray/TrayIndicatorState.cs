using KeyMixer.Core.Models;

namespace KeyMixer.App.Tray;

public sealed record TrayIndicatorState(string BadgeText, string Tooltip, bool IsPaused)
{
    public static TrayIndicatorState From(KeyboardLayout layout, bool isPaused) =>
        throw new NotImplementedException();
}
