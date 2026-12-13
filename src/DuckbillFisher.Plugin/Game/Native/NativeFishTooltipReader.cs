using System.Numerics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace DuckbillFisher.Plugin;

internal enum FishTooltipState { NotOpen, WrongThread, UnsupportedShape, IconMismatch, InvalidGeometry, Ready }
internal sealed record FishTooltipReading(FishTooltipState State, Vector2 Position = default, Vector2 Size = default);

/// <summary>Reads the current tooltip on Framework only. No native calls, writes or retained pointers.</summary>
internal sealed class NativeFishTooltipReader(IGameGui gui, IFramework framework)
{
    public unsafe FishTooltipReading Read(uint expectedIcon)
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
        if (!NativeBaitUiReader.TryBounds(match, addon->RootNode, out var position, out var size))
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
