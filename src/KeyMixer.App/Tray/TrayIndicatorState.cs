using KeyMixer.Core.Models;

namespace KeyMixer.App.Tray;

public sealed record TrayIndicatorState(string BadgeText, string Tooltip, bool IsPaused)
{
    public static TrayIndicatorState From(KeyboardLayout layout, bool isPaused)
    {
        if (isPaused)
        {
            return new TrayIndicatorState("||", "KeyMixer — пауза", true);
        }

        return layout switch
        {
            KeyboardLayout.Ru => new TrayIndicatorState("RU", "KeyMixer — RU", false),
            KeyboardLayout.En => new TrayIndicatorState("EN", "KeyMixer — EN", false),
            _ => new TrayIndicatorState("??", "KeyMixer — раскладка неизвестна", false)
        };
    }
}
