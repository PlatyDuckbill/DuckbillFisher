using Dalamud.Bindings.ImGui;
using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

internal sealed class TrophyCatchPanel(TrophyCatchObserver observer, TrophyCatchSounds sounds, FishPreferences preferences)
{
    private bool preview;
    private bool repeat, legendary = true;
    private TrophyCatchPreviewOptions comparison = TrophyCatchPreviewOptions.Presets[0];
    private int previewPreset;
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
        SameLineIfFits(T.TrophyCatchParty, true); Audience(T.TrophyCatchParty, TrophyCatchAudience.Party, ref audience);
        SameLineIfFits(T.TrophyCatchFriends, true); Audience(T.TrophyCatchFriends, TrophyCatchAudience.Friends, ref audience);
        SameLineIfFits(T.TrophyCatchAll, true); Audience(T.TrophyCatchAll, TrophyCatchAudience.All, ref audience);
        changed |= settings.Audience != audience;
        settings = settings with { Audience = audience };
        UiWidgets.Tooltip(UiText.Get(T.TrophyCatchAudienceHint));
        var styles = new[] { TrophyCatchStyle.Achievement, TrophyCatchStyle.AchievementIntense,
            TrophyCatchStyle.Fishing, TrophyCatchStyle.FishingIntense };
        var style = Math.Max(0, Array.IndexOf(styles, settings.Style));
        var styleNames = new[] { UiText.Get(T.TrophyStyleAchievement), UiText.Get(T.TrophyStyleAchievementIntense),
            UiText.Get(T.TrophyStyleFishing), UiText.Get(T.TrophyStyleFishingIntense) };
        ImGui.TextUnformatted(UiText.Get(T.TrophyStyle));
        ImGui.SetNextItemWidth(Math.Min(ImGui.GetContentRegionAvail().X, ImGui.GetFontSize() * 20));
        var replay = GameThemeChrome.Combo("###TrophyCatchStyle", ref style, styleNames, styleNames.Length);
        changed |= replay;
        settings = settings with { Style = styles[style] };
        ImGui.TextWrapped(UiText.Get(settings.Style switch
        {
            TrophyCatchStyle.AchievementIntense => T.TrophyStyleAchievementIntenseHint,
            TrophyCatchStyle.Fishing => T.TrophyStyleFishingHint,
            TrophyCatchStyle.FishingIntense => T.TrophyStyleFishingIntenseHint,
            _ => T.TrophyStyleAchievementHint,
        }));
        var scale = settings.ScalePercent;
        ImGui.TextUnformatted(UiText.Get(T.TrophyScale));
        ImGui.SetNextItemWidth(Math.Min(ImGui.GetContentRegionAvail().X, ImGui.GetFontSize() * 20));
        changed |= ImGui.SliderInt("###TrophyCatchScale", ref scale, 80, 200, "%d%%");
        SameLineIfFits(T.TrophyScaleReset);
        if (UiWidgets.Button(UiText.Label(T.TrophyScaleReset, "TrophyScaleReset")))
        { scale = TrophyCatchSettings.DefaultScalePercent; changed = true; }
        settings = settings with { ScalePercent = scale };
        var soundEnabled = settings.SoundEnabled;
        changed |= ImGui.Checkbox(UiText.Label(T.TrophySoundEnabled, "TrophyCatchSoundEnabled"), ref soundEnabled);
        var sound = (int)settings.Sound;
        var soundNames = new[] { UiText.Get(T.TrophySoundA), UiText.Get(T.TrophySoundB), UiText.Get(T.TrophySoundC) };
        ImGui.TextUnformatted(UiText.Get(T.TrophySound));
        ImGui.SetNextItemWidth(Math.Min(ImGui.GetContentRegionAvail().X, ImGui.GetFontSize() * 20));
        changed |= GameThemeChrome.Combo("###TrophyCatchSound", ref sound, soundNames, soundNames.Length);
        settings = settings with { SoundEnabled = soundEnabled, Sound = (TrophyCatchSound)sound };
        UiWidgets.Tooltip(UiText.Get(T.TrophySoundHint));
        if (UiWidgets.Button(UiText.Label(T.TrophySoundPreview, "TrophySoundPreview")))
            sounds.Preview(settings.Sound, legendary, personal.Session, personal.SettingsRestoreRevision);
        if (sounds.State is not (TrophySoundState.Waiting or TrophySoundState.Ready or TrophySoundState.Played))
            ImGui.TextWrapped(UiText.Get(T.TrophySoundStatus, sounds.State));
        var x = settings.OffsetX;
        var y = settings.OffsetY;
        OffsetWidth(T.TrophyCatchOffsetX);
        changed |= ImGui.InputInt(UiText.Label(T.TrophyCatchOffsetX, "TrophyCatchOffsetX"), ref x, 5, 50);
        OffsetWidth(T.TrophyCatchOffsetY);
        changed |= ImGui.InputInt(UiText.Label(T.TrophyCatchOffsetY, "TrophyCatchOffsetY"), ref y, 5, 50);
        settings = settings with { OffsetX = Math.Clamp(x, -4000, 4000), OffsetY = Math.Clamp(y, -4000, 4000) };
        UiWidgets.Tooltip(UiText.Get(T.TrophyCatchPositionHint));
        replay |= DrawComparison(settings);
        replay |= ImGui.Checkbox(UiText.Label(T.TrophyPreviewRepeat, "TrophyPreviewRepeat"), ref repeat);
        SameLineIfFits(T.TrophyPreviewLegendary, true);
        replay |= ImGui.Checkbox(UiText.Label(T.TrophyPreviewLegendary, "TrophyPreviewLegendary"), ref legendary);
        replay |= UiWidgets.Button(UiText.Label(T.TrophyCatchPreview, "TrophyCatchPreview"));
        SameLineIfFits(T.TrophyCatchPreviewStop);
        if (UiWidgets.Button(UiText.Label(T.TrophyCatchPreviewStop, "TrophyCatchPreviewStop"))) StopPreview();
        SameLineIfFits(T.TrophyCatchResetPosition);
        if (UiWidgets.Button(UiText.Label(T.TrophyCatchResetPosition, "TrophyCatchResetPosition")))
        { settings = settings with { OffsetX = 0, OffsetY = 0 }; changed = true; }
        if (changed) preferences.SetTrophyCatch(settings, personal.Session, personal.SettingsRestoreRevision);
        if (replay)
        {
            preview = true;
            observer.ReplayPreview(repeat, legendary, comparison, personal.Session, personal.SettingsRestoreRevision);
        }
        if (preview) observer.Preview(personal.Session, personal.SettingsRestoreRevision);
        if (enabled && observer.View.State is TrophyCatchState.LogUnavailable or TrophyCatchState.Partial)
            ImGui.TextWrapped(UiText.Get(T.TrophyCatchUnavailable, observer.View.State));
    }

    private bool DrawComparison(TrophyCatchSettings settings)
    {
        var changed = false;
        var fishing = TrophyCatchVisuals.IsFishing(settings.Style);
        ImGui.TextWrapped(UiText.Get(T.TrophyPreviewLabHint));
        ImGui.BeginDisabled(!fishing);
        var preset = previewPreset;
        var selected = ComparisonCombo(T.TrophyPreviewPreset, "TrophyPreviewPreset", ref preset, TrophyCatchPreviewOptions.PresetNames);
        if (UiWidgets.Button(UiText.Label(T.TrophyPreviewPrevious, "TrophyPreviewPrevious")))
        { preset = (previewPreset + TrophyCatchPreviewOptions.Presets.Length - 1) % TrophyCatchPreviewOptions.Presets.Length; selected = true; }
        SameLineIfFits(T.TrophyPreviewNext);
        if (UiWidgets.Button(UiText.Label(T.TrophyPreviewNext, "TrophyPreviewNext")))
        { preset = previewPreset >= TrophyCatchPreviewOptions.Presets.Length ? 0
            : (previewPreset + 1) % TrophyCatchPreviewOptions.Presets.Length; selected = true; }
        if (selected)
        {
            previewPreset = preset;
            if (preset < TrophyCatchPreviewOptions.Presets.Length) comparison = TrophyCatchPreviewOptions.Presets[preset];
            changed = true;
        }
        var design = (int)comparison.Design;
        var splash = (int)comparison.Splash;
        var custom = ComparisonCombo(T.TrophyPreviewDesign, "TrophyPreviewDesign", ref design, TrophyCatchPreviewOptions.DesignNames);
        custom |= ComparisonCombo(T.TrophyPreviewSplash, "TrophyPreviewSplash", ref splash, TrophyCatchPreviewOptions.SplashNames);
        ImGui.EndDisabled();
        var copy = (int)comparison.Copy;
        custom |= ComparisonCombo(T.TrophyPreviewCopy, "TrophyPreviewCopy", ref copy, TrophyCatchPreviewOptions.CopyNames);
        UiWidgets.Tooltip(UiText.Get(T.TrophyPreviewCopyHint));
        if (custom)
        {
            comparison = new((TrophyBannerDesign)design, (TrophySplashDetail)splash, (TrophyCopyTone)copy);
            previewPreset = TrophyCatchPreviewOptions.Presets.Length;
        }
        return changed || custom;
    }

    private static bool ComparisonCombo(T key, string id, ref int selected, TextKey[] choices)
    {
        ImGui.TextUnformatted(UiText.Get(key));
        var names = choices.Select(key => UiText.Get(key)).ToArray();
        ImGui.SetNextItemWidth(Math.Min(ImGui.GetContentRegionAvail().X, ImGui.GetFontSize() * 23));
        return GameThemeChrome.Combo($"###{id}", ref selected, names, names.Length);
    }

    private static void Audience(T key, TrophyCatchAudience flag, ref TrophyCatchAudience audience)
    {
        var selected = audience.HasFlag(flag);
        if (!ImGui.Checkbox(UiText.Label(key, $"TrophyCatchAudience{flag}"), ref selected)) return;
        if (flag == TrophyCatchAudience.All) audience = selected ? flag : TrophyCatchAudience.None;
        else audience = selected ? (audience & ~TrophyCatchAudience.All) | flag : audience & ~flag;
    }

    private static void SameLineIfFits(T key, bool checkbox = false)
    {
        var style = ImGui.GetStyle();
        var width = ImGui.CalcTextSize(UiText.Get(key)).X + (checkbox ? ImGui.GetFrameHeight() + style.ItemInnerSpacing.X : style.FramePadding.X * 2);
        var right = ImGui.GetWindowPos().X + ImGui.GetWindowContentRegionMax().X;
        if (ImGui.GetItemRectMax().X + style.ItemSpacing.X + width <= right) ImGui.SameLine();
    }

    private static void OffsetWidth(T key) => ImGui.SetNextItemWidth(Math.Max(ImGui.GetFrameHeight() * 3,
        Math.Min(ImGui.GetFontSize() * 12, ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(UiText.Get(key)).X - ImGui.GetStyle().ItemInnerSpacing.X)));
}
