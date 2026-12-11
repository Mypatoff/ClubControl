using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using ClubControl.Shared;
using Microsoft.Win32;

namespace ClubControl.Client.Services;

/// <summary>
/// The launcher feature is gone, but a PC that had it switched on still has this client as its Windows shell (no desktop).
/// On every start: if the account's Shell value is this exe, delete it (current user only) and start explorer.exe when none
/// is running, so the PC gets its normal desktop back without a restart. Nothing else is ever touched. Runs in the
/// background, never blocks the lock screen and never throws.
/// </summary>
public static class LegacyShellCleanup
{
    public static void RunInBackground() => Task.Run(Run);

    private static void Run()
    {
        try
        {
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath))
                return;

            using var key = Registry.CurrentUser.OpenSubKey(LegacyShell.RegistryKeyPath, writable: true);
            if (key is null || !LegacyShell.IsOurShell(key.GetValue(LegacyShell.RegistryValueName) as string, exePath))
                return;

            key.DeleteValue(LegacyShell.RegistryValueName, throwOnMissingValue: false); // no value = Windows uses explorer.exe
            ClientLog.Info("LegacyShellCleanup", "Removed the old launcher Shell value.");

            var session = Process.GetCurrentProcess().SessionId;
            var explorerRunning = Process.GetProcessesByName("explorer").Any(p =>
            {
                using (p)
                    return p.SessionId == session;
            });
            if (!explorerRunning)
            {
                using var _ = Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true });
                ClientLog.Info("LegacyShellCleanup", "Started explorer.exe (this PC had no desktop).");
            }
        }
        catch (Exception ex)
        {
            ClientLog.ErrorThrottled("LegacyShellCleanup", ex);
        }
    }
}
