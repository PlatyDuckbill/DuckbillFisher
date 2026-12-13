using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Interface.Textures;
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
    private readonly IDataManager data;
    private readonly ITextureProvider textures;
    private readonly IPluginLog log;
    private FishTooltipCheckImage? checkImage;
    private ISharedImmediateTexture? checkTexture;
    private bool imageLoaded;
    private readonly object gate = new();
    private IReadOnlyList<FishGuideRow>? rows;
    private Dictionary<uint, FishGuideRow> byItem = [];
    private Marker? marker;
    private bool disposed;

    public FishTooltipCollection(IGameGui gui, IFramework framework, IAddonLifecycle lifecycle,
        FishCatalog catalog, FishPreferences preferences, FishCollectionObserver collection,
        IDataManager data, ITextureProvider textures, IPluginLog log)
    {
        this.gui = gui; this.framework = framework; this.lifecycle = lifecycle;
        this.catalog = catalog; this.preferences = preferences; this.collection = collection;
        this.data = data; this.textures = textures; this.log = log;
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
            if (!imageLoaded)
            {
                imageLoaded = true;
                checkImage = FishTooltipCheckImage.Read(data, log);
                if (checkImage is not null) checkTexture = textures.GetFromGame(checkImage.Path);
            }
            if (checkImage is null) return;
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
            var reading = reader.Read(fish.IconId, checkImage);
            if (reading.State == FishTooltipState.Ready)
                marker = new(personal.Session, fish.FishParameterId, Stopwatch.GetTimestamp(), reading.Position, reading.Size);
        }
    }

    public void Draw()
    {
        Marker? current;
        lock (gate) current = marker;
        var personal = preferences.View;
        if (current is null || checkImage is null || current.Session != personal.Session || !personal.HasCharacter ||
            Stopwatch.GetElapsedTime(current.SampledAt).TotalSeconds > 0.15 ||
            personal.Collection(current.FishId, collection.View) != CollectionStatus.Caught) return;
        var viewport = ImGui.GetMainViewport();
        var end = current.Position + current.Size;
        if (current.Position.X < 0 || current.Position.Y < 0 || end.X > viewport.Size.X || end.Y > viewport.Size.Y) return;
        var texture = checkTexture?.GetWrapOrDefault();
        if (texture is null) return;
        ImGui.GetForegroundDrawList(viewport).AddImage(texture.Handle, viewport.Pos + current.Position,
            viewport.Pos + end, checkImage.Uv0, checkImage.Uv1);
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
