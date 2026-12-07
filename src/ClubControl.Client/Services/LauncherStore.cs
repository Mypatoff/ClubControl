using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using ClubControl.Shared;

namespace ClubControl.Client.Services;

/// <summary>
/// Reads and writes this PC's launcher choice (<see cref="LauncherConfig"/>) in %ProgramData%\ClubControl, and starts
/// a launcher icon. Same folder as the token and the PC name, so it is already writable by the client.
/// </summary>
public static class LauncherStore
{
    private static readonly string FolderPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ClubControl");

    private static readonly string FilePath = Path.Combine(FolderPath, LauncherConfig.FileName);

    public static LauncherConfig Load()
    {
        try
        {
            return File.Exists(FilePath)
                ? LauncherConfig.Parse(File.ReadAllText(FilePath, Encoding.UTF8))
                : new LauncherConfig();
        }
        catch (Exception ex)
        {
            ClientLog.ErrorThrottled("LauncherStore.Load", ex);
            return new LauncherConfig();
        }
    }

    /// <summary>Saves through a temp file, so a power cut in the middle never leaves a half-written list.</summary>
    public static bool Save(LauncherConfig config)
    {
        try
        {
            Directory.CreateDirectory(FolderPath);
            var temp = FilePath + ".tmp";
            File.WriteAllText(temp, config.ToJson(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temp, FilePath, overwrite: true);
            return true;
        }
        catch (Exception ex)
        {
            ClientLog.Error("LauncherStore.Save", ex);
            return false;
        }
    }

    /// <summary>The icons players see right now (re-read from disk each time, so a new shortcut shows without a restart).</summary>
    public static List<LauncherEntry> LoadVisible() =>
        Load().Resolve(LauncherScanner.Scan(), File.Exists);

    /// <summary>Starts the shortcut or program. Returns false (and logs) when Windows could not start it.</summary>
    public static bool Start(LauncherEntry entry)
    {
        try
        {
            var info = new ProcessStartInfo(entry.Path) { UseShellExecute = true };
            // A plain program starts in its own folder (many games load files next to the exe); a shortcut
            // already knows its "Start in" folder, so it is left alone.
            var folder = Path.GetDirectoryName(entry.Path);
            if (!string.IsNullOrEmpty(folder) && entry.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                info.WorkingDirectory = folder;

            Process.Start(info);
            return true;
        }
        catch (Exception ex)
        {
            ClientLog.ErrorThrottled("LauncherStore.Start " + entry.Name, ex);
            return false;
        }
    }
}
