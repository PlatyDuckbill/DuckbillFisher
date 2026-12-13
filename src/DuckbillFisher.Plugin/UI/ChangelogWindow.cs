using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

/// <summary>Bundled release notes; read status is global and saved through the existing settings queue.</summary>
internal sealed class ChangelogWindow : Window
{
    private static readonly Version CurrentVersion = typeof(Plugin).Assembly.GetName().Version!;
    // Public release history plus the release candidate being prepared, newest first.
    // Keep the confirmed candidate unchanged when it is published.
    private static readonly ReleaseNotes[] PublishedReleases =
    [
        new(new(0, 10, 9, 0),
        [
            (FontAwesomeIcon.Clock, T.ChangelogCatchDuration),
            (FontAwesomeIcon.Star, T.ChangelogCatchLegendaryWater),
        ], new DateTimeOffset(2026, 12, 13, 16, 3, 0, TimeSpan.Zero)),
        new(new(0, 10, 8, 0), [(FontAwesomeIcon.Check, T.ChangelogFishTooltipCollection)],
            new DateTimeOffset(2026, 12, 13, 13, 43, 38, TimeSpan.Zero)),
        // Keep the existing catch-celebration text; the user requested only a version increment for 0.10.7.2.
        new(new(0, 10, 7, 2),
        [
            (FontAwesomeIcon.Fish, T.ChangelogCatchBanners),
            (FontAwesomeIcon.Users, T.ChangelogCatchAudience),
            (FontAwesomeIcon.Star, T.ChangelogCatchPresentations),
            (FontAwesomeIcon.ArrowsAlt, T.ChangelogCatchPreview),
            (FontAwesomeIcon.VolumeUp, T.ChangelogCatchSounds),
        ], new DateTimeOffset(2026, 12, 13, 9, 28, 45, TimeSpan.Zero), FeatureTitle: T.ChangelogCatchCelebrationsTitle, FeatureIcon: FontAwesomeIcon.Fish),
        new(new(0, 10, 6, 0),
        [
            (FontAwesomeIcon.BookOpen, T.ChangelogGuideAutoSync),
            (FontAwesomeIcon.ShieldAlt, T.ChangelogMovementProtectionModes),
            (FontAwesomeIcon.History, T.ChangelogCastEffectsRecords),
            (FontAwesomeIcon.List, T.ChangelogHistoryCompactRows),
            (FontAwesomeIcon.Link, T.ChangelogFishDoubleClickLinks),
            (FontAwesomeIcon.Bell, T.ChangelogSpotAlertConvenience),
        ], new DateTimeOffset(2026, 12, 9, 16, 36, 15, TimeSpan.Zero), FeatureTitle: T.ChangelogGuideRecordsTitle, FeatureIcon: FontAwesomeIcon.BookOpen),
        new(new(0, 10, 5, 2), [(FontAwesomeIcon.ShieldAlt, T.ChangelogMovementGuardStartup)],
            new DateTimeOffset(2026, 11, 25, 12, 17, 18, TimeSpan.Zero)),
        new(new(0, 10, 5, 1),
        [
            (FontAwesomeIcon.ShieldAlt, T.ChangelogMovementGuardReliability),
            (FontAwesomeIcon.Cog, T.ChangelogMovementGuardSettings),
            (FontAwesomeIcon.Stopwatch, T.ChangelogTimerSettingsToggle),
        ], new DateTimeOffset(2026, 11, 17, 12, 33, 6, TimeSpan.Zero), FeatureTitle: T.ChangelogFishingConvenienceTitle, FeatureIcon: FontAwesomeIcon.ShieldAlt),
        new(new(0, 10, 5, 0), [(FontAwesomeIcon.ShieldAlt, T.ChangelogMovementGuard)],
            new DateTimeOffset(2026, 11, 16, 16, 41, 50, TimeSpan.Zero), FeatureTitle: T.ChangelogMovementGuardTitle, FeatureIcon: FontAwesomeIcon.ShieldAlt),
        new(new(0, 10, 4, 0),
        [
            (FontAwesomeIcon.CompressArrowsAlt, T.ChangelogDetailResponsive),
            (FontAwesomeIcon.Fish, T.ChangelogGatheringSupplement),
            (FontAwesomeIcon.List, T.ChangelogHookYieldSupplement),
        ], new DateTimeOffset(2026, 11, 16, 13, 28, 41, TimeSpan.Zero), FeatureTitle: T.ChangelogDetailDataTitle, FeatureIcon: FontAwesomeIcon.Fish),
        new(new(0, 10, 3, 0),
        [
            (FontAwesomeIcon.CompressArrowsAlt, T.ChangelogDetailResponsive),
            (FontAwesomeIcon.Fish, T.ChangelogGatheringSupplement),
            (FontAwesomeIcon.List, T.ChangelogDoubleHookSupplement),
        ], new DateTimeOffset(2026, 11, 16, 13, 1, 55, TimeSpan.Zero), FeatureTitle: T.ChangelogDetailDataTitle, FeatureIcon: FontAwesomeIcon.Fish),
        new(new(0, 10, 2, 0),
        [
            (FontAwesomeIcon.Compass, T.ChangelogOceanGoals),
            (FontAwesomeIcon.List, T.ChangelogOceanPreparationSplit),
            (FontAwesomeIcon.InfoCircle, T.ChangelogOceanStockStates),
            (FontAwesomeIcon.CompressArrowsAlt, T.ChangelogOceanNarrow),
        ], new DateTimeOffset(2026, 11, 15, 15, 38, 12, TimeSpan.Zero), FeatureTitle: T.ChangelogOceanGoalsTitle, FeatureIcon: FontAwesomeIcon.Compass),
        new(new(0, 10, 1, 0),
        [
            (FontAwesomeIcon.Ship, T.ChangelogOceanBaitConditions),
            (FontAwesomeIcon.Fish, T.ChangelogOceanBaitIntuition),
            (FontAwesomeIcon.List, T.ChangelogOceanBaitPreparation),
        ], new DateTimeOffset(2026, 11, 15, 14, 4, 13, TimeSpan.Zero), FeatureTitle: T.ChangelogOceanBaitTitle, FeatureIcon: FontAwesomeIcon.Ship),
        new(new(0, 10, 0, 2),
        [
            (FontAwesomeIcon.Fish, T.ChangelogHookYieldExpansion),
            (FontAwesomeIcon.InfoCircle, T.ChangelogHookYieldEvidence),
        ], new DateTimeOffset(2026, 11, 15, 12, 58, 15, TimeSpan.Zero), FeatureTitle: T.ChangelogHookYieldTitle, FeatureIcon: FontAwesomeIcon.Fish),
        new(new(0, 10, 0, 1),
        [
            (FontAwesomeIcon.Palette, T.ChangelogSuiteControls),
            (FontAwesomeIcon.List, T.ChangelogSuiteDensity),
            (FontAwesomeIcon.History, T.ChangelogSuiteHistory),
        ], new DateTimeOffset(2026, 11, 15, 10, 32, 30, TimeSpan.Zero), FeatureTitle: T.ChangelogSuiteTitle, FeatureSummary: T.ChangelogSuiteSummary, FeatureIcon: FontAwesomeIcon.Palette, OtherEntries:
        [
            (FontAwesomeIcon.MousePointer, T.ChangelogTitleButtonBounds),
            (FontAwesomeIcon.Fish, T.ChangelogSuiteIcon),
        ]),
        // User-facing numbering: the already-published 0.10.0.0 feature release is presented as 0.9.1.0.
        // Its original tag/ZIP and actual published identity remain unchanged.
        new(new(0, 9, 1, 0),
        [
            (FontAwesomeIcon.MapMarkerAlt, T.ChangelogUndiscoveredMap),
            (FontAwesomeIcon.ArrowsAltH, T.ChangelogMenuWheel),
            (FontAwesomeIcon.CompressArrowsAlt, T.ChangelogCompactShortcuts),
        ], new DateTimeOffset(2026, 11, 14, 23, 35, 8, TimeSpan.Zero), FeatureTitle: T.ChangelogMapFeatureTitle, FeatureSummary: T.ChangelogMapFeatureSummary, FeatureIcon: FontAwesomeIcon.MapMarkerAlt),
        new(new(0, 9, 0, 0),
        [
            (FontAwesomeIcon.Ship, T.ChangelogOceanBeta),
            (FontAwesomeIcon.Filter, T.ChangelogOceanCandidates),
        ], new DateTimeOffset(2026, 11, 6, 12, 28, 36, TimeSpan.Zero),
            FeatureTitle: T.ChangelogOceanFeatureTitle, FeatureSummary: T.ChangelogOceanFeatureSummary, OtherEntries:
        [
            (FontAwesomeIcon.Fish, T.ChangelogMinimumGathering),
            (FontAwesomeIcon.List, T.ChangelogDeliveryTiers),
            (FontAwesomeIcon.Fish, T.ChangelogExpandedHookYield),
            (FontAwesomeIcon.Cog, T.ChangelogThemes),
            (FontAwesomeIcon.BookOpen, T.ChangelogFishingLogOrder),
        ], FeatureIcon: FontAwesomeIcon.Ship),
        new(new(0, 8, 0, 0),
        [
            (FontAwesomeIcon.Fish, T.ChangelogIntuitionProgress),
            (FontAwesomeIcon.PlusCircle, T.ChangelogSpawnAttemptsAuto),
        ], new DateTimeOffset(2026, 11, 5, 12, 37, 34, TimeSpan.Zero),
            FeatureTitle: T.ChangelogIntuitionFeatureTitle, FeatureSummary: T.ChangelogIntuitionFeatureSummary, OtherEntries:
        [
            (FontAwesomeIcon.Filter, T.ChangelogUnusedBaits),
            (FontAwesomeIcon.BookOpen, T.ChangelogFishLookup),
            (FontAwesomeIcon.List, T.ChangelogHookYieldGuide),
            (FontAwesomeIcon.History, T.ChangelogMultipleCatchQuantity),
        ], FeatureIcon: FontAwesomeIcon.Fish),
        new(new(0, 7, 0, 0),
        [
            (FontAwesomeIcon.SyncAlt, T.ChangelogDalamudUpdates),
            (FontAwesomeIcon.Language, T.ChangelogFirstRunLanguage),
            (FontAwesomeIcon.Clock, T.ChangelogLocalReleaseTime),
        ], new DateTimeOffset(2026, 11, 4, 14, 45, 0, TimeSpan.Zero),
            T.ChangelogGlobalFeatureTitle, T.ChangelogGlobalFeatureSummary, FeatureIcon: FontAwesomeIcon.Globe),
        new(new(0, 6, 0, 1), [(FontAwesomeIcon.Wrench, T.ChangelogDal4kr15039)], new DateTimeOffset(2026, 10, 31, 13, 40, 0, TimeSpan.Zero), FeatureTitle: T.ChangelogCompatibilityTitle, FeatureIcon: FontAwesomeIcon.Wrench),
        new(new(0, 6, 0, 0),
        [
            (FontAwesomeIcon.Compass, T.ChangelogRecommendationNow),
            (FontAwesomeIcon.Fish, T.ChangelogRecommendationPreparation),
            (FontAwesomeIcon.Star, T.ChangelogRecommendationRare),
            (FontAwesomeIcon.SyncAlt, T.ChangelogRecommendationRefresh),
        ], new DateTimeOffset(2026, 10, 26, 5, 34, 15, TimeSpan.Zero),
            FeatureTitle: T.ChangelogRecommendationFeatureTitle, FeatureSummary: T.ChangelogRecommendations, OtherEntries:
        [
            (FontAwesomeIcon.Bell, T.ChangelogCurrentSpotAlerts),
            (FontAwesomeIcon.Clock, T.ChangelogZeroAlerts),
            (FontAwesomeIcon.Link, T.ChangelogSpawnDetailLinks),
            (FontAwesomeIcon.BookOpen, T.ChangelogCollectionRefreshPrompt),
        ], FeatureIcon: FontAwesomeIcon.Compass),
        new(new(0, 5, 4, 0),
        [
            (FontAwesomeIcon.Edit, T.ChangelogFishNotes),
            (FontAwesomeIcon.PlusCircle, T.ChangelogFishAttempts),
            (FontAwesomeIcon.Link, T.ChangelogFishPresetLinks),
            (FontAwesomeIcon.FileArchive, T.ChangelogPortableBackups),
            (FontAwesomeIcon.Music, T.ChangelogManagedWav),
        ], new DateTimeOffset(2026, 10, 24, 9, 14, 50, TimeSpan.Zero),
            T.ChangelogPersonalFeatureTitle, T.ChangelogPersonalFeatureSummary,
        [
            (FontAwesomeIcon.Bell, T.ChangelogSpawnSettingsTab),
            (FontAwesomeIcon.Comments, T.ChangelogCastChannel),
            (FontAwesomeIcon.Save, T.ChangelogPresetConfirmation),
            (FontAwesomeIcon.Cog, T.ChangelogSettingsPolish),
        ], FontAwesomeIcon.Fish),
        new(new(0, 5, 3, 0),
        [
            (FontAwesomeIcon.VolumeUp, T.ChangelogFishingSounds),
            (FontAwesomeIcon.Trophy, T.ChangelogFirstCatchSounds),
        ], new DateTimeOffset(2026, 10, 23, 9, 41, 18, TimeSpan.Zero),
            FeatureTitle: T.ChangelogSoundFeatureTitle, FeatureSummary: T.ChangelogSoundFeatureSummary, OtherEntries:
        [
            (FontAwesomeIcon.Filter, T.ChangelogSpotFilterRetention),
            (FontAwesomeIcon.Cog, T.ChangelogTimerSettingsTabs),
        ], FeatureIcon: FontAwesomeIcon.VolumeUp),
        new(new(0, 5, 2, 0),
        [
            (FontAwesomeIcon.Bell, T.ChangelogCastAlerts),
            (FontAwesomeIcon.List, T.ChangelogTimerPresets),
            (FontAwesomeIcon.Stopwatch, T.ChangelogLureElapsed),
        ], new DateTimeOffset(2026, 10, 23, 9, 0, 25, TimeSpan.Zero),
            FeatureTitle: T.ChangelogCastFeatureTitle, FeatureSummary: T.ChangelogCastFeatureSummary, OtherEntries:
        [
            (FontAwesomeIcon.Save, T.ChangelogCollectionBackup),
            (FontAwesomeIcon.Fish, T.ChangelogTimerShortcuts),
            (FontAwesomeIcon.Wrench, T.ChangelogKr15039),
        ], FeatureIcon: FontAwesomeIcon.Bell),
        new(new(0, 5, 1, 0),
        [
            (FontAwesomeIcon.Clock, T.ChangelogFishingBuffTimers),
            (FontAwesomeIcon.Filter, T.ChangelogRemainingTimeFilter),
            (FontAwesomeIcon.Filter, T.ChangelogUpcomingTimeRange),
            (FontAwesomeIcon.Eraser, T.ChangelogEmptyTimeFilters),
        ], new DateTimeOffset(2026, 10, 21, 16, 22, 12, TimeSpan.Zero), FeatureTitle: T.ChangelogTimerFeatureTitle, FeatureSummary: T.ChangelogTimerFeatureSummary, FeatureIcon: FontAwesomeIcon.Clock),
    ];
    private readonly ReleaseNotes[] releases = PublishedReleases.Where(release => release.Version <= CurrentVersion).ToArray();
    private readonly FishPreferences preferences;
    private bool contentShown;
    private bool acknowledged;
    private bool resetScroll;
    public bool IsUnread => !acknowledged && (!Version.TryParse(preferences.View.LastSeenChangelogVersion, out var seen) || seen < CurrentVersion);

