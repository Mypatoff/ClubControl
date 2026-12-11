using ClubControl.Shared;

namespace ClubControl.Tests;

public class LegacyShellTests
{
    private const string Exe = @"C:\Program Files\ClubControl\Client\ClubControl.Client.exe";

    [Theory]
    [InlineData("\"C:\\Program Files\\ClubControl\\Client\\ClubControl.Client.exe\"")]
    [InlineData("C:\\Program Files\\ClubControl\\Client\\ClubControl.Client.exe")]
    [InlineData("  \"c:\\program files\\clubcontrol\\client\\clubcontrol.client.exe\"  ")]
    public void The_clients_own_exe_is_recognised(string value) =>
        Assert.True(LegacyShell.IsOurShell(value, Exe));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("explorer.exe")]
    [InlineData("\"C:\\Other\\App.exe\"")]
    public void Anything_else_is_left_alone(string? value) =>
        Assert.False(LegacyShell.IsOurShell(value, Exe));

    [Fact]
    public void An_unknown_exe_path_matches_nothing() =>
        Assert.False(LegacyShell.IsOurShell("explorer.exe", ""));
}
