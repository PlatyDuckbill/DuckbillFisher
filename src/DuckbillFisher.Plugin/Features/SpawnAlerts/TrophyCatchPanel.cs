using Dalamud.Bindings.ImGui;
using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

internal sealed class TrophyCatchPanel(TrophyCatchObserver observer, TrophyCatchSounds sounds, FishPreferences preferences)
{
    private bool preview;
    private bool repeat, legendary = true;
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
        ImGui.Spacing();
        var labelWidth = new[] { T.TrophyCatchAudience, T.TrophyStyle, T.TrophyScale, T.TrophyDuration, T.TrophyCatchPosition,
            T.TrophyPreviewTitle, T.TrophySound }.Max(key => ImGui.CalcTextSize(UiText.Get(key)).X);
        var replay = false;
        if (BeginFields("TrophyCatchAppearance", labelWidth, out var stacked))
        {
            Field(T.TrophyCatchAudience, stacked);
            UiWidgets.Tooltip(UiText.Get(T.TrophyCatchAudienceHint));
            var audience = settings.Audience;
            Audience(T.TrophyCatchSelf, TrophyCatchAudience.Self, ref audience);
            SameLineIfFits(T.TrophyCatchParty, true); Audience(T.TrophyCatchParty, TrophyCatchAudience.Party, ref audience);
            SameLineIfFits(T.TrophyCatchFriends, true); Audience(T.TrophyCatchFriends, TrophyCatchAudience.Friends, ref audience);
            SameLineIfFits(T.TrophyCatchAll, true); Audience(T.TrophyCatchAll, TrophyCatchAudience.All, ref audience);
            changed |= settings.Audience != audience;
            settings = settings with { Audience = audience };

            Field(T.TrophyStyle, stacked);
            var styles = new[] { TrophyCatchStyle.FishingIntense, TrophyCatchStyle.AchievementIntense };
            var style = Math.Max(0, Array.IndexOf(styles, settings.Style));
            var names = new[] { UiText.Get(T.TrophyStyleFishing), UiText.Get(T.TrophyStyleAchievement) };
            ImGui.SetNextItemWidth(Math.Max(1, Math.Min(ImGui.GetContentRegionAvail().X, ImGui.GetFontSize() * 22)));
            var styleChanged = GameThemeChrome.Combo("###TrophyCatchStyle", ref style, names, names.Length);
            changed |= styleChanged; replay |= styleChanged;
            settings = settings with { Style = styles[style] };
            var hint = UiText.Get(style == 0 ? T.TrophyStyleFishingHint : T.TrophyStyleAchievementHint);
            UiWidgets.Tooltip(hint);

            Field(T.TrophyScale, stacked);
            var scale = settings.ScalePercent;
            WidthBeside(T.TrophyScaleReset);
            changed |= ImGui.SliderInt("###TrophyCatchScale", ref scale, 80, 200, "%d%%");
            SameLineIfFits(T.TrophyScaleReset);
            if (UiWidgets.Button(UiText.Label(T.TrophyScaleReset, "TrophyScaleReset")))
            { scale = TrophyCatchSettings.DefaultScalePercent; changed = true; }
            settings = settings with { ScalePercent = scale };

            Field(T.TrophyDuration, stacked);
            var duration = settings.DurationSeconds;
            WidthBeside(T.TrophyDurationReset);
            var durationChanged = ImGui.SliderInt("###TrophyCatchDuration", ref duration,
                TrophyCatchAnimation.MinDurationSeconds, TrophyCatchAnimation.MaxDurationSeconds, UiText.Get(T.TrophyDurationFormat));
            UiWidgets.Tooltip(UiText.Get(T.TrophyDurationHint, TrophyCatchAnimation.MinDurationSeconds, TrophyCatchAnimation.MaxDurationSeconds));
            SameLineIfFits(T.TrophyDurationReset);
            if (UiWidgets.Button(UiText.Label(T.TrophyDurationReset, "TrophyDurationReset")))
            { duration = TrophyCatchAnimation.DefaultDurationSeconds; durationChanged = true; }
            changed |= durationChanged;
            replay |= durationChanged;
            settings = settings with { DurationSeconds = duration };

            Field(T.TrophyCatchPosition, stacked);
            UiWidgets.Tooltip(UiText.Get(T.TrophyCatchPositionHint));
            var x = settings.OffsetX;
            var y = settings.OffsetY;
            var axisLabelWidth = Math.Max(ImGui.CalcTextSize("X").X, ImGui.CalcTextSize("Y").X);
            var axisWidth = Math.Max(1, Math.Min(ImGui.GetFontSize() * 10,
                ImGui.GetContentRegionAvail().X - axisLabelWidth - ImGui.GetStyle().ItemInnerSpacing.X));
            changed |= Offset("X", "TrophyCatchOffsetX", T.TrophyCatchOffsetX, ref x, axisWidth);
            SameLineIfFits(axisWidth + axisLabelWidth + ImGui.GetStyle().ItemInnerSpacing.X);
            changed |= Offset("Y", "TrophyCatchOffsetY", T.TrophyCatchOffsetY, ref y, axisWidth);
            settings = settings with { OffsetX = Math.Clamp(x, -4000, 4000), OffsetY = Math.Clamp(y, -4000, 4000) };
            SameLineIfFits(T.TrophyCatchResetPosition);
            if (UiWidgets.Button(UiText.Label(T.TrophyCatchResetPosition, "TrophyCatchResetPosition")))
            { settings = settings with { OffsetX = 0, OffsetY = 0 }; changed = true; }
            UiWidgets.Tooltip(UiText.Get(T.TrophyCatchPositionHint));

            Field(T.TrophySound, stacked);
            UiWidgets.Tooltip(UiText.Get(T.TrophySoundHint));
            var soundEnabled = settings.SoundEnabled;
            changed |= ImGui.Checkbox(UiText.Label(T.TrophySoundEnabled, "TrophyCatchSoundEnabled"), ref soundEnabled);
            UiWidgets.Tooltip(UiText.Get(T.TrophySoundHint));
            SameLineIfFits(ImGui.GetFontSize() * 12);
            var sound = (int)settings.Sound;
            var soundNames = new[] { UiText.Get(T.TrophySoundA), UiText.Get(T.TrophySoundB), UiText.Get(T.TrophySoundC) };
            ImGui.SetNextItemWidth(Math.Max(1, Math.Min(ImGui.GetContentRegionAvail().X, ImGui.GetFontSize() * 18)));
            var soundChanged = GameThemeChrome.Combo("###TrophyCatchSound", ref sound, soundNames, soundNames.Length);
            changed |= soundChanged;
            replay |= soundChanged && soundEnabled;
            settings = settings with { SoundEnabled = soundEnabled, Sound = (TrophyCatchSound)sound };
            UiWidgets.Tooltip(UiText.Get(T.TrophySoundHint));
            if (sounds.State is not (TrophySoundState.Waiting or TrophySoundState.Ready or TrophySoundState.Played))
                ImGui.TextWrapped(UiText.Get(T.TrophySoundStatus, sounds.State));

            Field(T.TrophyPreviewTitle, stacked);
            replay |= UiWidgets.Button(UiText.Label(T.TrophyCatchPreview, "TrophyCatchPreview"));
            SameLineIfFits(T.TrophyCatchPreviewStop);
            if (UiWidgets.Button(UiText.Label(T.TrophyCatchPreviewStop, "TrophyCatchPreviewStop"))) StopPreview();
            SameLineIfFits(T.TrophyPreviewLegendary, true);
            replay |= ImGui.Checkbox(UiText.Label(T.TrophyPreviewLegendary, "TrophyPreviewLegendary"), ref legendary);
            SameLineIfFits(T.TrophyPreviewRepeat, true);
            replay |= ImGui.Checkbox(UiText.Label(T.TrophyPreviewRepeat, "TrophyPreviewRepeat"), ref repeat);
            ImGui.EndTable();
        }

