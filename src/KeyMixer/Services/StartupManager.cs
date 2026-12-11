using System.Runtime.InteropServices;
using System.Text;
using KeyMixer.Native;

namespace KeyMixer.Services;

/// <summary>Автозапуск вместе с Windows через ключ реестра HKCU\...\Run.</summary>
public static class StartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "KeyMixer";

    public static void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            string exePath = Environment.ProcessPath ?? "";
            if (exePath.Length == 0) return;

            if (OpenKey(out IntPtr key) == 0)
            {
                try
                {
                    byte[] data = Encoding.Unicode.GetBytes($"\"{exePath}\" --minimized\0");
                    NativeMethods.RegSetValueEx(key, ValueName, 0, NativeMethods.REG_SZ, data, data.Length);
                }
                finally
                {
                    NativeMethods.RegCloseKey(key);
                }
            }
        }
        else
        {
            if (OpenKey(out IntPtr key) == 0)
            {
                try
                {
                    NativeMethods.RegDeleteValue(key, ValueName);
                }
                finally
                {
                    NativeMethods.RegCloseKey(key);
                }
            }
        }
    }

    private static int OpenKey(out IntPtr key)
    {
        return NativeMethods.RegOpenKeyEx(
            NativeMethods.HKEY_CURRENT_USER,
            RunKeyPath,
            0,
            NativeMethods.KEY_ALL_ACCESS,
            out key);
    }
}
