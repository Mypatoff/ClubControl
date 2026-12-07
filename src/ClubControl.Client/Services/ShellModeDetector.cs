using System;
using ClubControl.Shared;
using Microsoft.Win32;

namespace ClubControl.Client.Services;

/// <summary>
/// Is this client running as the Windows shell (instead of explorer.exe)? Only then does it show the launcher;
/// on a normal PC nothing about the client changes. Decided once at start (see App).
/// </summary>
public static class ShellModeDetector
{
    /// <summary>What the account's Shell value is now (null = not set, so Windows uses explorer.exe).</summary>
    public static string? ReadShellValue()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(ShellMode.RegistryKeyPath);
            return key?.GetValue(ShellMode.RegistryValueName) as string;
        }
        catch (Exception ex)
        {
            ClientLog.ErrorThrottled("ShellModeDetector.ReadShellValue", ex);
            return null;
        }
    }

    /// <summary>True when this account's Shell registry value is this exe, i.e. Windows really started us as the shell.</summary>
    public static bool RegistryPointsHere() =>
        ShellMode.IsOurShell(ReadShellValue(), Environment.ProcessPath ?? "");
}
