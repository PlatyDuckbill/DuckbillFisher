using System.Globalization;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

/// <summary>Read-only action icons for the timer and its recent rows. All inputs are managed snapshots.</summary>
internal static class FishingCastEffectsIcons
{
    public static void Draw(ITextureProvider textures, FishingAttempt? row, FishingTrackerView view, TimeSpan now, bool compact = false)
    {
        var effects = row?.Effects;
        var size = compact ? ImGui.GetTextLineHeight() : ImGui.GetTextLineHeightWithSpacing();
        var right = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X;
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var inner = ImGui.GetStyle().ItemInnerSpacing.X;
        ImGui.BeginGroup();
        UiWidgets.GameIcon(textures, view.ChumIcon, size, "");
        ImGui.SameLine(0, inner);
        var applied = effects?.ChumApplied;
        ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetStyle().Colors[(int)(applied == true ? ImGuiCol.Text : ImGuiCol.TextDisabled)]);
        UiWidgets.Icon(applied switch { true => FontAwesomeIcon.Check, false => FontAwesomeIcon.Minus, _ => FontAwesomeIcon.Question });
        ImGui.PopStyleColor();
        ImGui.EndGroup();
        Tooltip(view.ChumName.Length > 0 ? view.ChumName : UiText.Get(T.ConditionUnknown));

        Lure(FishingLureKind.Ambitious, view.AmbitiousLureIcon, effects?.AmbitiousUses);
        Lure(FishingLureKind.Modest, view.ModestLureIcon, effects?.ModestUses);

        void Lure(FishingLureKind kind, uint icon, int? count)
        {
            var number = count is not { } value || value == 0 && effects?.CompleteObservation != true ? "?"
                : effects?.CompleteObservation == true ? value.ToString(CultureInfo.InvariantCulture)
                : string.Create(CultureInfo.InvariantCulture, $"{value}+");
            var label = UiText.Get(T.TimerEffectUsesIcon, number);
            var elapsed = !compact && effects?.LastLure == kind
                ? FishingCastEffectsText.LastElapsedSeconds(row, view, now) is { } seconds
                    ? FishingTimeText.Elapsed(TimeSpan.FromSeconds(seconds)) : "?"
                : null;
            var width = size + inner + ImGui.CalcTextSize(label).X + (elapsed is not null ? inner + ImGui.CalcTextSize(elapsed).X : 0);
            if (compact) ImGui.SameLine(0, gap);
            else UiWidgets.FlowNext(width, right, gap);
            ImGui.BeginGroup();
            UiWidgets.GameIcon(textures, icon, size, "");
            ImGui.SameLine(0, inner);
            if (count is > 0) ImGui.TextUnformatted(label);
            else ImGui.TextDisabled(label);
            if (elapsed is not null) { ImGui.SameLine(0, inner); ImGui.TextDisabled(elapsed); }
            ImGui.EndGroup();
            Tooltip(FishingCastEffectsText.LureName(view, kind));
        }

        void Tooltip(string name)
        {
            if (!ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) return;
            UiWidgets.Tooltip(string.Join("\n", name, FishingCastEffectsText.Summary(row, view),
                FishingCastEffectsText.LastElapsed(row, view, now), UiText.Get(T.CastEffectsObservationHint)));
        }
    }
}
