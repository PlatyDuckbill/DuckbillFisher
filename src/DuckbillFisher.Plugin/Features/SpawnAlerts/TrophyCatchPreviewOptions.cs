using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

internal enum TrophyBannerDesign { Current, Lagoon, Mist, Abyss, Storm, Trophy }
internal enum TrophySplashDetail { Current, Drops, Streams, Spray, Mixed }
internal enum TrophyCopyTone { Sentence, Catch, Landed, GreatCatch, Triumph, Applause, Poetic }

// Temporary comparison choices stay in the preview snapshot, never in saved settings or live catches.
internal readonly record struct TrophyCatchPreviewOptions(TrophyBannerDesign Design, TrophySplashDetail Splash, TrophyCopyTone Copy)
{
    public static readonly TrophyCatchPreviewOptions[] Presets =
    [
        new(TrophyBannerDesign.Current, TrophySplashDetail.Current, TrophyCopyTone.Catch),
        new(TrophyBannerDesign.Lagoon, TrophySplashDetail.Drops, TrophyCopyTone.Landed),
        new(TrophyBannerDesign.Mist, TrophySplashDetail.Spray, TrophyCopyTone.Poetic),
        new(TrophyBannerDesign.Abyss, TrophySplashDetail.Drops, TrophyCopyTone.Triumph),
        new(TrophyBannerDesign.Storm, TrophySplashDetail.Streams, TrophyCopyTone.GreatCatch),
        new(TrophyBannerDesign.Trophy, TrophySplashDetail.Mixed, TrophyCopyTone.Applause),
    ];

    public static readonly TextKey[] DesignNames = [T.TrophyDesignCurrent, T.TrophyDesignLagoon, T.TrophyDesignMist,
        T.TrophyDesignAbyss, T.TrophyDesignStorm, T.TrophyDesignTrophy];
    public static readonly TextKey[] SplashNames = [T.TrophySplashCurrent, T.TrophySplashDrops, T.TrophySplashStreams,
        T.TrophySplashSpray, T.TrophySplashMixed];
    public static readonly TextKey[] CopyNames = [T.TrophyPreviewSentence, T.TrophyPreviewFishFocus, T.TrophyCopyLanded,
        T.TrophyCopyGreatCatch, T.TrophyCopyTriumph, T.TrophyCopyApplause, T.TrophyCopyPoetic];
    public static readonly TextKey[] PresetNames = [T.TrophyPresetCurrent, T.TrophyPresetLagoon, T.TrophyPresetMist,
        T.TrophyPresetAbyss, T.TrophyPresetStorm, T.TrophyPresetTrophy, T.TrophyPreviewCustom];

    public TextKey CatcherKey => Copy switch
    {
        TrophyCopyTone.Landed => T.TrophyCatcherLanded,
        TrophyCopyTone.GreatCatch => T.TrophyCatcherGreatCatch,
        TrophyCopyTone.Triumph => T.TrophyCatcherTriumph,
        TrophyCopyTone.Applause => T.TrophyCatcherApplause,
        TrophyCopyTone.Poetic => T.TrophyCatcherPoetic,
        _ => T.TrophyCatchCatcher,
    };
}
