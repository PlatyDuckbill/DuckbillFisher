using Dalamud.Game.Chat;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using Lumina.Excel.Sheets;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

internal enum TrophyCatchState { Waiting, Ready, Partial, LogUnavailable }
internal sealed record TrophyCatchNotice(long Id, uint IconId, FishGrade Grade, TrophyCatchStyle Style, UiMessage Message,
    UiMessage? Timing, long StartedAt, UiMessage FishTitle, UiMessage Catcher, TrophyCatchPreviewOptions? Comparison)
{
    public bool FishFocus => Comparison is { Copy: not TrophyCopyTone.Sentence };
    public TrophyBannerDesign Design => Comparison?.Design ?? TrophyBannerDesign.Current;
    public TrophySplashDetail Splash => Comparison?.Splash ?? TrophySplashDetail.Current;
}
internal sealed record TrophyCatchView(TrophyCatchState State, IReadOnlyList<TrophyCatchNotice> Notices, bool Preview,
    TrophyCatchNotice? PreviewNotice = null);

/// <summary>Copies public log facts in the callback; resolves nearby actors on Framework only.
/// Independent of the personal tracker, collection state, current job and main-screen visibility.</summary>
internal sealed class TrophyCatchObserver : IDisposable
{
    private sealed record Catch(int Session, int RestoreRevision, uint Territory, long At, DateTimeOffset Utc,
        string Name, ushort World, uint Item, int Quantity);
    private readonly IChatGui chat;
    private readonly IFramework framework;
    private readonly IClientState client;
    private readonly IPlayerState player;
    private readonly ICondition conditions;
    private readonly IObjectTable objects;
    private readonly IDataManager data;
    private readonly FishCatalog catalog;
    private readonly FishPreferences preferences;
    private readonly IPluginLog log;
    private readonly TimeProvider clock;
    private readonly object gate = new();
    private readonly Queue<Catch> pending = new();
    private readonly HashSet<uint> validLogs = [];
    private readonly HashSet<ushort> worlds = [];
    private readonly List<TrophyCatchNotice> notices = [];
    private readonly Dictionary<(string Name, ushort World, uint Item), long> recent = [];
    private IReadOnlyList<FishGuideRow>? rows;
    private Dictionary<uint, FishGuideRow> byItem = [];
    private FishGuideRow? previewFish;
    private FishGuideRow? previewBigFish;
    private TrophyCatchNotice? previewNotice;
    private TrophyCatchView view = new(TrophyCatchState.Waiting, [], false);
    private TrophyCatchSettings? previousSettings;
    private TrophyCatchState state;
    private int session = -1, restoreRevision = -1;
    private uint territory;
    private long sequence, previewAt, previewSequence;
    private bool replayPreview, repeatPreview, previewLegendary = true;
    private TrophyCatchPreviewOptions previewOptions;
    private bool initialized, disposed, failed;

    public TrophyCatchObserver(IChatGui chat, IFramework framework, IClientState client, IPlayerState player,
        ICondition conditions, IObjectTable objects, IDataManager data, FishCatalog catalog,
        FishPreferences preferences, IPluginLog log, TimeProvider? clock = null)
    {
        this.chat = chat; this.framework = framework; this.client = client; this.player = player;
        this.conditions = conditions; this.objects = objects; this.data = data; this.catalog = catalog;
        this.preferences = preferences; this.log = log; this.clock = clock ?? TimeProvider.System;
        framework.Update += Update;
        chat.LogMessage += OnLog;
    }

    public TrophyCatchView View { get { lock (gate) return view; } }
    public double Age(long at) => clock.GetElapsedTime(at).TotalSeconds;
    public event Action<TrophyCatchNotice, int, int>? Presented;

    public void ReplayPreview(bool repeat, bool legendary, TrophyCatchPreviewOptions options, int expectedSession, int expectedRestoreRevision)
    {
        lock (gate)
        {
            if (disposed || session != expectedSession || restoreRevision != expectedRestoreRevision) return;
            previewAt = clock.GetTimestamp();
            replayPreview = true; repeatPreview = repeat; previewLegendary = legendary; previewOptions = options;
        }
    }

    // UI heartbeat: preview stops when settings are no longer drawn or the session/restore changes.
    public void Preview(int expectedSession, int expectedRestoreRevision)
    {
        lock (gate)
            if (!disposed && session == expectedSession && restoreRevision == expectedRestoreRevision)
                previewAt = clock.GetTimestamp();
    }
    public void StopPreview() { lock (gate) { previewAt = 0; replayPreview = false; } }

