using Dalamud.Bindings.ImGui;
using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

internal sealed class TrophyCatchPanel(TrophyCatchObserver observer, FishPreferences preferences)
{
    private bool preview;
    private int session = -1, restoreRevision = -1;
    private long lastDraw;

    public void StopPreview() { preview = false; observer.StopPreview(); }

    public void Draw(FishPreferencesView personal)
    {
        if (lastDraw != 0 && System.Diagnostics.Stopwatch.GetElapsedTime(lastDraw).TotalSeconds >= 1) preview = false;
        lastDraw = System.Diagnostics.Stopwatch.GetTimestamp();
        if (session != personal.Session || restoreRevision != personal.SettingsRestoreRevision)
        { preview = false; session = personal.Session; restoreRevision = personal.SettingsRestoreRevision; }
        GameThemeChrome.SectionLabel(UiText.Get(T.TrophyCatchTitle));
        var settings = personal.TrophyCatch;
        var enabled = settings.Enabled;
        var changed = ImGui.Checkbox(UiText.Label(T.TrophyCatchEnabled, "TrophyCatchEnabled"), ref enabled);
        settings = settings with { Enabled = enabled };
        UiWidgets.Tooltip(UiText.Get(T.TrophyCatchHint));
        ImGui.TextUnformatted(UiText.Get(T.TrophyCatchAudience));
        var audience = settings.Audience;
        Audience(T.TrophyCatchSelf, TrophyCatchAudience.Self, ref audience);
        ImGui.SameLine(); Audience(T.TrophyCatchParty, TrophyCatchAudience.Party, ref audience);
        ImGui.SameLine(); Audience(T.TrophyCatchFriends, TrophyCatchAudience.Friends, ref audience);
        ImGui.SameLine(); Audience(T.TrophyCatchAll, TrophyCatchAudience.All, ref audience);
        changed |= settings.Audience != audience;
        settings = settings with { Audience = audience };
        UiWidgets.Tooltip(UiText.Get(T.TrophyCatchAudienceHint));
        var x = settings.OffsetX;
        var y = settings.OffsetY;
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 12);
        changed |= ImGui.InputInt(UiText.Label(T.TrophyCatchOffsetX, "TrophyCatchOffsetX"), ref x, 5, 50);
        ImGui.SetNextItemWidth(ImGui.GetFontSize() * 12);
        changed |= ImGui.InputInt(UiText.Label(T.TrophyCatchOffsetY, "TrophyCatchOffsetY"), ref y, 5, 50);
        settings = settings with { OffsetX = Math.Clamp(x, -4000, 4000), OffsetY = Math.Clamp(y, -4000, 4000) };
        UiWidgets.Tooltip(UiText.Get(T.TrophyCatchPositionHint));
        if (UiWidgets.Button(UiText.Label(preview ? T.TrophyCatchPreviewStop : T.TrophyCatchPreview, "TrophyCatchPreview")))
        {
            preview = !preview;
            if (!preview) observer.StopPreview();
        }
        ImGui.SameLine();
        if (UiWidgets.Button(UiText.Label(T.TrophyCatchResetPosition, "TrophyCatchResetPosition")))
        { settings = settings with { OffsetX = 0, OffsetY = 0 }; changed = true; }
        if (changed) preferences.SetTrophyCatch(settings, personal.Session, personal.SettingsRestoreRevision);
        if (preview) observer.Preview(personal.Session, personal.SettingsRestoreRevision);
        if (enabled && observer.View.State is TrophyCatchState.LogUnavailable or TrophyCatchState.Partial)
            ImGui.TextWrapped(UiText.Get(T.TrophyCatchUnavailable, observer.View.State));
    }

    private static void Audience(T key, TrophyCatchAudience flag, ref TrophyCatchAudience audience)
    {
        var selected = audience.HasFlag(flag);
        if (!ImGui.Checkbox(UiText.Label(key, $"TrophyCatchAudience{flag}"), ref selected)) return;
        if (flag == TrophyCatchAudience.All) audience = selected ? flag : TrophyCatchAudience.None;
        else audience = selected ? (audience & ~TrophyCatchAudience.All) | flag : audience & ~flag;
    }
}
