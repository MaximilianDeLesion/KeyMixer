using KeyMixer.Core.Interfaces;
using Microsoft.Win32;

namespace KeyMixer.Windows.Services;

/// <summary>
/// Управление автозапуском KeyMixer через реестр:
/// HKCU\Software\Microsoft\Windows\CurrentVersion\Run, значение "KeyMixer",
/// с учётом статуса StartupApproved\Run (Диспетчер задач Windows).
/// </summary>
public sealed class AutostartService : IAutostartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupApprovedRunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    private const string ValueName = "KeyMixer";

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        if (key?.GetValue(ValueName) is not string value || string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        using var approvedKey = Registry.CurrentUser.OpenSubKey(StartupApprovedRunKeyPath);
        if (approvedKey?.GetValue(ValueName) is byte[] data && data.Length > 0 && (data[0] & 1) == 1)
        {
            return false;
        }

        return true;
    }

    public void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (key is null)
        {
            return;
        }

        if (enabled)
        {
            var executable = Environment.ProcessPath ??
                Environment.GetCommandLineArgs().FirstOrDefault() ??
                string.Empty;
            var command = executable.Contains(' ') && !executable.StartsWith('"')
                ? $"\"{executable}\""
                : executable;
            key.SetValue(ValueName, command);

            using var approvedKey = Registry.CurrentUser.OpenSubKey(StartupApprovedRunKeyPath, writable: true);
            approvedKey?.DeleteValue(ValueName, throwOnMissingValue: false);
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}