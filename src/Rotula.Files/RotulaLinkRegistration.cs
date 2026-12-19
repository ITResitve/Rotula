using Microsoft.Win32;

namespace Rotula.Files;

/// <summary>
/// Registers the <c>rotula:</c> URL scheme for the current Windows user, so a web page can open a label in the editor:
/// <c>rotula://open?url=https%3A%2F%2Fexample.com%2Fetiketa.zpl</c> or <c>rotula://open?file=C%3A%5CLabels%5Cbox.rotula</c>.
/// The installer writes the same registry keys; this class is for a portable copy (<c>Rotula.App.exe --register-links</c>).
/// </summary>
public static class RotulaLinkRegistration
{
    /// <summary>The user's registry key of the <c>rotula:</c> scheme.</summary>
    public const string Key = @"Software\Classes\rotula";

    /// <summary>Makes the given copy of Rotula the handler of <c>rotula:</c> links for the current user.</summary>
    /// <param name="exePath">The full path of Rotula.App.exe.</param>
    public static void Register(string exePath)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("rotula: links exist only on Windows.");
        ArgumentException.ThrowIfNullOrWhiteSpace(exePath);
        string exe = Path.GetFullPath(exePath);
        if (!File.Exists(exe)) throw new FileNotFoundException("Rotula.App.exe was not found.", exe);
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(Key);
        key.SetValue(string.Empty, "URL:Rotula label link");
        key.SetValue("URL Protocol", string.Empty);
        using (RegistryKey icon = key.CreateSubKey("DefaultIcon")) icon.SetValue(string.Empty, "\"" + exe + "\",0");
        using (RegistryKey command = key.CreateSubKey(@"shell\open\command")) command.SetValue(string.Empty, "\"" + exe + "\" \"%1\"");
    }

    /// <summary>Removes the <c>rotula:</c> scheme from the current user's registry. Does nothing when it is not there.</summary>
    public static void Unregister()
    {
        if (!OperatingSystem.IsWindows()) return;
        Registry.CurrentUser.DeleteSubKeyTree(Key, throwOnMissingSubKey: false);
    }

    /// <summary>True when <c>rotula:</c> links are registered for the current user.</summary>
    public static bool IsRegistered()
    {
        if (!OperatingSystem.IsWindows()) return false;
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(Key + @"\shell\open\command");
        return key?.GetValue(string.Empty) is string value && value.Length > 0;
    }
}