        if (changed) preferences.SetTrophyCatch(settings, personal.Session, personal.SettingsRestoreRevision);
        if (replay)
        {
            preview = true;
            observer.ReplayPreview(repeat, legendary, personal.Session, personal.SettingsRestoreRevision);
        }
        if (preview) observer.Preview(personal.Session, personal.SettingsRestoreRevision);
        if (enabled && observer.View.State is TrophyCatchState.LogUnavailable or TrophyCatchState.Partial)
            ImGui.TextWrapped(UiText.Get(T.TrophyCatchUnavailable, observer.View.State));
    }

    private static bool BeginFields(string id, float labelWidth, out bool stacked)
    {
        var previewWidth = ButtonWidth(T.TrophyCatchPreview) + ButtonWidth(T.TrophyCatchPreviewStop)
            + CheckboxWidth(T.TrophyPreviewLegendary) + CheckboxWidth(T.TrophyPreviewRepeat) + ImGui.GetStyle().ItemSpacing.X * 3;
        stacked = ImGui.GetContentRegionAvail().X < labelWidth + Math.Max(previewWidth, ImGui.GetFontSize() * 18)
            + ImGui.GetStyle().CellPadding.X * 4;
        if (!ImGui.BeginTable(id, stacked ? 1 : 2, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.NoSavedSettings)) return false;
        if (!stacked) ImGui.TableSetupColumn("###Label", ImGuiTableColumnFlags.WidthFixed, labelWidth);
        ImGui.TableSetupColumn("###Control", ImGuiTableColumnFlags.WidthStretch);
        return true;
    }

    private static void Field(T key, bool stacked)
    {
        ImGui.TableNextRow(); ImGui.TableNextColumn();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(UiText.Get(key));
        if (!stacked) ImGui.TableNextColumn();
    }

    private static bool Offset(string axis, string id, T key, ref int value, float width)
    {
        ImGui.AlignTextToFramePadding(); ImGui.TextUnformatted(axis);
        UiWidgets.Tooltip(UiText.Get(key));
        ImGui.SameLine(0, ImGui.GetStyle().ItemInnerSpacing.X);
        ImGui.SetNextItemWidth(width);
        var changed = ImGui.InputInt($"###{id}", ref value, 5, 50);
        UiWidgets.Tooltip(UiText.Get(T.TrophyCatchPositionHint));
        return changed;
    }

    private static void Audience(T key, TrophyCatchAudience flag, ref TrophyCatchAudience audience)
    {
        var selected = audience.HasFlag(flag);
        if (!ImGui.Checkbox(UiText.Label(key, $"TrophyCatchAudience{flag}"), ref selected)) return;
        if (flag == TrophyCatchAudience.All) audience = selected ? flag : TrophyCatchAudience.None;
        else audience = selected ? (audience & ~TrophyCatchAudience.All) | flag : audience & ~flag;
    }

    private static float ButtonWidth(T key) => ImGui.CalcTextSize(UiText.Get(key)).X + ImGui.GetStyle().FramePadding.X * 2;

    private static float CheckboxWidth(T key) => ImGui.CalcTextSize(UiText.Get(key)).X + ImGui.GetFrameHeight() + ImGui.GetStyle().ItemInnerSpacing.X;

    private static void SameLineIfFits(T key, bool checkbox = false) => SameLineIfFits(checkbox ? CheckboxWidth(key) : ButtonWidth(key));

    private static void SameLineIfFits(float width)
    {
        var right = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
        if (ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X + width <= right) ImGui.SameLine();
    }

    private static void WidthBeside(T button)
    {
        var available = ImGui.GetContentRegionAvail().X;
        var reserved = ButtonWidth(button) + ImGui.GetStyle().ItemSpacing.X;
        var width = available >= reserved + ImGui.GetFontSize() * 10 ? available - reserved : available;
        ImGui.SetNextItemWidth(Math.Max(1, Math.Min(width, ImGui.GetFontSize() * 22)));
    }
}
