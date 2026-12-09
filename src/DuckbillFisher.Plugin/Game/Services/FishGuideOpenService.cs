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

internal enum GuideSyncState { Idle, WaitingForData, ResettingHiddenAgent, Opening, Observing, Closing }
internal enum GuideSyncEnd { None, Synchronized, KeptExistingGuide, KeptUserGuide, Cancelled, SessionChanged,
    TimedOut, Unavailable, CloseUnavailable, CloseNotObserved, OpenNotObserved, ManagedFailure, ResetNotObserved }

/// <summary>A user opening /dbfs or clicking sync starts one bounded, session-owned guide request.</summary>
internal sealed class FishGuideOpenService : IDisposable
{
    private readonly IGameGui gameGui;
    private readonly IClientState clientState;
    private readonly IPlayerState playerState;
    private readonly IFramework framework;
    private readonly ICondition conditions;
    private readonly IAddonLifecycle lifecycle;
    private readonly IPluginLog log;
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
    private long openStartedAt, lastOpenAt;
    private int openAttempts;
    private bool? addonVisible;
    private bool? agentActive;
    private bool resetRequested, resetObserved;
    private long resetStartedAt;
    private bool explicitRetry;
    private string managedFailure = "None";

    public FishGuideOpenService(IGameGui gameGui, IClientState clientState, IPlayerState playerState,
        IFramework framework, FishPreferences preferences, FishCatalog catalog, NativeFishCollectionReader collection,
        FishCollectionObserver observer, ICondition conditions, IAddonLifecycle lifecycle, IPluginLog log)
    {
        this.gameGui = gameGui; this.clientState = clientState; this.playerState = playerState;
        this.framework = framework; this.preferences = preferences; this.catalog = catalog; this.collection = collection;
        this.observer = observer; this.conditions = conditions; this.lifecycle = lifecycle;
        this.log = log;
        framework.Update += OnUpdate;
        lifecycle.RegisterListener(AddonEvent.PreFinalize, "FishGuide2", OnGuideClosed);
        lifecycle.RegisterListener(AddonEvent.PreReceiveEvent, "FishGuide2", OnGuideInput);
    }

    public unsafe bool IsSupported => collection.IsAvailable && AgentFishGuide.MemberFunctionPointers.OpenForItemId != null;
    public UiMessage UnavailableReason => !collection.IsAvailable ? collection.Availability : new(T.GuideOpenUnavailable);
    private bool Expired => pending is { } request && (state == GuideSyncState.Closing
        ? Stopwatch.GetElapsedTime(closeStartedAt) > TimeSpan.FromSeconds(1)
        : state == GuideSyncState.ResettingHiddenAgent ? Stopwatch.GetElapsedTime(resetStartedAt) > TimeSpan.FromSeconds(1)
        : state == GuideSyncState.Opening && Stopwatch.GetElapsedTime(openStartedAt) > TimeSpan.FromSeconds(3) ||
            Stopwatch.GetElapsedTime(request.At) > TimeSpan.FromSeconds(12));

    public TextKey? Progress(int session)
    {
        lock (gate) return pending?.Session != session || Expired ? null : state switch
        {
            GuideSyncState.WaitingForData => T.GuideSyncWaitingForData,
            GuideSyncState.Opening => T.GuideSyncOpening,
            GuideSyncState.ResettingHiddenAgent => T.GuideSyncRecovering,
            _ => T.GuideSyncInProgress,
        };
    }
    public UiMessage? Failure(int session)
    {
        lock (gate) return session != resultSession ? null : Expired
            ? new(state switch { GuideSyncState.Closing => T.GuideSyncCloseUnavailable,
                GuideSyncState.Opening or GuideSyncState.ResettingHiddenAgent => T.GuideSyncOpenFailed,
                _ => T.GuideSyncTimedOut }) : result;
    }

