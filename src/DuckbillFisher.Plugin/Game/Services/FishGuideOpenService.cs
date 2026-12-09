using System.Diagnostics;
using Dalamud.Game.Addon.Events;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using DuckbillFisher.Plugin.Localization;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

internal enum GuideSyncState { Idle, WaitingForData, Opening, Observing, Closing }
internal enum GuideSyncEnd { None, Synchronized, KeptExistingGuide, KeptUserGuide, Cancelled, SessionChanged,
    TimedOut, Unavailable, CloseUnavailable, CloseNotObserved }

/// <summary>A user opening /dbfs or clicking sync starts one bounded, session-owned guide request.</summary>
internal sealed class FishGuideOpenService : IDisposable
{
    private readonly IGameGui gameGui;
    private readonly IClientState clientState;
    private readonly IPlayerState playerState;
    private readonly IFramework framework;
    private readonly ICondition conditions;
    private readonly IAddonLifecycle lifecycle;
    private readonly FishPreferences preferences;
    private readonly FishCatalog catalog;
    private readonly NativeFishCollectionReader collection;
    private readonly FishCollectionObserver observer;
    private readonly object gate = new();
    private (int Session, ulong Character, long At)? pending;
    private UiMessage? result;
    private int resultSession;
    private GuideSyncState state;
    private int baselineScans;
    private uint territory, openedItem, ownedAddonId;
    private bool ownsGuide, seenGuide, disposed;
    private bool openedByPlugin, closeRequested, closeObserved;
    private bool? selectedIsTarget;
    private AddonEventType? userInput;
    private GuideSyncEnd lastEnd;
    private int lastScans;
    private long closeStartedAt;

    public FishGuideOpenService(IGameGui gameGui, IClientState clientState, IPlayerState playerState,
        IFramework framework, FishPreferences preferences, FishCatalog catalog, NativeFishCollectionReader collection,
        FishCollectionObserver observer, ICondition conditions, IAddonLifecycle lifecycle)
    {
        this.gameGui = gameGui; this.clientState = clientState; this.playerState = playerState;
        this.framework = framework; this.preferences = preferences; this.catalog = catalog; this.collection = collection;
        this.observer = observer; this.conditions = conditions; this.lifecycle = lifecycle;
        framework.Update += OnUpdate;
        lifecycle.RegisterListener(AddonEvent.PreFinalize, "FishGuide2", OnGuideClosed);
        lifecycle.RegisterListener(AddonEvent.PreReceiveEvent, "FishGuide2", OnGuideInput);
    }

    public unsafe bool IsSupported => collection.IsAvailable && AgentFishGuide.MemberFunctionPointers.OpenForItemId != null;
    public UiMessage UnavailableReason => !collection.IsAvailable ? collection.Availability : new(T.GuideOpenUnavailable);
    public bool Busy(int session) { lock (gate) return pending?.Session == session; }
    public UiMessage? Failure(int session) { lock (gate) return session == resultSession ? result : null; }

    public void Request(FishPreferencesView personal)
    {
        lock (gate)
        {
            if (disposed || !personal.HasCharacter || pending is not null) return;
            var observed = observer.View;
            if (observed.Session == personal.Session && observed.GuideState == FishGuideSnapshotState.Complete) return;
            pending = (personal.Session, personal.CharacterId, Stopwatch.GetTimestamp());
            state = GuideSyncState.WaitingForData;
            resultSession = personal.Session;
            result = null;
            ownsGuide = seenGuide = false;
            openedByPlugin = closeRequested = closeObserved = false;
            selectedIsTarget = null;
            userInput = null;
            lastEnd = GuideSyncEnd.None;
            lastScans = baselineScans = 0;
            ownedAddonId = openedItem = territory = 0;
        }
    }

    private void Finish(GuideSyncEnd end, UiMessage? message = null)
    {
        pending = null;
        state = GuideSyncState.Idle;
        ownsGuide = seenGuide = false;
        result = message;
        lastEnd = end;
    }

    private void OnGuideClosed(AddonEvent _, AddonArgs args)
    {
        lock (gate)
            if (!disposed && pending is not null && state == GuideSyncState.Observing)
                Finish(GuideSyncEnd.Cancelled, new(T.GuideSyncCancelled));
    }

    private void OnGuideInput(AddonEvent _, AddonArgs args)
    {
        if (args is not AddonReceiveEventArgs receive || receive.AtkEventType is not
            (AddonEventType.MouseDown or AddonEventType.MouseWheel or AddonEventType.InputNavigation)) return;
        lock (gate)
            if (!disposed && pending is not null && state == GuideSyncState.Observing)
            {
                userInput = receive.AtkEventType;
                ownsGuide = false;
            }
    }

