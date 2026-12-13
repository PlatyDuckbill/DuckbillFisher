using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

internal static class TrophyCatchCopy
{
    public static UiMessage Catcher(FishGrade grade, string fishName, object angler)
    {
        var name = fishName.AsSpan().TrimEnd();
        var last = name.IsEmpty ? '\0' : name[^1];
        // Choose whole sentence resources for Korean particles; leave other client names uninflected.
        var key = last is >= '\uAC00' and <= '\uD7A3'
            ? (last - '\uAC00') % 28 == 0 ? T.TrophyCatchCatcherWithoutFinal : T.TrophyCatchCatcherWithFinal
            : T.TrophyCatchCatcher;
        return new(key, angler, new UiMessage(grade == FishGrade.Legendary ? T.GradeLegendaryLabel : T.GradeBigLabel), fishName);
    }
}
