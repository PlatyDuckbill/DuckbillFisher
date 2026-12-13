using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using DuckbillFisher.Core;

namespace DuckbillFisher.Plugin;

/// <summary>Collection check on the game tooltip; draws only managed, recent, session-bound geometry.</summary>
internal sealed class FishTooltipCollection : IDisposable
{
    private sealed record Marker(int Session, uint FishId, long SampledAt, Vector2 Position, Vector2 Size);
    private readonly IGameGui gui;
    private readonly IFramework framework;
    private readonly IAddonLifecycle lifecycle;
    private readonly FishCatalog catalog;
    private readonly FishPreferences preferences;
    private readonly FishCollectionObserver collection;
    private readonly NativeFishTooltipReader reader;
    private readonly object gate = new();
    private IReadOnlyList<FishGuideRow>? rows;
    private Dictionary<uint, FishGuideRow> byItem = [];
    private Marker? marker;
    private bool disposed;

    public FishTooltipCollection(IGameGui gui, IFramework framework, IAddonLifecycle lifecycle,
        FishCatalog catalog, FishPreferences preferences, FishCollectionObserver collection)
    {
        this.gui = gui; this.framework = framework; this.lifecycle = lifecycle;
        this.catalog = catalog; this.preferences = preferences; this.collection = collection;
        reader = new(gui, framework);
        gui.HoveredItemChanged += OnHoveredItemChanged;
        lifecycle.RegisterListener(AddonEvent.PreFinalize, "ItemDetail", OnReset);
        lifecycle.RegisterListener(AddonEvent.PostSetup, "ItemDetail", OnReset);
        framework.Update += Update;
    }

    private void OnHoveredItemChanged(object? sender, ulong item) { lock (gate) marker = null; }
    private void OnReset(AddonEvent _, AddonArgs args) { lock (gate) marker = null; }

    private void Update(IFramework _)
    {
        lock (gate)
        {
            marker = null;
            if (disposed) return;
            var personal = preferences.View;
            if (!personal.HasCharacter) return;
            var currentRows = catalog.View.Rows;
            if (!ReferenceEquals(rows, currentRows))
            {
                rows = currentRows;
                // Exclude ambiguous IDs, event items and fish outside the supported collection log.
                byItem = rows.Where(NativeFishCollectionReader.Supports).Where(row => row.IsNormalItem)
                    .GroupBy(row => row.ItemId).Where(group => group.Count() == 1)
                    .ToDictionary(group => group.Key, group => group.Single());
            }
            var raw = gui.HoveredItem;
            if (raw is 0 or > uint.MaxValue) return;
            var id = ItemUtil.GetBaseId((uint)raw).Item1;
            if (!ItemUtil.IsNormalItem(id) || !byItem.TryGetValue(id, out var fish) || fish.IconId == 0 ||
                personal.Collection(fish.FishParameterId, collection.View) != CollectionStatus.Caught) return;
            var reading = reader.Read(fish.IconId);
            if (reading.State == FishTooltipState.Ready)
                marker = new(personal.Session, fish.FishParameterId, Stopwatch.GetTimestamp(), reading.Position, reading.Size);
        }
    }

    public void Draw()
    {
        Marker? current;
        lock (gate) current = marker;
        var personal = preferences.View;
        if (current is null || current.Session != personal.Session || !personal.HasCharacter ||
            Stopwatch.GetElapsedTime(current.SampledAt).TotalSeconds > 0.15 ||
            personal.Collection(current.FishId, collection.View) != CollectionStatus.Caught) return;
        var viewport = ImGui.GetMainViewport();
        var end = current.Position + current.Size;
        if (current.Position.X < 0 || current.Position.Y < 0 || end.X > viewport.Size.X || end.Y > viewport.Size.Y) return;
        var scale = Math.Clamp(Math.Min(current.Size.X, current.Size.Y) / 40, 0.5f, 3);
        var center = viewport.Pos + end - new Vector2(10.5f) * scale;
        var a = center + new Vector2(-6, -0.5f) * scale;
        var b = center + new Vector2(-2, 4) * scale;
        var c = center + new Vector2(6, -5) * scale;
        var draw = ImGui.GetForegroundDrawList(viewport);
        var outline = ImGui.GetColorU32(new Vector4(0.04f, 0.03f, 0.01f, 1));
        var backing = ImGui.GetColorU32(new Vector4(0.10f, 0.08f, 0.04f, 1));
        var rim = ImGui.GetColorU32(new Vector4(0.84f, 0.63f, 0.18f, 1));
        var gold = ImGui.GetColorU32(new Vector4(1, 0.92f, 0.45f, 1));
        // A solid badge keeps bright fish artwork from washing out the collection mark.
        draw.AddCircleFilled(center, 10.5f * scale, outline, 24);
        draw.AddCircleFilled(center, 9.5f * scale, backing, 24);
        draw.AddCircle(center, 9.5f * scale, rim, 24, scale);
        draw.AddLine(a, b, outline, 5.5f * scale);
        draw.AddLine(b, c, outline, 5.5f * scale);
        draw.AddLine(a, b, gold, 3.4f * scale);
        draw.AddLine(b, c, gold, 3.4f * scale);
    }

    public void Dispose()
    {
        lock (gate) { disposed = true; marker = null; byItem.Clear(); rows = null; }
        framework.Update -= Update;
        gui.HoveredItemChanged -= OnHoveredItemChanged;
        lifecycle.UnregisterListener(AddonEvent.PreFinalize, "ItemDetail", OnReset);
        lifecycle.UnregisterListener(AddonEvent.PostSetup, "ItemDetail", OnReset);
    }
}
