using DuckbillFisher.Core;

namespace DuckbillFisher.Plugin;

// Immutable so published snapshots and portable backups cannot mutate live configuration.
public sealed record TrophyCatchSettings
{
    public bool Enabled { get; init; } = true;
    public TrophyCatchAudience Audience { get; init; } = TrophyCatchAudience.All;
    public int OffsetX { get; init; }
    public int OffsetY { get; init; }

    public bool IsValid() => (Audience & ~(TrophyCatchAudience.Self | TrophyCatchAudience.Party |
        TrophyCatchAudience.Friends | TrophyCatchAudience.All)) == 0 &&
        (!Audience.HasFlag(TrophyCatchAudience.All) || Audience == TrophyCatchAudience.All) &&
        OffsetX is >= -4000 and <= 4000 && OffsetY is >= -4000 and <= 4000;
}
