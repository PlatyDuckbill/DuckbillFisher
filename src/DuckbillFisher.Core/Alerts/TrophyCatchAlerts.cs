namespace DuckbillFisher.Core;

[Flags]
public enum TrophyCatchAudience { None = 0, Self = 1, Party = 2, Friends = 4, All = 8 }

/// <summary>Only confirmed actor relationships select restricted audiences. Unknown is never a match.</summary>
public static class TrophyCatchAlerts
{
    public static bool Includes(TrophyCatchAudience audience, bool self, bool? party, bool? friend) =>
        audience.HasFlag(TrophyCatchAudience.All) || (self
            ? audience.HasFlag(TrophyCatchAudience.Self)
            : party == true && audience.HasFlag(TrophyCatchAudience.Party) ||
              friend == true && audience.HasFlag(TrophyCatchAudience.Friends));

    /// <summary>Shared appearance is the fish's own finite time/weather interval, not personal Intuition.</summary>
    public static TimeSpan? SinceOpening(DateTimeOffset caughtUtc, FishingWindow window) =>
        window.Kind == FishingWindowKind.Open && window.Start is { } start && window.End is { } end &&
        start <= caughtUtc && caughtUtc < end ? caughtUtc - start : null;
}
