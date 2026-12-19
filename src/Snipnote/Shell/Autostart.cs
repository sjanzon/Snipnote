using Microsoft.Win32;

namespace Snipnote.Shell;

/// <summary>Autostart through the user profile, needs no admin rights.</summary>
public static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(AppInfo.Name) is string;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (value) key.SetValue(AppInfo.Name, $"\"{Environment.ProcessPath}\"");
            else key.DeleteValue(AppInfo.Name, throwOnMissingValue: false);
        }
    }
}
