using System.IO;
using System.Text;

namespace KeyMixer.Services;

/// <summary>
/// Отладочный лог в %TEMP%\KeyMixer-debug.log.
/// Включается переменной окружения KEYMIXER_DEBUG=1 — в боевом режиме файл не пишется.
/// </summary>
public static class DebugLog
{
    private static readonly bool Enabled =
        Environment.GetEnvironmentVariable("KEYMIXER_DEBUG") == "1";

    private static readonly string LogPath =
        Path.Combine(Path.GetTempPath(), "KeyMixer-debug.log");

    private static readonly object Lock = new();

    public static void Write(string message)
    {
        if (!Enabled) return;
        try
        {
            lock (Lock)
            {
                // Защита от разрастания: обрываем файл при > 2 МБ.
                if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 2 * 1024 * 1024)
                    File.Delete(LogPath);
                File.AppendAllText(LogPath,
                    $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}", Encoding.UTF8);
            }
        }
        catch
        {
            // лог не должен ронять приложение
        }
    }
}