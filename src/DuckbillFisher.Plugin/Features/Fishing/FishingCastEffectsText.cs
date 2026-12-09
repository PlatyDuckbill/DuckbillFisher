using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

internal static class FishingCastEffectsText
{
    public static string LureName(FishingTrackerView view, FishingLureKind kind) =>
        (kind == FishingLureKind.Ambitious ? view.AmbitiousLureName : view.ModestLureName) is { Length: > 0 } name
            ? name : UiText.Get(T.ConditionUnknown);

    public static string Summary(FishingAttempt? row, FishingTrackerView view) => row?.Effects is not { } effects
        ? UiText.Get(T.HistoryEffectsUnknown)
        : UiText.Get(T.HistoryCastEffects, LureName(view, FishingLureKind.Ambitious), Count(effects.AmbitiousUses, effects.CompleteObservation),
            LureName(view, FishingLureKind.Modest), Count(effects.ModestUses, effects.CompleteObservation),
            view.ChumName.Length > 0 ? view.ChumName : UiText.Get(T.ConditionUnknown),
            new UiMessage(effects.ChumApplied switch { true => T.CastEffectApplied, false => T.CastEffectNotApplied, _ => T.ConditionUnknown }));

    public static string LastElapsed(FishingAttempt? row, FishingTrackerView view, TimeSpan now)
    {
        if (row?.Effects is not { } effects) return UiText.Get(T.TimerLureUnknown);
        if (effects.LastLure is not { } kind) return UiText.Get(effects.CompleteObservation &&
            effects.AmbitiousUses == 0 && effects.ModestUses == 0 ? T.TimerLureInactive : T.TimerLureUnknown);
        var elapsed = LastElapsedSeconds(row, view, now) is { } seconds
            ? FishingTimeText.Elapsed(TimeSpan.FromSeconds(seconds)) : UiText.Get(T.ConditionUnknown);
        return UiText.Get(T.TimerLastLureElapsed, LureName(view, kind), elapsed);
    }

    public static double? LastElapsedSeconds(FishingAttempt? row, FishingTrackerView view, TimeSpan now) =>
        row?.Effects?.LastLureSeconds is { } used && FishingTimeText.DisplaySeconds(row, view, now) is { } seconds
            ? Math.Max(0, seconds - used) : null;

    public static string Compact(FishingAttempt row, FishingTrackerView view) => row.Effects is not { } effects
        ? UiText.Get(T.HistoryEffectsUnknown)
        : UiText.Get(T.HistoryCastEffectsCompact, Count(effects.AmbitiousUses + effects.ModestUses, effects.CompleteObservation),
            view.ChumName.Length > 0 ? view.ChumName : UiText.Get(T.ConditionUnknown),
            new UiMessage(effects.ChumApplied switch { true => T.CastEffectApplied, false => T.CastEffectNotApplied, _ => T.ConditionUnknown }));

    private static UiMessage Count(int count, bool complete) => complete ? new(T.CastLureUses, count)
        : count > 0 ? new(T.CastLureUsesObserved, count) : new(T.ConditionUnknown);
}
