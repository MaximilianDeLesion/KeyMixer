namespace KeyMixer.Services;

/// <summary>Все настройки приложения.</summary>
public class AppSettings
{
    public bool AutoSwitchEnabled { get; set; } = true;
    public bool AutoReplacementsEnabled { get; set; } = true;
    public bool RememberLayoutPerApp { get; set; } = true;
    public bool LearnWords { get; set; } = true;
    public bool RunAtStartup { get; set; }

    public bool ClipboardHistoryEnabled { get; set; } = true;
    public int ClipboardHistorySize { get; set; } = 20;

    public string ManualSwitchHotkey { get; set; } = "Ctrl+Shift";
    public string ClipboardHotkey { get; set; } = "Ctrl+Shift+V";
    public string ConvertSelectionHotkey { get; set; } = "Ctrl+Shift+R";

    public List<Replacement> AutoReplacements { get; set; } = new();
    public List<string> LearnedWords { get; set; } = new();
}
