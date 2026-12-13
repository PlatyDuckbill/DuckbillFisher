using System.Numerics;
using Dalamud.Plugin.Services;
using Lumina.Data.Files;
using Lumina.Data.Parsing.Uld;

namespace DuckbillFisher.Plugin;

internal sealed record FishTooltipCheckImage(uint IconNode, uint GroupNode, uint ImageNode, uint PartsList,
    ushort Part, ushort U, ushort V, ushort Width, ushort Height, string Path, Vector2 Uv0, Vector2 Uv1)
{
    // ItemDetail.uld's collected mark, verified on both installed clients. These are UI node IDs,
    // not memory offsets. Resolve the actual texture/region from the installed ULD, not a copy.
    public static FishTooltipCheckImage? Read(IDataManager data, IPluginLog log)
    {
        try
        {
            var uld = data.GetFile<UldFile>("ui/uld/ItemDetail.uld");
            if (uld is null) return null;
            var icon = uld.WidgetData.Nodes.Single(node => node.NodeId == 32);
            var group = uld.WidgetData.Nodes.Single(node => node.NodeId == 18);
            var image = uld.WidgetData.Nodes.Single(node => node.NodeId == 19);
            if (icon.NodeType < 1000 || group.ParentId != icon.ParentId || image.ParentId != group.NodeId ||
                image.NodeType != 2 || image.Node is not NodeData.ImageNode imageData || imageData.FlipH || imageData.FlipV)
                return null;
            var parts = uld.Parts.Single(parts => parts.Id == imageData.PartListId);
            if (imageData.PartId > ushort.MaxValue || imageData.PartId >= parts.Parts.Length) return null;
            var part = parts.Parts[imageData.PartId];
            var asset = uld.AssetData.Single(asset => asset.Id == part.TextureId);
            var path = new string(asset.Path).TrimEnd('\0');
            if (!path.StartsWith("ui/uld/", StringComparison.Ordinal) || !path.EndsWith(".tex", StringComparison.Ordinal))
                return null;
            var tex = data.GetFile<TexFile>(path);
            if (tex is null || tex.Header.Width == 0 || tex.Header.Height == 0 || part.W is < 1 or > 64 ||
                part.H is < 1 or > 64 || part.U + part.W > tex.Header.Width || part.V + part.H > tex.Header.Height)
                return null;
            var textureSize = new Vector2(tex.Header.Width, tex.Header.Height);
            return new(icon.NodeId, group.NodeId, image.NodeId, imageData.PartListId, (ushort)imageData.PartId,
                part.U, part.V, part.W, part.H, path, new Vector2(part.U, part.V) / textureSize,
                new Vector2(part.U + part.W, part.V + part.H) / textureSize);
        }
        catch (Exception ex)
        {
            // Only managed, installed-file parsing occurs here; no game pointers are accessed.
            log.Warning(ex, "FishTooltipCheckImageUnavailable");
            return null;
        }
    }
}