    private unsafe void OnUpdate(IFramework _)
    {
        lock (gate)
        {
            if (disposed) return;
            if (pending is not { } request)
            {
                if (result?.Key == T.GuideSyncCloseUnavailable)
                {
                    var remaining = gameGui.GetAddonByName("FishGuide2");
                    if (remaining.IsNull || !remaining.IsVisible) result = null;
                }
                return;
            }
            var personal = preferences.View;
            if (!framework.IsInFrameworkUpdateThread || !personal.HasCharacter || personal.Session != request.Session ||
                personal.CharacterId != request.Character || !clientState.IsLoggedIn || !playerState.IsLoaded ||
                playerState.ContentId != request.Character || conditions[ConditionFlag.BetweenAreas] || conditions[ConditionFlag.BetweenAreas51] ||
                territory != 0 && territory != clientState.TerritoryType)
            { Finish(GuideSyncEnd.SessionChanged); return; }
            territory = clientState.TerritoryType;
            if (state == GuideSyncState.Closing)
            {
                var remaining = gameGui.GetAddonByName("FishGuide2");
                if (remaining.IsNull || !remaining.IsVisible)
                {
                    closeObserved = true;
                    Finish(GuideSyncEnd.Synchronized);
                }
                else if (Stopwatch.GetElapsedTime(closeStartedAt) > TimeSpan.FromSeconds(1))
                    Finish(GuideSyncEnd.CloseNotObserved, new(T.GuideSyncCloseUnavailable));
                return;
            }
            if (Stopwatch.GetElapsedTime(request.At) > TimeSpan.FromSeconds(12))
            { Finish(GuideSyncEnd.TimedOut, new(T.GuideSyncTimedOut)); return; }
            if (!IsSupported) { Finish(GuideSyncEnd.Unavailable, UnavailableReason); return; }

            // Borrow a fresh agent on every Framework call. Only managed IDs are retained between calls.
            var agent = gameGui.GetAgentById((int)AgentId.FishGuide);
            if (agent.IsNull) { Finish(GuideSyncEnd.Unavailable, new(T.GuideOpenUnavailable)); return; }
            var guide = (AgentFishGuide*)agent.Address;
            if (guide->Mode > 1) { Finish(GuideSyncEnd.Unavailable, new(T.GuideOpenUnavailable)); return; }
            if (state == GuideSyncState.WaitingForData)
            {
                var fish = catalog.View.Rows.FirstOrDefault(NativeFishCollectionReader.Supports);
                if (fish is null) { catalog.RequestLoad(); return; }
                var observed = observer.View;
                baselineScans = observed.Session == personal.Session ? observed.Scans : 0;
                ownsGuide = !agent.IsAddonShown;
                openedByPlugin = ownsGuide;
                openedItem = fish.ItemId;
                state = GuideSyncState.Opening;
                // An already-open guide belongs to the user, including its selected tab.
                if (ownsGuide) guide->OpenForItemId(openedItem, false);
                state = GuideSyncState.Observing;
            }

            var addon = gameGui.GetAddonByName("FishGuide2");
            if (addon.IsNull || !addon.IsVisible)
            {
                if (seenGuide) Finish(GuideSyncEnd.Cancelled, new(T.GuideSyncCancelled));
                return;
            }
            var owner = gameGui.FindAgentInterface(addon);
            if (owner.IsNull || owner.Address != agent.Address || guide->AddonId == 0)
            { Finish(GuideSyncEnd.Unavailable, new(T.GuideOpenUnavailable)); return; }
            if (!seenGuide)
            {
                seenGuide = true;
                ownedAddonId = guide->AddonId;
            }
            if (guide->AddonId != ownedAddonId) { Finish(GuideSyncEnd.Cancelled, new(T.GuideSyncCancelled)); return; }
            // Full-guide sync does not depend on which fish the game's initial selection/filter chose.
            // Mouse/navigation input or leaving the fishing tab transfers ownership to the user.
            selectedIsTarget = guide->SelectedItemId == openedItem;
            if (guide->Mode != 0) ownsGuide = false;
            var snapshot = observer.View;
            lastScans = snapshot.Scans;
            if (guide->Mode != 0 || snapshot.Session != request.Session || snapshot.Scans <= baselineScans ||
                !snapshot.GuideVisible || snapshot.GuideState != FishGuideSnapshotState.Complete) return;
            if (ownsGuide)
            {
                if (AgentInterface.MemberFunctionPointers.HideAddon == null)
                { Finish(GuideSyncEnd.CloseUnavailable, new(T.GuideSyncCloseUnavailable)); return; }
                // A request is not proof of closure. Observe visibility on later Framework calls.
                closeRequested = true;
                closeStartedAt = Stopwatch.GetTimestamp();
                state = GuideSyncState.Closing;
                guide->HideAddon();
                return;
            }
            Finish(openedByPlugin ? GuideSyncEnd.KeptUserGuide : GuideSyncEnd.KeptExistingGuide);
        }
    }

    public string CreateReport()
    {
        lock (gate) return FormattableString.Invariant(
            $"GuideSync/v1: State={state}; LastEnd={lastEnd}; OpenedByPlugin={openedByPlugin}; UserInput={userInput?.ToString() ?? "None"}; SelectedIsTarget={selectedIsTarget}; Scans={lastScans}; BaselineScans={baselineScans}; CloseRequested={closeRequested}; CloseObserved={closeObserved}");
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            Finish(GuideSyncEnd.Cancelled);
        }
        framework.Update -= OnUpdate;
        lifecycle.UnregisterListener(AddonEvent.PreFinalize, "FishGuide2", OnGuideClosed);
        lifecycle.UnregisterListener(AddonEvent.PreReceiveEvent, "FishGuide2", OnGuideInput);
    }
}
