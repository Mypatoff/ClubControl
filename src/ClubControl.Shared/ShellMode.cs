namespace ClubControl.Shared;

/// <summary>
/// "Shell mode": the client runs instead of explorer.exe for the player's Windows account (SPEC, launcher).
/// Windows reads a per-user Shell value first, so the switch only affects that one account and leaves the admin
/// account (and every other user) on the normal desktop.
/// </summary>
public static class ShellMode
{
    /// <summary>Under HKEY_CURRENT_USER.</summary>
    public const string RegistryKeyPath = @"Software\Microsoft\Windows NT\CurrentVersion\Winlogon";

    public const string RegistryValueName = "Shell";

    /// <summary>
    /// Start argument that makes the client behave as the shell without touching the registry - for testing the
    /// launcher on a PC that still has explorer.
    /// </summary>
    public const string StartArgument = "--shell";

    public static bool HasStartArgument(IEnumerable<string> args) =>
        args.Any(arg => string.Equals(arg, StartArgument, StringComparison.OrdinalIgnoreCase));

    /// <summary>The text to store in the Shell value: the exe path in quotes (Program Files has a space).</summary>
    public static string ValueFor(string exePath) => "\"" + exePath.Trim() + "\"";

    /// <summary>
    /// Is the Shell registry value (what Windows would start) this client's exe? Ignores quotes, spaces and letter case.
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
