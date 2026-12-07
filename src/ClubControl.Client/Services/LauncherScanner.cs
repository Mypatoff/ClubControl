using System;
using System.Collections.Generic;
using System.IO;
using ClubControl.Shared;

namespace ClubControl.Client.Services;

/// <summary>
/// Looks for programs a player could start: shortcuts on the desktops (public and the account's own) and in the Start
/// Menu. Only lists the folders; which of them become launcher icons is <see cref="LauncherEntries"/> + the saved
/// <see cref="LauncherConfig"/>.
/// </summary>
public static class LauncherScanner
{
    public static List<LauncherEntry> Scan()
    {
        var desktop = new List<string>();
        AddFiles(desktop, Environment.SpecialFolder.CommonDesktopDirectory, recursive: false);
        AddFiles(desktop, Environment.SpecialFolder.DesktopDirectory, recursive: false);

        var startMenu = new List<string>();
        AddFiles(startMenu, Environment.SpecialFolder.CommonPrograms, recursive: true);
        AddFiles(startMenu, Environment.SpecialFolder.Programs, recursive: true);

        return LauncherEntries.Build(desktop, startMenu);
    }

    private static void AddFiles(List<string> into, Environment.SpecialFolder folder, bool recursive)
    {
        try
        {
            var path = Environment.GetFolderPath(folder);
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
                return;

            var options = new EnumerationOptions
            {
                RecurseSubdirectories = recursive,
                IgnoreInaccessible = true // one locked sub-folder must not hide the rest
            };
            into.AddRange(Directory.EnumerateFiles(path, "*", options));
        }
        catch (Exception ex)
        {
            ClientLog.ErrorThrottled("LauncherScanner " + folder, ex);
        }
    }
}
