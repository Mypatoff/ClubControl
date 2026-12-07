using System;
using System.IO;
using ClubControl.Client.Native;
using ClubControl.Shared;
using Microsoft.Win32;

namespace ClubControl.Client.Services;

/// <summary>
/// Makes this client the Windows shell for its own account (launcher mode on) or hands the desktop back to explorer
/// (off), following the server's "Launcher on/off" button, then restarts the PC so Windows starts the right shell.
/// Only the current user's registry (HKCU) is touched, so the admin account is never affected. When to do it is decided by
/// <see cref="ShellSwitchPlan"/>; this class only does the registry write and the restart.
/// </summary>
public static class ShellSwitcher
{
    private static readonly string AttemptFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ClubControl", ShellSwitchPlan.AttemptFileName);

    /// <summary>
    /// Switches and restarts when the server's wish differs from the registry and the PC is idle and locked.
    /// Returns true when a restart was started (the caller has nothing more to do).
    /// </summary>
    public static bool TrySwitch(bool? wanted, bool idleLocked)
    {
        if (wanted is null)
            return false;

        var exePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exePath))
            return false;

        var isShellNow = ShellMode.IsOurShell(ShellModeDetector.ReadShellValue(), exePath);
        var now = DateTime.UtcNow;
        if (!ShellSwitchPlan.ShouldSwitch(wanted, isShellNow, idleLocked, ReadAttempt(), now))
            return false;

        var on = wanted.Value;
        try
        {
            // Written first: even if something below fails, the next try waits (no restart loop).
            WriteAttempt(on, now);
            SetShellValue(on, exePath);

            // Never restart on a hope: the value must really read back as wanted.
            var nowShell = ShellMode.IsOurShell(ShellModeDetector.ReadShellValue(), exePath);
            if (nowShell != on)
            {
                ClientLog.Info("ShellSwitcher", $"Shell value did not change to {(on ? "on" : "off")}; not restarting.");
                return false;
            }

            ClientLog.Info("ShellSwitcher", $"Launcher mode {(on ? "on" : "off")}: Shell value updated, restarting the PC.");
            PowerControl.Restart();
            return true;
        }
        catch (Exception ex)
        {
            ClientLog.Error("ShellSwitcher.TrySwitch", ex);
            return false;
        }
    }

    private static void SetShellValue(bool on, string exePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(ShellMode.RegistryKeyPath, writable: true);
        if (on)
            key.SetValue(ShellMode.RegistryValueName, ShellMode.ValueFor(exePath), RegistryValueKind.String);
        else
            key.DeleteValue(ShellMode.RegistryValueName, throwOnMissingValue: false); // no value = Windows uses explorer.exe again
    }

    private static ShellSwitchAttempt? ReadAttempt()
    {
        try
        {
            return File.Exists(AttemptFilePath) ? ShellSwitchPlan.ParseAttempt(File.ReadAllText(AttemptFilePath)) : null;
        }
        catch (Exception ex)
        {
            ClientLog.ErrorThrottled("ShellSwitcher.ReadAttempt", ex);
            return null;
        }
    }

    private static void WriteAttempt(bool target, DateTime atUtc)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(AttemptFilePath)!);
        File.WriteAllText(AttemptFilePath, ShellSwitchPlan.FormatAttempt(target, atUtc));
    }
}
