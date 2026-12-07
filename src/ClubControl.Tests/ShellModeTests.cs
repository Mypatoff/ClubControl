using ClubControl.Shared;

namespace ClubControl.Tests;

public class ShellModeTests
{
    private const string Exe = @"C:\Program Files\ClubControl\ClubControl.Client.exe";

    [Theory]
    [InlineData(@"""C:\Program Files\ClubControl\ClubControl.Client.exe""")]
    [InlineData(@"C:\Program Files\ClubControl\ClubControl.Client.exe")]
    [InlineData(@"  ""c:\program files\clubcontrol\CLUBCONTROL.CLIENT.EXE""  ")]
    public void The_clients_own_path_is_our_shell(string registryValue) =>
        Assert.True(ShellMode.IsOurShell(registryValue, Exe));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("explorer.exe")]
    [InlineData(@"C:\Windows\explorer.exe")]
    [InlineData(@"""C:\Program Files\Other\Other.exe""")]
    public void Anything_else_is_not_our_shell(string? registryValue) =>
        Assert.False(ShellMode.IsOurShell(registryValue, Exe));

    [Fact]
    public void An_empty_exe_path_is_never_our_shell() =>
        Assert.False(ShellMode.IsOurShell("explorer.exe", ""));

    [Fact]
    public void The_stored_value_is_quoted_and_recognised_again()
    {
        var value = ShellMode.ValueFor(Exe);

        Assert.Equal("\"" + Exe + "\"", value);
        Assert.True(ShellMode.IsOurShell(value, Exe));
    }

    [Fact]
    public void The_start_argument_is_found_ignoring_case()
    {
        Assert.True(ShellMode.HasStartArgument(new[] { "--other", "--SHELL" }));
        Assert.False(ShellMode.HasStartArgument(new[] { "--shellx", "shell" }));
        Assert.False(ShellMode.HasStartArgument(Array.Empty<string>()));
    }
}
