namespace DuckbillFisher.Core;

public enum TrophyCatchStyle
{
    // Values 0..3 remain readable for existing settings/backups; normalization selects 4 or 5.
    Achievement = 0,
    [Obsolete("Read-only legacy value; normalized to AchievementIntense.")] Aether = 1,
    [Obsolete("Read-only legacy value; normalized to AchievementIntense.")] Spotlight = 2,
    Fishing = 3,
    AchievementIntense = 4,
    FishingIntense = 5,
}
public enum TrophyCatchSound { CelebrationA, CelebrationB, CelebrationC }

/// <summary>One six-second presentation, driven by the observer's monotonic elapsed time.</summary>
public readonly record struct TrophyCatchAnimation(float Opacity, float Reveal, float Flash, float Sweep)
{
    public const double DurationSeconds = 6;

    public static TrophyCatchAnimation At(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0 || seconds >= DurationSeconds) return default;
        static float Unit(double value) => (float)Math.Clamp(value, 0, 1);
        var enter = Unit(seconds / .48);
        var reveal = 1 - MathF.Pow(1 - enter, 3);
        var exit = Unit((DurationSeconds - seconds) / .6);
        var flash = Unit(1 - Math.Abs(seconds - .3) / .3);
        return new(Math.Min(Unit(seconds / .16), exit * exit), reveal, flash,
            Unit((seconds - .35) / 1.05));
    }
}
