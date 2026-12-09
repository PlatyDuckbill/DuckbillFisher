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

internal enum GuideSyncState { Idle, WaitingForData, Opening, Observing }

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
    private bool ownsGuide, seenGuide, closing, disposed;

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
            ownedAddonId = openedItem = territory = 0;
        }
    }

    private void Finish(UiMessage? message = null)
    {
        pending = null;
        state = GuideSyncState.Idle;
        ownsGuide = seenGuide = false;
        result = message;
    }

    private void OnGuideClosed(AddonEvent _, AddonArgs args)
    {
        lock (gate)
            if (!disposed && !closing && pending is not null && state == GuideSyncState.Observing)
                Finish(new(T.GuideSyncCancelled));
    }

    private void OnGuideInput(AddonEvent _, AddonArgs args)
    {
        if (args is not AddonReceiveEventArgs receive || receive.AtkEventType is not
            (AddonEventType.MouseDown or AddonEventType.MouseWheel or AddonEventType.ButtonClick or AddonEventType.ListItemClick or
                AddonEventType.InputReceived or AddonEventType.InputNavigation)) return;
        lock (gate)
            if (!disposed && state == GuideSyncState.Observing) ownsGuide = false;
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
            { Finish(); return; }
            territory = clientState.TerritoryType;
            if (Stopwatch.GetElapsedTime(request.At) > TimeSpan.FromSeconds(12))
            { Finish(new(T.GuideSyncTimedOut)); return; }
            if (!IsSupported) { Finish(UnavailableReason); return; }

            // Borrow a fresh agent on every Framework call. Only managed IDs are retained between calls.
            var agent = gameGui.GetAgentById((int)AgentId.FishGuide);
            if (agent.IsNull) { Finish(new(T.GuideOpenUnavailable)); return; }
            var guide = (AgentFishGuide*)agent.Address;
            if (guide->Mode > 1) { Finish(new(T.GuideOpenUnavailable)); return; }
            if (state == GuideSyncState.WaitingForData)
            {
                var fish = catalog.View.Rows.FirstOrDefault(NativeFishCollectionReader.Supports);
                if (fish is null) { catalog.RequestLoad(); return; }
                var observed = observer.View;
                baselineScans = observed.Session == personal.Session ? observed.Scans : 0;
                ownsGuide = !agent.IsAddonShown;
                openedItem = fish.ItemId;
                state = GuideSyncState.Opening;
                // An already-open guide belongs to the user, including its selected tab.
                if (ownsGuide) guide->OpenForItemId(openedItem, false);
                state = GuideSyncState.Observing;
            }

            var addon = gameGui.GetAddonByName("FishGuide2");
            if (addon.IsNull || !addon.IsVisible)
            {
                if (seenGuide) Finish(new(T.GuideSyncCancelled));
                return;
            }
            var owner = gameGui.FindAgentInterface(addon);
            if (owner.IsNull || owner.Address != agent.Address || guide->AddonId == 0)
            { Finish(new(T.GuideOpenUnavailable)); return; }
            if (!seenGuide)
            {
                seenGuide = true;
                ownedAddonId = guide->AddonId;
            }
            if (guide->AddonId != ownedAddonId) { Finish(new(T.GuideSyncCancelled)); return; }
            // Switching tab/item transfers ownership to the user; never close that browsing session.
            if (guide->Mode != 0 || guide->SelectedItemId != 0 && guide->SelectedItemId != openedItem) ownsGuide = false;
            var snapshot = observer.View;
            if (guide->Mode != 0 || snapshot.Session != request.Session || snapshot.Scans <= baselineScans ||
                !snapshot.GuideVisible || snapshot.GuideState != FishGuideSnapshotState.Complete) return;
            if (ownsGuide && guide->SelectedItemId == openedItem)
            {
                if (AgentInterface.MemberFunctionPointers.HideAddon == null)
                { Finish(new(T.GuideSyncCloseUnavailable)); return; }
                closing = true;
                try { guide->HideAddon(); }
                finally { closing = false; }
            }
            Finish();
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            Finish();
        }
        framework.Update -= OnUpdate;
        lifecycle.UnregisterListener(AddonEvent.PreFinalize, "FishGuide2", OnGuideClosed);
        lifecycle.UnregisterListener(AddonEvent.PreReceiveEvent, "FishGuide2", OnGuideInput);
    }
}
