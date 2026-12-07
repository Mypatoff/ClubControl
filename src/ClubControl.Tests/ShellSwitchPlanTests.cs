using ClubControl.Shared;

namespace ClubControl.Tests;

public class ShellSwitchPlanTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(true, false)]   // server says on, PC is not the shell yet
    [InlineData(false, true)]   // server says off, PC still is the shell
    public void A_locked_idle_PC_that_differs_from_the_server_switches(bool wanted, bool isShellNow) =>
        Assert.True(ShellSwitchPlan.ShouldSwitch(wanted, isShellNow, idleLocked: true, null, Now));

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void A_PC_that_already_matches_the_server_does_nothing(bool wanted, bool isShellNow) =>
        Assert.False(ShellSwitchPlan.ShouldSwitch(wanted, isShellNow, idleLocked: true, null, Now));

    [Fact]
    public void Not_told_means_nothing_changes_even_when_the_PC_is_the_shell()
    {
        Assert.False(ShellSwitchPlan.ShouldSwitch(null, isShellNow: true, idleLocked: true, null, Now));
        Assert.False(ShellSwitchPlan.ShouldSwitch(null, isShellNow: false, idleLocked: true, null, Now));
    }

    [Fact]
    public void A_PC_that_is_not_idle_and_locked_waits()
    {
        Assert.False(ShellSwitchPlan.ShouldSwitch(true, false, idleLocked: false, null, Now));
        Assert.False(ShellSwitchPlan.ShouldSwitch(false, true, idleLocked: false, null, Now));
    }

    [Fact]
    public void The_same_switch_is_not_repeated_within_ten_minutes()
    {
        var recent = new ShellSwitchAttempt(true, Now.AddMinutes(-2));

        Assert.False(ShellSwitchPlan.ShouldSwitch(true, false, true, recent, Now));
    }

    [Fact]
    public void The_same_switch_may_be_tried_again_after_ten_minutes()
    {
        var old = new ShellSwitchAttempt(true, Now - ShellSwitchPlan.RetryAfter);

        Assert.True(ShellSwitchPlan.ShouldSwitch(true, false, true, old, Now));
    }

    [Fact]
    public void A_recent_attempt_the_other_way_does_not_block_the_switch_back()
    {
        var recentOn = new ShellSwitchAttempt(true, Now.AddMinutes(-1));

        Assert.True(ShellSwitchPlan.ShouldSwitch(false, isShellNow: true, true, recentOn, Now));
    }

    [Fact]
    public void An_attempt_from_the_future_after_a_clock_change_does_not_block_forever()
    {
        var future = new ShellSwitchAttempt(true, Now.AddDays(3));

        Assert.True(ShellSwitchPlan.ShouldSwitch(true, false, true, future, Now));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_attempt_survives_a_trip_through_the_file_text(bool target)
    {
        var text = ShellSwitchPlan.FormatAttempt(target, Now);

        var back = ShellSwitchPlan.ParseAttempt(text);

        Assert.Equal(new ShellSwitchAttempt(target, Now), back);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("on")]
    [InlineData("maybe 2026-12-07T10:00:00Z")]
    [InlineData("on not-a-date")]
    public void An_unreadable_file_means_no_attempt(string? text) =>
        Assert.Null(ShellSwitchPlan.ParseAttempt(text));
}