    private bool Live(FishPreferencesView personal) => personal.HasCharacter && client.IsLoggedIn &&
        player.IsLoaded && player.ContentId == personal.CharacterId && client.TerritoryType != 0 &&
        !conditions[ConditionFlag.BetweenAreas] && !conditions[ConditionFlag.BetweenAreas51];

    private void Initialize()
    {
        var sheet = data.GetExcelSheet<LogMessage>();
        foreach (var id in new uint[] { 3512, 3559 })
            if (FishingLogBindings.Evaluate(id, sheet?.GetRowOrDefault(id)?.Text.ToMacroString()).State == FishingLogContractState.Valid)
                validLogs.Add(id);
        foreach (var world in data.GetExcelSheet<World>())
            if (world.RowId is > 0 and <= ushort.MaxValue && world.IsPublic && !world.Name.IsEmpty)
                worlds.Add((ushort)world.RowId);
        state = validLogs.Count == 2 ? TrophyCatchState.Ready : validLogs.Count == 1
            ? TrophyCatchState.Partial : TrophyCatchState.LogUnavailable;
        initialized = true;
    }

    private void OnLog(ILogMessage message)
    {
        // Log wrappers and their strings are borrowed. Never queue them or any game pointer.
        if (!framework.IsInFrameworkUpdateThread) return;
        lock (gate)
        {
            var personal = preferences.View;
            if (disposed || !initialized || !personal.TrophyCatch.Enabled || !validLogs.Contains(message.LogMessageId) ||
                !Live(personal) || personal.Session != session || personal.SettingsRestoreRevision != restoreRevision ||
                client.TerritoryType != territory || message.ParameterCount is < 3 or > 8 ||
                message.SourceEntity is not { IsPlayer: true } source || !worlds.Contains(source.HomeWorldId) ||
                !message.TryGetIntParameter(0, out var item) || item <= 0) return;
            var name = source.Name.ExtractText();
            if (string.IsNullOrWhiteSpace(name) || name.Length > 64 || name.Any(char.IsControl)) return;
            var quantity = 1;
            if (message.LogMessageId == 3559 && (!message.TryGetIntParameter(3, out quantity) || quantity is < 1 or > 999)) return;
            if (pending.Count < 64)
                pending.Enqueue(new(session, restoreRevision, territory, clock.GetTimestamp(), clock.GetUtcNow(),
                    name, source.HomeWorldId, (uint)item, quantity));
        }
    }

    private void Update(IFramework _)
    {
        lock (gate)
        {
            if (disposed) return;
            try { Poll(); failed = false; }
            catch (Exception ex)
            {
                if (!failed) log.Error(ex, "Could not observe trophy catches.");
                failed = true;
                pending.Clear(); notices.Clear(); recent.Clear();
                view = new(TrophyCatchState.LogUnavailable, [], false);
            }
        }
    }

