namespace ClubControl.Shared;

/// <summary>
/// The removed launcher feature used to make the client the Windows shell of the player account (a per-user `Shell`
/// registry value). A PC that still has that value must get its normal desktop back - see the client's LegacyShellCleanup.
/// </summary>
public static class LegacyShell
{
    /// <summary>Under HKEY_CURRENT_USER.</summary>
    public const string RegistryKeyPath = @"Software\Microsoft\Windows NT\CurrentVersion\Winlogon";

    public const string RegistryValueName = "Shell";

    /// <summary>
    /// Is the Shell registry value this client's exe (so it is ours to remove)? Ignores quotes, spaces and letter case.
    /// Anything else (explorer.exe, another program, nothing) is never touched.
    /// </summary>
    public static bool IsOurShell(string? registryValue, string exePath)
    {
        if (string.IsNullOrWhiteSpace(registryValue) || string.IsNullOrWhiteSpace(exePath))
            return false;

        var value = registryValue.Trim();
        if (value.StartsWith('"'))
        {
            var close = value.IndexOf('"', 1);
            value = close < 0 ? value[1..] : value[1..close];
        }

        return string.Equals(value.Trim(), exePath.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
