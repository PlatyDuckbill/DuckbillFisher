using DuckbillFisher.Core;

namespace DuckbillFisher.Plugin;

// Immutable so published snapshots and portable backups cannot mutate live configuration.
public sealed record TrophyCatchSettings
{
    public const int DefaultScalePercent = 115;
    public bool Enabled { get; init; } = true;
    public TrophyCatchAudience Audience { get; init; } = TrophyCatchAudience.All;
    public int OffsetX { get; init; }
    public int OffsetY { get; init; }
    public TrophyCatchStyle Style { get; init; } = TrophyCatchStyle.FishingIntense;
    public bool SoundEnabled { get; init; } = true;
    public TrophyCatchSound Sound { get; init; }
    public int ScalePercent { get; init; } = DefaultScalePercent;
    public int DurationSeconds { get; init; } = TrophyCatchAnimation.DefaultDurationSeconds;

    public bool IsValid() => (Audience & ~(TrophyCatchAudience.Self | TrophyCatchAudience.Party |
        TrophyCatchAudience.Friends | TrophyCatchAudience.All)) == 0 &&
        (!Audience.HasFlag(TrophyCatchAudience.All) || Audience == TrophyCatchAudience.All) &&
        OffsetX is >= -4000 and <= 4000 && OffsetY is >= -4000 and <= 4000 &&
        Enum.IsDefined(Style) && Enum.IsDefined(Sound) && ScalePercent is >= 80 and <= 200 &&
        DurationSeconds is >= TrophyCatchAnimation.MinDurationSeconds and <= TrophyCatchAnimation.MaxDurationSeconds;
}
