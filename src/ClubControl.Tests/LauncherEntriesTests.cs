using ClubControl.Shared;

namespace ClubControl.Tests;

public class LauncherEntriesTests
{
    [Theory]
    [InlineData(@"C:\Users\Public\Desktop\Counter-Strike 2.lnk", "Counter-Strike 2")]
    [InlineData("/x/Dota 2.url", "Dota 2")]
    [InlineData("Notepad.exe", "Notepad")]
    [InlineData(@"C:\Games\Тетрис.lnk", "Тетрис")]
    [InlineData(@"C:\Games\My.Game.v2.lnk", "My.Game.v2")]   // only the last extension is cut
    public void The_name_is_the_file_name_without_extension(string path, string expected) =>
        Assert.Equal(expected, LauncherEntries.NameOf(path));

    [Theory]
    [InlineData(@"C:\a\Game.lnk")]
    [InlineData(@"C:\a\Game.LNK")]
    [InlineData(@"C:\a\Game.url")]
    [InlineData(@"C:\a\Game.exe")]
    public void Shortcuts_and_programs_can_be_launched(string path) =>
        Assert.True(LauncherEntries.IsLaunchable(path));

    [Theory]
    [InlineData(@"C:\a\desktop.ini")]
    [InlineData(@"C:\a\readme.txt")]
    [InlineData(@"C:\a\noextension")]
    [InlineData(@"C:\a\.hidden")]
    [InlineData(@"C:\a\Uninstall Steam.lnk")]
    [InlineData(@"C:\a\unins000 Uninstall.exe")]
    public void Other_files_and_uninstallers_are_skipped(string path) =>
        Assert.False(LauncherEntries.IsLaunchable(path));

    [Fact]
    public void Entries_are_sorted_by_name_ignoring_case()
    {
        var entries = LauncherEntries.Build(
            new[] { @"C:\d\zeta.lnk", @"C:\d\Alpha.lnk", @"C:\d\beta.lnk" },
            Array.Empty<string>());

        Assert.Equal(new[] { "Alpha", "beta", "zeta" }, entries.Select(e => e.Name));
    }

    [Fact]
    public void The_same_name_is_listed_once_and_the_desktop_one_wins()
    {
        var entries = LauncherEntries.Build(
            new[] { @"C:\Desktop\Steam.lnk" },
            new[] { @"C:\StartMenu\steam.lnk", @"C:\StartMenu\Discord.lnk" });

        Assert.Equal(2, entries.Count);
        var steam = entries.Single(e => e.Name.Equals("Steam", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(@"C:\Desktop\Steam.lnk", steam.Path);
        Assert.True(steam.OnDesktop);
        Assert.False(entries.Single(e => e.Name == "Discord").OnDesktop);
    }

    [Fact]
    public void Nothing_found_gives_an_empty_list() =>
        Assert.Empty(LauncherEntries.Build(Array.Empty<string>(), Array.Empty<string>()));
}
