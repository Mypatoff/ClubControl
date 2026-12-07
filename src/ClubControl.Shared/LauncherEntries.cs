namespace ClubControl.Shared;

/// <summary>
/// One icon in the client's launcher: what the player sees (<see cref="Name"/>) and the shortcut or program that
/// starts when it is clicked (<see cref="Path"/>). <see cref="OnDesktop"/> marks shortcuts that were on the
/// desktop - those are what players had before the launcher existed, so they are visible until staff choose otherwise.
/// </summary>
public sealed record LauncherEntry(string Name, string Path, bool OnDesktop = false);

/// <summary>
/// Turns the shortcut files found on a PC into launcher entries. Pure logic (no disk access) so it is unit-tested;
/// the client's LauncherScanner does the actual folder listing and hands the file paths in here.
/// </summary>
public static class LauncherEntries
{
    /// <summary>File types that can be started from the launcher.</summary>
    public static readonly string[] Extensions = { ".lnk", ".url", ".exe" };

    /// <summary>Last part of a path. Splits on both slashes by hand, so it also works for Windows paths on any OS.</summary>
    public static string FileName(string path)
    {
        var cut = path.LastIndexOfAny(new[] { '\\', '/' });
        return cut < 0 ? path : path[(cut + 1)..];
    }

    /// <summary>The name shown under the icon: the file name without its extension ("Counter-Strike 2.lnk" becomes "Counter-Strike 2").</summary>
    public static string NameOf(string path)
    {
        var file = FileName(path);
        var dot = file.LastIndexOf('.');
        return dot > 0 ? file[..dot] : file;
    }

    /// <summary>True for a startable file type that is not an uninstaller.</summary>
    public static bool IsLaunchable(string path)
    {
        var file = FileName(path);
        var dot = file.LastIndexOf('.');
        if (dot <= 0)
            return false; // no extension, or a dot-file such as ".hidden"

        var extension = file[dot..];
        if (!Extensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            return false;

        return !file.Contains("uninstall", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// All entries the staff can choose from. Desktop shortcuts come first, so when the same name is also in the Start
    /// Menu (Steam often is) the desktop one wins and the name is listed once. Sorted by name, ignoring case.
    /// </summary>
    public static List<LauncherEntry> Build(IEnumerable<string> desktopFiles, IEnumerable<string> startMenuFiles)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<LauncherEntry>();

        void Add(IEnumerable<string> files, bool onDesktop)
        {
            foreach (var file in files.Where(IsLaunchable))
            {
                var name = NameOf(file);
                if (seen.Add(name))
                    result.Add(new LauncherEntry(name, file, onDesktop));
            }
        }

        Add(desktopFiles, onDesktop: true);
        Add(startMenuFiles, onDesktop: false);

        return result.OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
