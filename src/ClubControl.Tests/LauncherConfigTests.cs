using ClubControl.Shared;

namespace ClubControl.Tests;

public class LauncherConfigTests
{
    private static readonly LauncherEntry DesktopGame = new("CS2", @"C:\Desktop\CS2.lnk", OnDesktop: true);
    private static readonly LauncherEntry MenuApp = new("Discord", @"C:\Menu\Discord.lnk");
    private static readonly LauncherEntry[] Found = { DesktopGame, MenuApp };

    private static bool Everything(string path) => true;

    [Fact]
    public void Before_staff_save_the_desktop_shortcuts_are_visible()
    {
        var config = new LauncherConfig();

        var shown = config.Resolve(Found, Everything);

        Assert.Equal(new[] { "CS2" }, shown.Select(e => e.Name));
    }

    [Fact]
    public void After_staff_save_only_the_ticked_ones_are_visible()
    {
        var config = LauncherConfig.Create(new[] { MenuApp.Path }, Array.Empty<string>());

        var shown = config.Resolve(Found, Everything);

        Assert.Equal(new[] { "Discord" }, shown.Select(e => e.Name));
    }

    [Fact]
    public void Saving_with_nothing_ticked_shows_nothing()
    {
        var config = LauncherConfig.Create(Array.Empty<string>(), Array.Empty<string>());

        Assert.Empty(config.Resolve(Found, Everything));
    }

    [Fact]
    public void Path_comparison_ignores_letter_case()
    {
        var config = LauncherConfig.Create(new[] { @"c:\desktop\cs2.LNK" }, Array.Empty<string>());

        Assert.True(config.IsVisible(DesktopGame));
    }

    [Fact]
    public void An_added_program_is_shown_with_its_file_name_while_the_file_exists()
    {
        var config = LauncherConfig.Create(Array.Empty<string>(), new[] { @"D:\Games\Valorant.exe" });

        var shown = config.Resolve(Found, Everything);

        Assert.Equal("Valorant", Assert.Single(shown).Name);
    }

    [Fact]
    public void An_added_program_whose_file_is_gone_is_skipped()
    {
        var config = LauncherConfig.Create(Array.Empty<string>(), new[] { @"D:\Games\Valorant.exe" });

        Assert.Empty(config.Resolve(Found, path => false));
    }

    [Fact]
    public void A_program_that_is_both_found_and_added_is_listed_once()
    {
        var config = LauncherConfig.Create(new[] { MenuApp.Path }, new[] { MenuApp.Path });

        Assert.Single(config.Resolve(Found, Everything));
    }

    [Fact]
    public void The_result_is_sorted_by_name()
    {
        var config = LauncherConfig.Create(new[] { DesktopGame.Path }, new[] { @"D:\Games\aaa.exe" });

        Assert.Equal(new[] { "aaa", "CS2" }, config.Resolve(Found, Everything).Select(e => e.Name));
    }

    [Fact]
    public void The_config_survives_a_trip_through_json_with_Cyrillic_names()
    {
        var config = LauncherConfig.Create(new[] { @"C:\Desktop\Тетрис.lnk" }, new[] { @"D:\Игры\Доттер.exe" });

        var back = LauncherConfig.Parse(config.ToJson());

        Assert.True(back.Configured);
        Assert.Equal(config.Visible, back.Visible);
        Assert.Equal(config.Added, back.Added);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ this is not json")]
    [InlineData("[1, 2, 3]")]
    public void A_missing_or_damaged_file_means_nothing_is_configured(string? json)
    {
        var config = LauncherConfig.Parse(json);

        Assert.False(config.Configured);
        Assert.Empty(config.Visible);
        Assert.Empty(config.Added);
    }

    [Fact]
    public void Null_lists_in_the_file_do_not_crash()
    {
        var config = LauncherConfig.Parse("{\"Configured\":true,\"Visible\":null,\"Added\":null}");

        Assert.True(config.Configured);
        Assert.Empty(config.Resolve(Found, Everything));
    }
}
