using System.Globalization;

namespace ClubControl.Shared;

/// <summary>The last time a client changed its Shell value: which way, and when. Kept in a small file so a reboot cannot forget it.</summary>
public readonly record struct ShellSwitchAttempt(bool Target, DateTime AtUtc);

/// <summary>
/// When may a client PC switch itself to (or from) shell mode, which ends in a restart? Pure decision logic, unit-tested;
/// the client's ShellSwitcher does the registry write and the restart.
/// </summary>
public static class ShellSwitchPlan
{
    /// <summary>The same switch is not tried again within this time - so a registry write that never sticks cannot become a restart loop.</summary>
    public static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(10);

    /// <summary>File in %ProgramData%\ClubControl that holds the last attempt.</summary>
    public const string AttemptFileName = "shell-switch.txt";

    /// <param name="wanted">What the server says (null = not told: do nothing).</param>
    /// <param name="isShellNow">The account's Shell value already is this client.</param>
    /// <param name="idleLocked">Locked, nobody typing the unlock password, no session - the only time a restart hurts nobody.</param>
    /// <param name="lastAttempt">The previous attempt, if any.</param>
    public static bool ShouldSwitch(bool? wanted, bool isShellNow, bool idleLocked, ShellSwitchAttempt? lastAttempt, DateTime nowUtc)
    {
        if (wanted is null || wanted == isShellNow)
            return false;

        if (!idleLocked)
            return false; // wait for the next lock; a paying player is never restarted

        if (lastAttempt is { } last && last.Target == wanted.Value)
        {
            var since = nowUtc - last.AtUtc;
            // A negative time means the PC's clock moved back; an old attempt must not block forever.
            if (since >= TimeSpan.Zero && since < RetryAfter)
                return false;
        }

        return true;
    }

    /// <summary>"on 2026-12-07T10:30:00.0000000Z" / "off ..." - the file's text.</summary>
    public static string FormatAttempt(bool target, DateTime atUtc) =>
        (target ? "on " : "off ") + atUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    /// <summary>Reads the file's text back. Anything unreadable counts as "no attempt yet".</summary>
    public static ShellSwitchAttempt? ParseAttempt(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var parts = text.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
            return null;

        bool target;
        if (parts[0] == "on")
            target = true;
        else if (parts[0] == "off")
            target = false;
        else
            return null;

        if (!DateTime.TryParse(parts[1], CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at))
            return null;

        return new ShellSwitchAttempt(target, at);
    }
}
