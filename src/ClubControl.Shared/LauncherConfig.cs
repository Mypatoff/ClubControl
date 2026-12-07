using System.Text.Json;

namespace ClubControl.Shared;

/// <summary>
/// Which launcher icons players see on one PC. Saved by the client as launcher-icons.json under
/// %ProgramData%\ClubControl (staff change it from the Repair menu), so it survives client updates.
/// Until staff save once (<see cref="Configured"/> is false) the icons that were on the desktop are shown.
/// </summary>
public sealed class LauncherConfig
{
    public const string FileName = "launcher-icons.json";

    /// <summary>False until staff press Save in "Manage icons" for the first time.</summary>
    public bool Configured { get; set; }

    /// <summary>Paths of the found shortcuts that staff ticked.</summary>
    public List<string> Visible { get; set; } = new();

    /// <summary>Programs staff added with the file picker (path only; the name comes from the file name).</summary>
    public List<string> Added { get; set; } = new();

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>Reads the file's text. A missing, empty or damaged file gives the default (nothing configured).</summary>
    public static LauncherConfig Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new LauncherConfig();

        try
        {
            var config = JsonSerializer.Deserialize<LauncherConfig>(json) ?? new LauncherConfig();
            config.Visible ??= new List<string>();
            config.Added ??= new List<string>();
            return config;
        }
        catch (JsonException)
        {
            return new LauncherConfig();
        }
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    /// <summary>Should this found entry be ticked in "Manage icons" (and shown to players)?</summary>
    public bool IsVisible(LauncherEntry entry) =>
        Configured
            ? Visible.Contains(entry.Path, StringComparer.OrdinalIgnoreCase)
            : entry.OnDesktop;

    /// <summary>
    /// What players see: the visible found entries plus the added programs that still exist, sorted by name.
    /// <paramref name="exists"/> says whether a file is still there (a program staff added may have been uninstalled).
    /// </summary>
    public List<LauncherEntry> Resolve(IEnumerable<LauncherEntry> found, Func<string, bool> exists)
    {
        var result = found.Where(IsVisible).ToList();
        var known = new HashSet<string>(result.Select(entry => entry.Path), StringComparer.OrdinalIgnoreCase);

        if (Configured)
        {
            foreach (var path in Added)
            {
                if (exists(path) && known.Add(path))
                    result.Add(new LauncherEntry(LauncherEntries.NameOf(path), path));
            }
        }

        return result.OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>The config to save after "Manage icons": the ticked found entries and the ticked added programs.</summary>
    public static LauncherConfig Create(IEnumerable<string> tickedFoundPaths, IEnumerable<string> tickedAddedPaths) => new()
    {
        Configured = true,
        Visible = tickedFoundPaths.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
        Added = tickedAddedPaths.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
    };
}