    public ChangelogWindow(FishPreferences preferences) : base("DuckbillFisher###DuckbillFisher.Changelog")
    {
        this.preferences = preferences;
        IsOpen = false;
        Size = new Vector2(640, 580);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(360, 300), MaximumSize = new Vector2(float.MaxValue),
        };
        BgAlpha = UiWidgets.BackgroundAlpha;
        Flags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
    }

    public void ShowIfUnread()
    {
        if (IsUnread) IsOpen = true;
    }

    public override void PreDraw()
    {
        UiText.SetLanguage(preferences.View.Language);
        WindowName = $"{UiText.Get(T.ChangelogTitle)}###DuckbillFisher.Changelog";
    }

    public override void OnOpen() { contentShown = false; resetScroll = true; }

    public override void OnClose()
    {
        // Hidden/collapsed windows and unloading alone do not acknowledge unread notes.
        if (contentShown)
        {
            acknowledged = true;
            preferences.MarkChangelogSeen(CurrentVersion);
        }
    }

    public override void Draw()
    {
        using var contentStyle = GameThemeChrome.Content();
        GameThemeChrome.WindowSurface();
        if (ImGui.BeginChild("ChangelogContent", new Vector2(0, -ImGui.GetFrameHeightWithSpacing())))
        {
            if (resetScroll) { ImGui.SetScrollY(0); resetScroll = false; }
            UiWidgets.TextColored(UiThemeScope.Current?.Text ?? new Vector4(1, 0.8f, 0.32f, 1), UiText.Get(T.ChangelogVersion, CurrentVersion));
            ImGui.Separator();
            ImGui.TextWrapped(UiText.Get(T.ChangelogPublishedHint, releases.Length));
            ImGui.Spacing();
            for (var i = 0; i < releases.Length; i++)
            {
                var release = releases[i];
                var label = $"{UiText.Get(T.ChangelogRelease, release.Version)}###ReleaseNotes.{release.Version}";
                if (!UiWidgets.Disclosure(label, i == 0 ? ImGuiTreeNodeFlags.DefaultOpen : ImGuiTreeNodeFlags.None)) continue;
                if (release.PublishedAtUtc is { } publishedAt)
                    ImGui.TextDisabled(UiText.Get(T.ChangelogPublishedAt, publishedAt.ToLocalTime()));
                else ImGui.TextDisabled(UiText.Get(T.ChangelogInDevelopment));
                ImGui.Spacing();
                if (release.FeatureTitle is { } title)
                {
                    GameThemeChrome.FeatureTitle(UiText.Get(title));
                    if (release.FeatureSummary is { } summary) ImGui.TextWrapped(UiText.Get(summary));
                    ImGui.Separator();
                    ImGui.Spacing();
                }
                foreach (var (icon, text) in release.Entries) Entry(icon, text);
                if (i == 0) contentShown = true;
                if (release.OtherEntries is { Length: > 0 } other)
                {
                    GameThemeChrome.SectionLabel(UiText.Get(T.ChangelogOtherImprovements));
                    foreach (var (icon, text) in other) Entry(icon, text);
                }
            }
            ImGui.Spacing();
            ImGui.TextWrapped(UiText.Get(T.ChangelogReopenHint));
            if (!preferences.View.CanEdit || preferences.View.Error?.Key == T.PreferencesSaveFailed)
                ImGui.TextWrapped(UiText.Get(T.ChangelogUnsaved));
        }
        ImGui.EndChild();
        if (UiWidgets.Button(UiText.Label(T.ChangelogDismiss, "DismissChangelog"))) IsOpen = false;
    }

    private static void Entry(FontAwesomeIcon icon, T key) => GameThemeChrome.Note(UiText.Get(key));

    private sealed record ReleaseNotes(Version Version, (FontAwesomeIcon Icon, T Text)[] Entries, DateTimeOffset? PublishedAtUtc = null,
        T? FeatureTitle = null, T? FeatureSummary = null, (FontAwesomeIcon Icon, T Text)[]? OtherEntries = null,
        FontAwesomeIcon FeatureIcon = FontAwesomeIcon.ChartBar);
}