    public void Request(FishPreferencesView personal, bool restart = false)
    {
        lock (gate)
        {
            if (disposed || !personal.HasCharacter || pending is not null && !restart && !Expired) return;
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
            explicitRetry = restart;
            openAttempts = 0;
            addonVisible = null;
            agentActive = null;
            resetRequested = resetObserved = false;
            managedFailure = "None";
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
            if (!disposed && pending is not null && (state == GuideSyncState.Observing ||
                state == GuideSyncState.Opening && receive.AtkEventType != AddonEventType.InputNavigation))
            {
                userInput = receive.AtkEventType;
                ownsGuide = false;
            }
    }

    private void OnUpdate(IFramework _)
    {
        try { Update(); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            // Managed API/lookup failures only. This does not make invalid native memory safe.
            lock (gate)
            {
                managedFailure = ex.GetType().Name;
                Finish(GuideSyncEnd.ManagedFailure, new(T.GuideOpenUnavailable));
            }
            log.Warning("GuideSync managed step failed: {Failure}", ex.GetType().Name);
        }
    }

    private unsafe void Update()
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
                addonVisible = !remaining.IsNull && remaining.IsVisible;
                agentActive = ReadAgentActive();
                if (addonVisible != true && agentActive == false)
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
            if (agent.IsNull)
            {
                if (state == GuideSyncState.WaitingForData) return;
                Finish(GuideSyncEnd.Unavailable, new(T.GuideOpenUnavailable));
                return;
            }
            var guide = (AgentFishGuide*)agent.Address;
            if (!HasLifecycle(guide))
            { Finish(GuideSyncEnd.Unavailable, new(T.GuideOpenUnavailable)); return; }
            agentActive = agent.IsAgentActive;
            var addon = gameGui.GetAddonByName("FishGuide2");
            addonVisible = !addon.IsNull && addon.IsVisible;
            // Mode is a visible-guide contract, not a prerequisite for initializing a hidden agent.
            if (addonVisible == true && guide->Mode > 1)
            { Finish(GuideSyncEnd.Unavailable, new(T.GuideOpenUnavailable)); return; }
            if (state == GuideSyncState.ResettingHiddenAgent)
            {
                if (addonVisible == true)
                {
                    // A guide shown before our open request belongs to the user.
                    ownsGuide = openedByPlugin = false;
                    state = GuideSyncState.Observing;
                }
                else if (agentActive == false)
                {
                    resetObserved = true;
                    StartOpening(guide);
                    return;
                }
                else if (Stopwatch.GetElapsedTime(resetStartedAt) > TimeSpan.FromSeconds(1))
                { Finish(GuideSyncEnd.ResetNotObserved, new(T.GuideSyncOpenFailed)); return; }
                else return;
            }
            if (state == GuideSyncState.WaitingForData)
            {
                var fish = catalog.View.Rows.FirstOrDefault(NativeFishCollectionReader.Supports);
                if (fish is null) { catalog.RequestLoad(); return; }
                var observed = observer.View;
                baselineScans = observed.Session == personal.Session ? observed.Scans : 0;
                // Hidden addons can leave the agent's internal shown state set. Only actual visibility
                // means a guide is already open and owned by the user.
                ownsGuide = addonVisible != true;
                openedByPlugin = ownsGuide;
                openedItem = fish.ItemId;
                if (ownsGuide && agentActive == true)
                {
                    // Repair a hidden but still active agent left by an earlier addon-only hide.
                    resetRequested = true;
                    resetStartedAt = Stopwatch.GetTimestamp();
                    state = GuideSyncState.ResettingHiddenAgent;
                    guide->Hide();
                    return;
                }
                state = ownsGuide || explicitRetry && guide->Mode != 0 ? GuideSyncState.Opening : GuideSyncState.Observing;
                if (state == GuideSyncState.Opening)
                {
                    StartOpening(guide);
                    return;
                }
            }

            if (state == GuideSyncState.Opening)
            {
                if (addonVisible != true || guide->Mode != 0)
                {
                    if (Stopwatch.GetElapsedTime(openStartedAt) > TimeSpan.FromSeconds(3))
                    { Finish(GuideSyncEnd.OpenNotObserved, new(T.GuideSyncOpenFailed)); return; }
                    if (openAttempts < 3 && Stopwatch.GetElapsedTime(lastOpenAt) >= TimeSpan.FromMilliseconds(750))
                    {
                        openAttempts++;
                        lastOpenAt = Stopwatch.GetTimestamp();
                        guide->OpenForItemId(openedItem, false);
                    }
                    return;
                }
            }
            if (addonVisible != true)
            {
                if (seenGuide) Finish(GuideSyncEnd.Cancelled, new(T.GuideSyncCancelled));
                return;
            }
            var owner = gameGui.FindAgentInterface(addon);
            if (owner.IsNull || owner.Address != agent.Address || guide->AddonId == 0)
            {
                if (state == GuideSyncState.Opening)
                {
                    if (Stopwatch.GetElapsedTime(openStartedAt) <= TimeSpan.FromSeconds(3)) return;
                    Finish(GuideSyncEnd.OpenNotObserved, new(T.GuideSyncOpenFailed));
                    return;
                }
                Finish(GuideSyncEnd.Unavailable, new(T.GuideOpenUnavailable));
                return;
            }
            state = GuideSyncState.Observing;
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
                if (!HasLifecycle(guide))
                { Finish(GuideSyncEnd.CloseUnavailable, new(T.GuideSyncCloseUnavailable)); return; }
                // A request is not proof of closure. Observe visibility on later Framework calls.
                closeRequested = true;
                closeStartedAt = Stopwatch.GetTimestamp();
                state = GuideSyncState.Closing;
                guide->Hide();
                return;
            }
            Finish(openedByPlugin ? GuideSyncEnd.KeptUserGuide : GuideSyncEnd.KeptExistingGuide);
        }
    }

    private static unsafe bool HasLifecycle(AgentFishGuide* guide) => guide->VirtualTable != null &&
        guide->VirtualTable->Hide != null && guide->VirtualTable->IsAgentActive != null;

    private unsafe bool? ReadAgentActive()
    {
        var agent = gameGui.GetAgentById((int)AgentId.FishGuide);
        if (agent.IsNull || !HasLifecycle((AgentFishGuide*)agent.Address)) return null;
        return agent.IsAgentActive;
    }

    private unsafe void StartOpening(AgentFishGuide* guide)
    {
        state = GuideSyncState.Opening;
        openStartedAt = lastOpenAt = Stopwatch.GetTimestamp();
        openAttempts = 1;
        guide->OpenForItemId(openedItem, false);
    }

    public string CreateReport()
    {
        lock (gate) return FormattableString.Invariant(
            $"GuideSync/v3: State={state}; LastEnd={lastEnd}; OpenedByPlugin={openedByPlugin}; UserInput={userInput?.ToString() ?? "None"}; SelectedIsTarget={selectedIsTarget}; Scans={lastScans}; BaselineScans={baselineScans}; CloseRequested={closeRequested}; CloseObserved={closeObserved}; AddonVisible={addonVisible}; OpenAttempts={openAttempts}; Expired={Expired}; ManagedFailure={managedFailure}; AgentActive={agentActive}; ResetRequested={resetRequested}; ResetObserved={resetObserved}");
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
