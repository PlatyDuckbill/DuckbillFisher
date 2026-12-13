using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using DuckbillFisher.Plugin.Localization;

namespace DuckbillFisher.Plugin;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/duckbillfisher";
    private const string ShortCommand = "/dbfs";
    private readonly bool shortCommandRegistered;
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commandManager;
    private readonly CommandInfo commandInfo;
    private readonly WindowSystem windows = new("DuckbillFisher");
    private readonly MainWindow mainWindow;
    private readonly FishingActivityProbe fishingObserver;
    private readonly FishGuideDiagnostics fishGuide;
    private readonly FishCatalog fishCatalog;
    private readonly FishingMapService fishingMap;
    private readonly FishingNoteMapService fishingNoteMap;
    private readonly FishPreferences fishPreferences;
    private readonly ManagedSoundLibrary soundLibrary;
    private readonly SettingsBackup settingsBackup;
    private readonly SettingsBackupPanel backupPanel;
    private readonly FishCollectionObserver fishCollection;
    private readonly FishTooltipCollection fishTooltipCollection;
    private readonly FishingItemLinkService itemLinks;
    private readonly FishingRegionObserver fishingRegion;
    private readonly SpawnAlerts spawnAlerts;
    private readonly CurrentSpotAlerts currentSpotAlerts;
    private readonly TrophyCatchObserver trophyCatches;
    private readonly TrophyCatchSounds trophySounds;
    private readonly SpawnAlertOutput alertOutput;
    private readonly SpawnAlertsPanel spawnAlertsPanel;
    private readonly CompactFishObserver compactObserver;
    private readonly CompactFishWindow compactWindow;
    private readonly FishDetailWindow detailWindow;
    private readonly FishDetailWindow compareDetailWindow;
    private readonly FishGuideOpenService guideOpener;
    private readonly FishingTracker fishingTracker;
    private readonly NativeFishingMovementGuard movementGuard;
    private readonly CastingTimerWindow timerWindow;
    private readonly FishingBuffObserver fishingBuffs;
    private readonly CastingTimerNotifications timerNotifications;
    private readonly FishingSoundNotifications fishingSounds;
    private readonly CastingTimerSettingsWindow timerSettings;
    private readonly BaitStockObserver baitStock;
    private readonly BaitPreparation baitPreparation;
    private readonly BaitUiProbe baitUiProbe;
    private readonly BaitFinder baitFinder;
    private readonly CollectionProgress collectionProgress;
    private readonly SpawnSchedule schedule;
    private readonly FishRecommendationService recommendations;
    private readonly SpawnAttemptObserver spawnAttempts;
    private readonly FishDetailAccess detailAccess;
    private readonly IntuitionProgress intuitionProgress;
    private readonly OceanFishing ocean;
    private bool disposed;

    public Plugin(IDalamudPluginInterface pluginInterface, ICommandManager commandManager, ICondition conditions,
        IClientState clientState, IPlayerState playerState, IDataManager dataManager, IGameGui gameGui, IFramework framework,
        ITextureProvider textureProvider, IPluginLog log, IChatGui chat, IGameInventory inventory, IAddonLifecycle addonLifecycle,
        IObjectTable objectTable, IContextMenu contextMenu, IGameInteropProvider interop)
    {
        this.pluginInterface = pluginInterface;
        this.commandManager = commandManager;
        var defaultLanguage = UiText.DefaultFor(dataManager.Language, pluginInterface.UiLanguage);
        UiText.SetLanguage(defaultLanguage);
        ClientNameOrder.Initialize(dataManager.Language);

        commandInfo = new CommandInfo(OnCommand) { HelpMessage = UiText.Get(TextKey.CommandHelp) };
        if (!commandManager.AddHandler(Command, commandInfo))
            throw new InvalidOperationException(UiText.Get(TextKey.CommandConflict, Command));

        fishCatalog = new FishCatalog(dataManager, framework);
        var collectionReader = new NativeFishCollectionReader(framework, dataManager.Language);
        fishGuide = new FishGuideDiagnostics(clientState, playerState, fishCatalog, gameGui, framework, collectionReader);
        fishingMap = new FishingMapService(gameGui, clientState, playerState, framework);
        fishingNoteMap = new(addonLifecycle, framework, clientState, playerState, dataManager, gameGui, fishCatalog, fishingMap, log);
        fishGuide.FishingNoteMapReport = fishingNoteMap.CreateReport;
        fishPreferences = new FishPreferences(pluginInterface, clientState, playerState, framework, log, defaultLanguage);
        var managedSounds = new ManagedSoundFiles(pluginInterface.GetPluginConfigDirectory());
        soundLibrary = new ManagedSoundLibrary(fishPreferences, managedSounds, framework);
        settingsBackup = new SettingsBackup(fishPreferences, managedSounds, soundLibrary, framework);
        backupPanel = new SettingsBackupPanel(settingsBackup, fishPreferences);
        var activityReader = new NativeFishingActivityReader(framework);
        movementGuard = new(interop, framework, clientState, playerState, conditions, fishPreferences, activityReader, log);
        fishingObserver = new FishingActivityProbe(conditions, clientState, playerState, framework, chat,
            dataManager, fishPreferences, activityReader);
        fishCollection = new FishCollectionObserver(fishPreferences, fishCatalog, collectionReader, dataManager, gameGui, chat, framework, log);
        fishTooltipCollection = new(gameGui, framework, addonLifecycle, fishCatalog, fishPreferences, fishCollection,
            dataManager, textureProvider, log);
        guideOpener = new FishGuideOpenService(gameGui, clientState, playerState, framework, fishPreferences, fishCatalog, collectionReader,
            fishCollection, conditions, addonLifecycle, log);
        fishGuide.GuideSyncReport = guideOpener.CreateReport;
        fishingTracker = new FishingTracker(clientState, playerState, conditions, framework, chat, dataManager,
            fishPreferences, fishCatalog, fishCollection, activityReader,
            new FishingHistoryStore(pluginInterface.GetPluginConfigDirectory(), (writes, deletes, blocked) =>
                log.Warning("FishingHistoryDrainIncomplete: Writes={Writes}; Deletes={Deletes}; ReadBlocked={ReadBlocked}", writes, deletes, blocked)));
        itemLinks = new FishingItemLinkService(chat, framework, fishPreferences);
        fishingRegion = new FishingRegionObserver(clientState, conditions, dataManager, framework);
        alertOutput = new SpawnAlertOutput(framework, chat, fishPreferences, log);
        timerNotifications = new CastingTimerNotifications(fishingTracker, fishPreferences, alertOutput, framework, log);
        fishingSounds = new FishingSoundNotifications(fishingTracker, fishCollection, fishCatalog, fishPreferences, alertOutput, framework, log);
        soundLibrary.Reload = (slot, session) =>
        {
            if (slot == SoundSlot.SpawnAlert) alertOutput.ReloadCustomSound();
            else fishingSounds.Reload(slot switch
            {
                SoundSlot.Bite => FishingSoundKind.Bite,
                SoundSlot.BigFish => FishingSoundKind.BigFish,
                _ => FishingSoundKind.LegendaryFish,
            }, session);
        };
        settingsBackup.Restored = session =>
        {
            foreach (var slot in ManagedSoundFiles.Slots) soundLibrary.Reload?.Invoke(slot, session);
        };
        spawnAlerts = new SpawnAlerts(fishCatalog, fishPreferences, fishCollection, framework, alertOutput, log);
        baitStock = new BaitStockObserver(inventory, clientState, playerState, conditions, framework, fishPreferences);
        var preparationQuery = new CatalogQueryState(fishPreferences.View.Catalog);
        baitPreparation = new BaitPreparation(fishCatalog, fishPreferences, fishCollection, fishingRegion, preparationQuery, framework);
        var baitReader = new NativeBaitUiReader(gameGui, framework, dataManager);
        baitFinder = new BaitFinder(framework, addonLifecycle, fishPreferences, baitStock, baitReader, () =>
            {
                var personal = fishPreferences.View;
                if (!personal.HasCharacter || !clientState.IsLoggedIn || !playerState.IsLoaded || playerState.ContentId != personal.CharacterId)
                    return null;
                var sample = activityReader.Read(personal.CharacterId, playerState.ClassJob.RowId == FishingGameIds.FisherJob);
                return sample.Availability == FishingReadState.Ready ? sample.EquippedBait : null;
            });
        baitUiProbe = new BaitUiProbe(gameGui, framework, addonLifecycle, fishPreferences, baitReader, baitFinder);
        var preparationPanel = new BaitPreparationPanel(baitPreparation, baitStock, fishPreferences, textureProvider, itemLinks, baitUiProbe);
        var preparationWindow = new BaitPreparationWindow(preparationPanel);
        var detailPanel = new FishDetailPanel(fishPreferences, textureProvider, fishingMap, new FishingConditionPanel(textureProvider, itemLinks, baitStock, baitFinder));
        detailWindow = new FishDetailWindow(fishCatalog, fishPreferences, fishCollection, detailPanel, guideOpener);
        detailAccess = new(fishCatalog, fishPreferences, contextMenu, framework, log, detailWindow.Show);
        compareDetailWindow = new FishDetailWindow(fishCatalog, fishPreferences, fishCollection, detailPanel, guideOpener, comparison: true);
        detailPanel.OpenRelated = (origin, itemId) =>
        {
            if (!fishCatalog.View.RelatedRows.TryGetValue(itemId, out var fish)) return;
            if (compareDetailWindow.IsOpen && compareDetailWindow.SelectedId == origin) compareDetailWindow.Navigate(fish);
            else compareDetailWindow.Show(fish);
        };
        ocean = new(dataManager, clientState, playerState, conditions, framework, fishPreferences, fishCatalog, log, objectTable);
        var spotFishWindow = new SpotFishWindow(fishingTracker, fishCatalog, fishPreferences, fishCollection, textureProvider, fishingMap, detailWindow.Show, ocean, itemLinks);
        fishingBuffs = new FishingBuffObserver(objectTable, clientState, playerState, conditions, framework, dataManager,
            fishPreferences);
        fishingTracker.ReadCastEffects = fishingBuffs.ReadCastEffects;
        intuitionProgress = new(fishingTracker, fishCatalog, fishPreferences, objectTable, clientState, playerState, conditions, framework, inventory);
        timerWindow = new CastingTimerWindow(fishingTracker, fishingBuffs, intuitionProgress, textureProvider, detailWindow.Show, spotFishWindow.Toggle, ocean);
        timerSettings = new CastingTimerSettingsWindow(fishPreferences, alertOutput, fishingSounds, soundLibrary);
        detailPanel.ShowTimerPresets = timerSettings.OpenPresets;
        timerWindow.ToggleSettings = timerSettings.Toggle;
        compactObserver = new CompactFishObserver(fishCatalog, fishPreferences, framework, fishCollection, fishingRegion);
        compactWindow = new CompactFishWindow(compactObserver, fishPreferences, fishCollection, textureProvider, detailWindow.Show, fishingMap, itemLinks);
        spawnAlertsPanel = new SpawnAlertsPanel(fishPreferences, spawnAlerts, alertOutput, fishCollection, textureProvider,
            fishCatalog, detailPanel, fishingMap, soundLibrary, itemLinks);
        collectionProgress = new CollectionProgress(fishCatalog, fishPreferences, fishCollection, framework);
        schedule = new SpawnSchedule(fishCatalog, fishPreferences, fishCollection, fishingRegion, preparationQuery, framework, log);
        recommendations = new(fishCatalog, fishPreferences, fishCollection, framework, log);
        currentSpotAlerts = new(fishingTracker, fishCatalog, fishPreferences, fishCollection, alertOutput, framework, log);
        trophyCatches = new(chat, framework, clientState, playerState, conditions, objectTable, dataManager,
            fishCatalog, fishPreferences, log);
        trophySounds = new(trophyCatches, fishPreferences, framework, dataManager, log);
        var trophyCatchPanel = new TrophyCatchPanel(trophyCatches, trophySounds, fishPreferences);
        var trophyCatchBanner = new TrophyCatchBanner(trophyCatches, fishPreferences, textureProvider);
        spawnAttempts = new(fishingTracker, fishCatalog, fishPreferences, fishCollection, framework);
        alertOutput.ShowDetail = id =>
        {
            if (fishCatalog.View.RowsById.TryGetValue(id, out var fish)) detailWindow.Show(fish);
        };
        var collectionFishWindow = new CollectionProgressFishWindow(collectionProgress, fishCatalog, fishPreferences,
            fishCollection, textureProvider, fishingMap, detailWindow.Show, itemLinks);
        mainWindow = new MainWindow(fishingObserver, fishGuide, new FishListPanel(fishCatalog, textureProvider, detailPanel,
                fishPreferences, fishCollection, fishingRegion, fishingMap, preparationQuery, () => preparationWindow.IsOpen = true, detailWindow.Show, itemLinks),
            spawnAlertsPanel, fishPreferences,
            () => commandInfo.HelpMessage = UiText.Get(TextKey.CommandHelp),
            new FishingHistoryBrowser(fishingTracker, fishCatalog, new FishingHistoryPanel(fishingTracker, textureProvider, detailWindow.Show)),
            new CollectionProgressPanel(collectionProgress, fishCatalog, fishPreferences, collectionFishWindow.Show),
            new SpawnSchedulePanel(schedule, fishCatalog, fishPreferences, textureProvider, detailWindow.Show, fishingMap), backupPanel,
            new FishRecommendationPanel(recommendations, fishCatalog, fishPreferences, fishCollection, detailWindow.Show, fishingMap, textureProvider, itemLinks),
            fishCollection, guideOpener, new OceanFishingPanel(ocean, fishPreferences, baitStock, baitFinder, textureProvider, spotFishWindow.Toggle), movementGuard, trophyCatchPanel);
        mainWindow.ShowCompact = compactWindow.Toggle;
        mainWindow.ShowTimer = timerWindow.Toggle;
        var changelogWindow = new ChangelogWindow(fishPreferences);
        mainWindow.ShowChangelog = () => changelogWindow.IsOpen = true;
        mainWindow.HasUnreadChangelog = () => changelogWindow.IsUnread;
        mainWindow.ShowUnreadChangelog = changelogWindow.ShowIfUnread;
        compactWindow.ShowMain = mainWindow.Toggle;
        windows.AddWindow(mainWindow);
        windows.AddWindow(compactWindow);
        windows.AddWindow(detailWindow);
        windows.AddWindow(detailAccess);
        windows.AddWindow(compareDetailWindow);
        windows.AddWindow(timerWindow);
        windows.AddWindow(timerSettings);
        windows.AddWindow(spotFishWindow);
        windows.AddWindow(collectionFishWindow);
        windows.AddWindow(preparationWindow);
        windows.AddWindow(changelogWindow);
        windows.AddWindow(trophyCatchBanner);
        pluginInterface.UiBuilder.Draw += DrawWindows;
        pluginInterface.UiBuilder.Draw += baitFinder.DrawOverlay;
        pluginInterface.UiBuilder.Draw += fishTooltipCollection.Draw;
        pluginInterface.UiBuilder.OpenMainUi += OpenMainUi;
        pluginInterface.UiBuilder.OpenConfigUi += mainWindow.OpenSettings;
        shortCommandRegistered = commandManager.AddHandler(ShortCommand, commandInfo);
        if (!shortCommandRegistered)
            log.Warning("{CommandConflict}", UiText.Get(TextKey.CommandConflict, ShortCommand));
    }

    private void OnCommand(string command, string arguments)
    {
        var action = arguments.Trim();
        if (action.Equals("compact", StringComparison.OrdinalIgnoreCase) || action.Equals("cl", StringComparison.OrdinalIgnoreCase)) compactWindow.Toggle();
        else if (action.Equals("timer", StringComparison.OrdinalIgnoreCase) || action.Equals("ct", StringComparison.OrdinalIgnoreCase)) timerWindow.Toggle();
        else if (action.Length > 0) detailAccess.Search(action);
        else mainWindow.Toggle();
    }

    private void OpenMainUi() => mainWindow.IsOpen = true;

    private void DrawWindows()
    {
        var settings = fishPreferences.View;
        var appearance = mainWindow.ResolveAppearance(settings);
        UiScale.Draw(windows, settings.UiScalePercent, settings.Theme, appearance.Brightness, appearance.Depth, appearance.Transparency);
    }

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        movementGuard.Dispose();
        pluginInterface.UiBuilder.Draw -= DrawWindows;
        pluginInterface.UiBuilder.Draw -= baitFinder.DrawOverlay;
        pluginInterface.UiBuilder.Draw -= fishTooltipCollection.Draw;
        pluginInterface.UiBuilder.OpenMainUi -= OpenMainUi;
        pluginInterface.UiBuilder.OpenConfigUi -= mainWindow.OpenSettings;
        commandManager.RemoveHandler(Command);
        if (shortCommandRegistered) commandManager.RemoveHandler(ShortCommand);
        backupPanel.Dispose();
        settingsBackup.Dispose();
        soundLibrary.Dispose();
        compactObserver.Dispose();
        collectionProgress.Dispose();
        schedule.Dispose();
        recommendations.Dispose();
        ocean.Dispose();
        baitPreparation.Dispose();
        baitStock.Dispose();
        baitUiProbe.Dispose();
        baitFinder.Dispose();
        spawnAlerts.Dispose();
        currentSpotAlerts.Dispose();
        trophySounds.Dispose();
        trophyCatches.Dispose();
        spawnAttempts.Dispose();
        detailAccess.Dispose();
        intuitionProgress.Dispose();
        timerNotifications.Dispose();
        timerSettings.Dispose();
        fishingSounds.Dispose();
        spawnAlertsPanel.Dispose();
        alertOutput.Dispose();
        fishingObserver.Dispose();
        fishingTracker.Dispose();
        fishingBuffs.Dispose();
        fishGuide.Dispose();
        fishingNoteMap.Dispose();
        guideOpener.Dispose();
        fishCatalog.Dispose();
        fishingMap.Dispose();
        fishTooltipCollection.Dispose();
        fishCollection.Dispose();
        itemLinks.Dispose();
        fishingRegion.Dispose();
        fishPreferences.Dispose();
        windows.RemoveAllWindows();
    }
}
