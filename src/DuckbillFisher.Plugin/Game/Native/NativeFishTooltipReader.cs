using System.Numerics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace DuckbillFisher.Plugin;

internal enum FishTooltipState { NotOpen, WrongThread, UnsupportedShape, IconMismatch, InvalidGeometry, NativeCheckVisible, Ready }
internal sealed record FishTooltipReading(FishTooltipState State, Vector2 Position = default, Vector2 Size = default);

/// <summary>Reads the current tooltip on Framework only. No native calls, writes or retained pointers.</summary>
internal sealed class NativeFishTooltipReader(IGameGui gui, IFramework framework)
{
    public unsafe FishTooltipReading Read(uint expectedIcon, FishTooltipCheckImage check)
    {
        if (!framework.IsInFrameworkUpdateThread) return new(FishTooltipState.WrongThread);
        if (gui.GameUiHidden) return new(FishTooltipState.NotOpen);
        var handle = gui.GetAddonByName("ItemDetail");
        if (handle.IsNull) return new(FishTooltipState.NotOpen);
        var addon = (AddonItemDetail*)handle.Address;
        if (!addon->IsVisible || !addon->IsReady) return new(FishTooltipState.NotOpen);
        var manager = addon->UldManager;
        if (manager.NodeList == null || manager.NodeListCount is < 1 or > 512 ||
            manager.NodeListCount > manager.NodeListSize || addon->RootNode == null || addon->HeaderGroup == null)
            return new(FishTooltipState.UnsupportedShape);

        // ItemIcon is private in both installed ClientStructs builds. Locate a unique icon
        // through the public node list and component metadata; never read its private offset.
        var hasHeader = false;
        for (var i = 0; i < manager.NodeListCount; i++)
            if (manager.NodeList[i] == addon->HeaderGroup) hasHeader = true;
        if (!hasHeader || !NativeBaitUiReader.Visible(addon->RootNode) || !NativeBaitUiReader.Visible(addon->HeaderGroup))
            return new(FishTooltipState.UnsupportedShape);

        AtkResNode* match = null;
        for (var i = 0; i < manager.NodeListCount; i++)
        {
            var node = manager.NodeList[i];
            if (node == null || (uint)node->Type < 1000 || !Under(node, addon->HeaderGroup)) continue;
            var component = ((AtkComponentNode*)node)->Component;
            if (component == null || component->OwnerNode != (AtkComponentNode*)node) continue;
            var info = component->UldManager;
            if (info.BaseType != AtkUldManagerBaseType.Component || info.Objects == null ||
                ((AtkUldComponentInfo*)info.Objects)->ComponentType != ComponentType.Icon) continue;
            if (((AtkComponentIcon*)component)->IconId != expectedIcon || !NativeBaitUiReader.Visible(node)) continue;
            if (match != null) return new(FishTooltipState.IconMismatch);
            match = node;
        }
        if (match == null) return new(FishTooltipState.IconMismatch);
        if (match->NodeId != check.IconNode || match->ParentNode != addon->HeaderGroup ||
            !NativeBaitUiReader.TryBounds(match, addon->RootNode, out _, out _))
            return new(FishTooltipState.InvalidGeometry);

        var group = addon->CollectedImageGroup;
        var hasGroup = false;
        AtkImageNode* image = null;
        for (var i = 0; i < manager.NodeListCount; i++)
        {
            var node = manager.NodeList[i];
            if (node == null) continue;
            if (node == group && node->NodeId == check.GroupNode && node->ParentNode == addon->HeaderGroup)
                hasGroup = true;
            if (node->NodeId == check.ImageNode && node->Type == NodeType.Image && node->ParentNode == group)
                image = (AtkImageNode*)node;
        }
        if (!hasGroup || image == null || image->PartsList == null || image->PartsList->Id != check.PartsList ||
            image->PartsList->Parts == null || image->PartsList->PartCount is < 1 or > 512 ||
            image->PartId >= image->PartsList->PartCount || image->PartId != check.Part ||
            (image->Flags & (ImageNodeFlags.FlipH | ImageNodeFlags.FlipV)) != 0)
            return new(FishTooltipState.UnsupportedShape);
        var part = image->PartsList->Parts[image->PartId];
        if (part.U != check.U || part.V != check.V || part.Width != check.Width || part.Height != check.Height)
            return new(FishTooltipState.UnsupportedShape);
        // Avoid a duplicate if the game itself already displays the collected mark.
        if (NativeBaitUiReader.Visible((AtkResNode*)image)) return new(FishTooltipState.NativeCheckVisible);

        // Hidden image transforms need not be current. Reconstruct its local placement from
        // the visible header and the game's own group/image layout, with no guessed inset.
        var header = addon->HeaderGroup;
        var transform = header->Transform;
        if (Math.Abs(transform.M12) > 0.01f || Math.Abs(transform.M21) > 0.01f ||
            group->Rotation != 0 || image->Rotation != 0 || group->ScaleX != 1 || group->ScaleY != 1 ||
            image->ScaleX != 1 || image->ScaleY != 1 || transform.M11 is < 0.5f or > 3 || transform.M22 is < 0.5f or > 3)
            return new(FishTooltipState.InvalidGeometry);
        var position = new Vector2(header->ScreenX + (group->X + image->X) * transform.M11,
            header->ScreenY + (group->Y + image->Y) * transform.M22);
        var size = new Vector2(image->Width * transform.M11, image->Height * transform.M22);
        var root = addon->RootNode;
        var rootEnd = new Vector2(root->ScreenX + root->Width * root->Transform.M11,
            root->ScreenY + root->Height * root->Transform.M22);
        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(size.X) || !float.IsFinite(size.Y) ||
            !float.IsFinite(rootEnd.X) || !float.IsFinite(rootEnd.Y) || size.X is < 1 or > 192 || size.Y is < 1 or > 192 ||
            position.X < root->ScreenX || position.Y < root->ScreenY ||
            position.X + size.X > rootEnd.X || position.Y + size.Y > rootEnd.Y)
            return new(FishTooltipState.InvalidGeometry);
        return new(FishTooltipState.Ready, position, size);
    }

    private static unsafe bool Under(AtkResNode* node, AtkResNode* parent)
    {
        for (var depth = 0; node != null && depth < 24; depth++, node = node->ParentNode)
            if (node == parent) return true;
        return false;
    }
}
