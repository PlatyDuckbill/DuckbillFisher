using System.Diagnostics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace DuckbillFisher.Plugin;

internal enum FishingBuffReadState { NotObserved, Ready, Unavailable }
internal sealed record FishingCastEffectsSample(int? AmbitiousStacks, int? ModestStacks, bool? Chum)
{
    public static FishingCastEffectsSample Unknown { get; } = new(null, null, null);
    public bool LuresReady => AmbitiousStacks is not null && ModestStacks is not null;
}
internal sealed record FishingBuffView(int Session, FishingBuffReadState State, TimeSpan At, TimeSpan? PatienceEnd,
    TimeSpan? IntuitionEnd, uint PatienceIcon, uint IntuitionIcon)
{
    public static FishingBuffView Empty { get; } = new(-1, FishingBuffReadState.NotObserved, default, null, null, 0, 0);
    public bool Ready => State == FishingBuffReadState.Ready;
}

/// <summary>Public status API, copied on Framework.Update. No game objects survive the callback.</summary>
internal sealed class FishingBuffObserver : IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan SampleMaxAge = TimeSpan.FromSeconds(1);
    private readonly IObjectTable objects;
    private readonly IClientState client;
    private readonly IPlayerState player;
    private readonly ICondition conditions;
    private readonly IFramework framework;
    private readonly IDataManager data;
    private readonly FishPreferences preferences;
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private FishingBuffView view = FishingBuffView.Empty;
    private TimeSpan nextUpdate;
    private uint patienceIcon, intuitionIcon;
    private bool initialized, disposed;
    private bool? effectsReady;
    private volatile bool active;

    public FishingBuffObserver(IObjectTable objects, IClientState client, IPlayerState player, ICondition conditions,
        IFramework framework, IDataManager data, FishPreferences preferences)
    {
        this.objects = objects; this.client = client; this.player = player; this.conditions = conditions;
        this.framework = framework; this.data = data; this.preferences = preferences;
        framework.Update += Update;
    }

    public TimeSpan Now => clock.Elapsed;

    // Called by the tracker on Framework.Update, including while the timer is closed.
    // The sample is copied before cast/result transitions so Chum consumption cannot erase its cast attribution.
    public FishingCastEffectsSample ReadCastEffects()
    {
        var personal = preferences.View;
        if (!framework.IsInFrameworkUpdateThread || disposed || !personal.HasCharacter || !client.IsLoggedIn ||
            !player.IsLoaded || player.ContentId != personal.CharacterId || player.ClassJob.RowId != FishingGameIds.FisherJob ||
            conditions[ConditionFlag.BetweenAreas] || conditions[ConditionFlag.BetweenAreas51])
            return FishingCastEffectsSample.Unknown;
        var local = objects.LocalPlayer;
        if (local is null || local.ClassJob.RowId != FishingGameIds.FisherJob) return FishingCastEffectsSample.Unknown;
        if (effectsReady is null)
        {
            try
            {
                var statuses = data.GetExcelSheet<Status>();
                var actions = data.GetExcelSheet<Lumina.Excel.Sheets.Action>();
                effectsReady = new[] { FishingGameIds.ChumStatus, FishingGameIds.GiganticLureStatus, FishingGameIds.SmallLureStatus }
                    .All(id => statuses?.GetRowOrDefault(id) is { Icon: > 0 }) &&
                    new[] { FishingGameIds.ChumAction, FishingGameIds.GiganticLureAction, FishingGameIds.SmallLureAction }
                    .All(id => actions?.GetRowOrDefault(id) is { Icon: > 0 });
            }
            catch (Exception) { effectsReady = false; }
        }
        if (effectsReady != true) return FishingCastEffectsSample.Unknown;
        var ambitious = 0;
        var modest = 0;
        var chum = false;
        var valid = true;
        foreach (var status in local.StatusList)
        {
            if (status.StatusId == FishingGameIds.ChumStatus) { chum = true; continue; }
            if (status.StatusId is not (FishingGameIds.GiganticLureStatus or FishingGameIds.SmallLureStatus)) continue;
            var stacks = status.Param;
            if (stacks is < 1 or > 3) { valid = false; continue; }
            if (status.StatusId == FishingGameIds.GiganticLureStatus)
            { if (ambitious != 0) valid = false; ambitious = stacks; }
            else { if (modest != 0) valid = false; modest = stacks; }
        }
        return new(valid ? ambitious : null, valid ? modest : null, chum);
    }

    public FishingBuffView View
    {
        get
        {
            var sample = Volatile.Read(ref view);
            var personal = preferences.View;
            return active && personal.HasCharacter && sample.Session == personal.Session && Now - sample.At <= SampleMaxAge
                ? sample : FishingBuffView.Empty;
        }
    }

    public void SetActive(bool value)
    {
        Volatile.Write(ref view, FishingBuffView.Empty);
        active = value;
    }

    private void Update(IFramework _)
    {
        if (disposed || !active || Now < nextUpdate) return;
        var now = Now;
        nextUpdate = now + PollInterval;
        var personal = preferences.View;
        if (!personal.HasCharacter || !client.IsLoggedIn || !player.IsLoaded ||
            player.ContentId != personal.CharacterId || player.ClassJob.RowId != FishingGameIds.FisherJob ||
            conditions[ConditionFlag.BetweenAreas] || conditions[ConditionFlag.BetweenAreas51])
        { PublishUnavailable(personal.Session, now); return; }
        if (!initialized)
        {
            initialized = true;
            var sheet = data.GetExcelSheet<Status>();
            patienceIcon = sheet?.GetRowOrDefault(FishingGameIds.PatienceStatus)?.Icon ?? 0;
            intuitionIcon = sheet?.GetRowOrDefault(FishingGameIds.IntuitionStatus)?.Icon ?? 0;
        }
        var local = objects.LocalPlayer;
        if (local is null || local.ClassJob.RowId != FishingGameIds.FisherJob || patienceIcon == 0 || intuitionIcon == 0)
        { PublishUnavailable(personal.Session, now); return; }
        TimeSpan? patience = null, intuition = null;
        var valid = true;
        foreach (var status in local.StatusList)
        {
            var id = status.StatusId;
            if (id is not (FishingGameIds.PatienceStatus or FishingGameIds.IntuitionStatus)) continue;
            var seconds = status.RemainingTime;
            if (!float.IsFinite(seconds) || seconds < 0 || seconds > int.MaxValue) { valid = false; continue; }
            var end = now + TimeSpan.FromSeconds(seconds);
            if (id == FishingGameIds.PatienceStatus) patience = end;
            else intuition = end;
        }
        Volatile.Write(ref view, new(personal.Session, valid ? FishingBuffReadState.Ready : FishingBuffReadState.Unavailable,
            now, valid ? patience : null, valid ? intuition : null, patienceIcon, intuitionIcon));
    }

    private void PublishUnavailable(int session, TimeSpan now) => Volatile.Write(ref view,
        new(session, FishingBuffReadState.Unavailable, now, null, null, patienceIcon, intuitionIcon));

    public void Dispose()
    {
        disposed = true; active = false;
        framework.Update -= Update;
        Volatile.Write(ref view, FishingBuffView.Empty);
    }
}