    private void Poll()
    {
        if (!initialized) Initialize();
        var personal = preferences.View;
        var settings = personal.TrophyCatch;
        var nextTerritory = client.TerritoryType;
        if (session != personal.Session || restoreRevision != personal.SettingsRestoreRevision || territory != nextTerritory)
        {
            pending.Clear(); notices.Clear(); recent.Clear(); previewAt = 0;
            previewNotice = null;
            replayPreview = false;
            session = personal.Session; restoreRevision = personal.SettingsRestoreRevision; territory = nextTerritory;
        }
        if (previousSettings is { } old && (old.Enabled != settings.Enabled || old.Audience != settings.Audience))
        { pending.Clear(); notices.Clear(); recent.Clear(); }
        previousSettings = settings;
        if (!Live(personal)) { pending.Clear(); notices.Clear(); recent.Clear(); }
        var preview = previewAt != 0 && Age(previewAt) < 1;
        if (settings.Enabled && personal.HasCharacter || preview) catalog.RequestLoad();
        var current = catalog.View;
        if (!ReferenceEquals(rows, current.Rows))
        {
            rows = current.Rows;
            byItem = rows.Where(row => row.IsDisplayable && row.IsNormalItem && !row.IsOceanFishing &&
                    row.Grade is FishGrade.Big or FishGrade.Legendary)
                .GroupBy(row => row.ItemId).Where(group => group.Count() == 1)
                .ToDictionary(group => group.Key, group => group.Single());
            previewFish = byItem.Values.OrderByDescending(row => row.Grade == FishGrade.Legendary)
                .ThenBy(row => row.FishParameterId).FirstOrDefault();
            previewBigFish = byItem.Values.Where(row => row.Grade == FishGrade.Big)
                .OrderBy(row => row.FishParameterId).FirstOrDefault();
            previewNotice = null;
            pending.Clear(); notices.Clear(); recent.Clear();
        }
        notices.RemoveAll(notice => Age(notice.StartedAt) >= TrophyCatchAnimation.DurationSeconds);
        foreach (var key in recent.Where(pair => Age(pair.Value) >= 2).Select(pair => pair.Key).ToArray()) recent.Remove(key);
        while (pending.TryDequeue(out var caught))
        {
            if (!settings.Enabled || !Live(personal) || caught.Session != session || caught.RestoreRevision != restoreRevision ||
                caught.Territory != territory || Age(caught.At) > 2 || !byItem.TryGetValue(caught.Item, out var fish)) continue;
            var self = player.HomeWorld.RowId == caught.World && player.CharacterName == caught.Name;
            bool? party = null, friend = null;
            if (!self)
            {
                // Exact name + home world must resolve to one currently loaded nearby player.
                // Do not infer party/friend membership from a name alone or retain object wrappers.
                var matches = 0;
                foreach (var obj in objects)
                    if (obj is IPlayerCharacter pc && pc.HomeWorld.RowId == caught.World && pc.Name.TextValue == caught.Name)
                    {
                        matches++;
                        var flags = pc.StatusFlags;
                        party = flags.HasFlag(StatusFlags.PartyMember);
                        friend = flags.HasFlag(StatusFlags.Friend);
                    }
                if (matches != 1) continue;
            }
            if (!TrophyCatchAlerts.Includes(settings.Audience, self, party, friend)) continue;
            var key = (caught.Name, caught.World, caught.Item);
            if (recent.ContainsKey(key)) continue;
            recent[key] = caught.At;
            TimeSpan? elapsed = null;
            if (fish.Details is { Spot: { } spot } detail && spot.TerritoryId == territory)
                elapsed = TrophyCatchAlerts.SinceOpening(caught.Utc, FishingAvailability.Find(caught.Utc, detail.Rule, spot.WeatherRates));
            if (notices.Count == 3) notices.RemoveAt(0);
            var notice = CreateNotice(++sequence, fish, caught.Name, caught.Quantity, elapsed);
            notices.Add(notice);
            Presented?.Invoke(notice, session, restoreRevision);
        }
        if (!preview) { previewNotice = null; replayPreview = false; }
        else if (previewNotice is { } previous && Age(previous.StartedAt) >= TrophyCatchAnimation.DurationSeconds)
        { previewNotice = null; replayPreview |= repeatPreview; }
        if (preview && replayPreview && (previewLegendary ? previewFish : previewBigFish) is { } sample)
        {
            previewNotice = CreateNotice(--previewSequence, sample,
                Live(personal) ? player.CharacterName : new UiMessage(T.TrophyCatchPreviewPlayer), 1, TimeSpan.FromSeconds(204),
                previewOptions);
            replayPreview = false;
            Presented?.Invoke(previewNotice, session, restoreRevision);
        }
        preview &= previewNotice is not null || replayPreview;
        if (view.State != state || view.Preview != preview || view.PreviewNotice != previewNotice || !view.Notices.SequenceEqual(notices))
            view = new(state, notices.ToArray(), preview, previewNotice);
    }

    private TrophyCatchNotice CreateNotice(long id, FishGuideRow fish, object angler, int quantity, TimeSpan? elapsed,
        TrophyCatchPreviewOptions? comparison = null) =>
        new(id, fish.IconId, fish.Grade, preferences.View.TrophyCatch.Style,
            quantity == 1 ? new(T.TrophyCatchSingle, angler, fish.Name) : new(T.TrophyCatchUntimed, angler, fish.Name, quantity),
            elapsed is { } duration ? new(T.TrophyCatchElapsed, (int)duration.TotalMinutes, duration.Seconds) : null,
            clock.GetTimestamp(), quantity == 1 ? new(T.TrophyCatchFishTitle, fish.Name)
                : new(T.TrophyCatchFishQuantity, fish.Name, quantity), new(comparison?.CatcherKey ?? T.TrophyCatchCatcher, angler), comparison);

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true; pending.Clear(); notices.Clear(); recent.Clear(); previewAt = 0;
            view = new(TrophyCatchState.Waiting, [], false);
        }
        chat.LogMessage -= OnLog;
        framework.Update -= Update;
        Presented = null;
    }
}
