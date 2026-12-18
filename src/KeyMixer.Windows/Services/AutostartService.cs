using KeyMixer.Core.Interfaces;
using Microsoft.Win32;

namespace KeyMixer.Windows.Services;

/// <summary>
/// Управление автозапуском KeyMixer через реестр:
/// HKCU\Software\Microsoft\Windows\CurrentVersion\Run, значение "KeyMixer".
/// </summary>
public sealed class AutostartService : IAutostartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "KeyMixer";

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return key?.GetValue(ValueName) is not null;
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
            key.SetValue(ValueName, executable);
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}