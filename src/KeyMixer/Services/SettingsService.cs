using System.IO;
using System.Text.Json;

namespace KeyMixer.Services;

/// <summary>Загрузка/сохранение настроек и истории буфера обмена (JSON в %AppData%).</summary>
public static class SettingsService
{
    private static readonly string AppDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyMixer");

    private static readonly string SettingsFile = Path.Combine(AppDir, "settings.json");
    private static readonly string HistoryFile = Path.Combine(AppDir, "clipboard_history.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static bool SettingsFileExists => File.Exists(SettingsFile);

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile));
                if (settings != null) return settings;
            }
        }
        catch
        {
            // повреждённый файл — используем настройки по умолчанию
        }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(AppDir);
            File.WriteAllText(SettingsFile, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch
        {
            // не критично для работы
        }
    }

    public static List<string> LoadHistory()
    {
        try
        {
            if (File.Exists(HistoryFile))
            {
                var list = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(HistoryFile));
                if (list != null) return list;
            }
        }
        catch
        {
        }
        return new List<string>();
    }

    public static void SaveHistory(IEnumerable<string> entries)
    {
        try
        {
            Directory.CreateDirectory(AppDir);
            File.WriteAllText(HistoryFile, JsonSerializer.Serialize(entries.ToList(), JsonOptions));
        }
        catch
        {
        }
    }
}
