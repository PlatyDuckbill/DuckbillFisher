using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

/// <summary>Only positively observed effects are shown in recent timer records.</summary>
internal static class FishingCastEffectsIcons
{
    public static float Width(FishingAttempt row)
    {
        var count = row.Effects is not { } effects ? 0 :
            (effects.ChumApplied == true ? 1 : 0) + (effects.AmbitiousUses > 0 ? 1 : 0) + (effects.ModestUses > 0 ? 1 : 0);
        return count == 0 ? 0 : ImGui.GetTextLineHeight() * count + ImGui.GetStyle().ItemInnerSpacing.X * (count - 1);
    }

    public static bool Draw(ITextureProvider textures, FishingAttempt row, FishingTrackerView view)
    {
        if (row.Effects is not { } effects) return false;
        var drawn = false;
        var hovered = false;
        if (effects.ChumApplied == true)
            Icon(view.ChumIcon, view.ChumName.Length > 0 ? view.ChumName : UiText.Get(T.ConditionUnknown));
        if (effects.AmbitiousUses > 0)
            Icon(view.AmbitiousLureIcon, FishingCastEffectsText.LureName(view, FishingLureKind.Ambitious));
        if (effects.ModestUses > 0)
            Icon(view.ModestLureIcon, FishingCastEffectsText.LureName(view, FishingLureKind.Modest));
        return hovered;

        void Icon(uint icon, string name)
        {
            if (drawn) ImGui.SameLine(0, ImGui.GetStyle().ItemInnerSpacing.X);
            UiWidgets.GameIcon(textures, icon, ImGui.GetTextLineHeight(), name);
            hovered |= ImGui.IsItemHovered();
            drawn = true;
        }
    }
}
