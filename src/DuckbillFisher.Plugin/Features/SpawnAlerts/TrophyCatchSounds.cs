using Dalamud.Plugin.Services;
using DuckbillFisher.Core;

namespace DuckbillFisher.Plugin;

/// <summary>Combines a frame's catches into one short sound, without delaying or stacking old fanfares.</summary>
internal sealed class TrophyCatchSounds : IDisposable
{
    private sealed record Request(int Session, int RestoreRevision, long At, bool Legendary,
        TrophyCatchSound? PreviewSound = null, bool BannerPreview = false);
    private readonly TrophyCatchObserver observer;
    private readonly FishPreferences preferences;
    private readonly IFramework framework;
    private readonly NativeTrophySoundPlayer player;
    private readonly IPluginLog log;
    private readonly TimeProvider clock;
    private readonly object gate = new();
    private readonly Queue<Request> pending = new();
    private long lastSound;
    private int session = -1, restoreRevision = -1;
    private bool disposed, failed;
    private TrophySoundState state;

    public TrophyCatchSounds(TrophyCatchObserver observer, FishPreferences preferences, IFramework framework,
        IDataManager data, IPluginLog log, TimeProvider? clock = null)
    {
        this.observer = observer; this.preferences = preferences; this.framework = framework;
        this.log = log; this.clock = clock ?? TimeProvider.System;
        player = new(framework, data);
        observer.Presented += OnPresented;
        framework.Update += Update;
    }

    public TrophySoundState State { get { lock (gate) return state; } }
    private void OnPresented(TrophyCatchNotice notice, int currentSession, int currentRestore) =>
        Enqueue(new(currentSession, currentRestore, clock.GetTimestamp(), notice.Grade == FishGrade.Legendary, BannerPreview: notice.Id < 0));
    public void Preview(TrophyCatchSound sound, bool legendary, int currentSession, int currentRestore) =>
        Enqueue(new(currentSession, currentRestore, clock.GetTimestamp(), legendary, sound));
    private void Enqueue(Request request)
    { lock (gate) if (!disposed && pending.Count < 32) pending.Enqueue(request); }

    private void Update(IFramework _)
    {
        lock (gate)
        {
            if (disposed) return;
            var personal = preferences.View;
            if (personal.Session != session || personal.SettingsRestoreRevision != restoreRevision)
            { session = personal.Session; restoreRevision = personal.SettingsRestoreRevision; }
            try
            {
                player.Prepare();
                if (state == TrophySoundState.Cooldown && clock.GetElapsedTime(lastSound).TotalSeconds >= 2.2)
                    state = TrophySoundState.Ready;
                Request? selected = null;
                while (pending.TryDequeue(out var next))
                {
                    if (!personal.HasCharacter || next.Session != session || next.RestoreRevision != restoreRevision ||
                        clock.GetElapsedTime(next.At).TotalSeconds > .5 || next.PreviewSound is null &&
                        (!personal.TrophyCatch.Enabled && !next.BannerPreview || !personal.TrophyCatch.SoundEnabled)) continue;
                    if (selected is null || next.PreviewSound is not null || selected.PreviewSound is null && next.Legendary && !selected.Legendary)
                        selected = next;
                }
                if (selected is not null)
                {
                    if (lastSound != 0 && clock.GetElapsedTime(lastSound).TotalSeconds < 2.2) state = TrophySoundState.Cooldown;
                    else
                    {
                        state = player.Play(selected.PreviewSound ?? personal.TrophyCatch.Sound, selected.Legendary);
                        if (state == TrophySoundState.Played) lastSound = clock.GetTimestamp();
                    }
                }
                failed = false;
            }
            catch (Exception ex)
            {
                if (!failed) log.Error(ex, "Could not play trophy catch System sound.");
                failed = true; state = TrophySoundState.AssetUnavailable; pending.Clear();
            }
        }
    }

    public void Dispose()
    {
        lock (gate) { disposed = true; pending.Clear(); }
        observer.Presented -= OnPresented;
        framework.Update -= Update;
    }
}
