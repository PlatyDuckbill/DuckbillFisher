using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

/// <summary>Local, click-through overlay. Draw consumes managed snapshots only.</summary>
internal sealed class TrophyCatchBanner : Window
{
    private readonly TrophyCatchObserver observer;
    private readonly FishPreferences preferences;
    private readonly ITextureProvider textures;
    private float lastHeight = 100;

    public TrophyCatchBanner(TrophyCatchObserver observer, FishPreferences preferences, ITextureProvider textures)
        : base("###DuckbillFisher.TrophyCatchBanner")
    {
        this.observer = observer; this.preferences = preferences; this.textures = textures;
        IsOpen = true;
        ShowCloseButton = false;
        RespectCloseHotkey = false;
        Flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing |
            ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.AlwaysAutoResize;
    }

    public override bool DrawConditions() => observer.View is { Preview: true } ||
        preferences.View.TrophyCatch.Enabled && observer.View.Notices.Count > 0;

    public override void PreDraw()
    {
        var viewport = ImGui.GetMainViewport();
        var settings = preferences.View.TrophyCatch;
        var width = Math.Max(1, Math.Min(ImGui.GetFontSize() * 36, viewport.WorkSize.X - 24));
        var x = viewport.WorkPos.X + (viewport.WorkSize.X - width) / 2 + settings.OffsetX;
        var y = viewport.WorkPos.Y + viewport.WorkSize.Y * .12f + settings.OffsetY;
        Position = new Vector2(Math.Clamp(x, viewport.WorkPos.X, viewport.WorkPos.X + Math.Max(0, viewport.WorkSize.X - width)),
            Math.Clamp(y, viewport.WorkPos.Y, viewport.WorkPos.Y + Math.Max(0, viewport.WorkSize.Y - lastHeight)));
        PositionCondition = ImGuiCond.Always;
        Size = new Vector2(width, 0);
        SizeCondition = ImGuiCond.Always;
    }

    public override void Draw()
    {
        var current = observer.View;
        if (current.Preview)
        {
            ImGui.TextDisabled(UiText.Get(T.TrophyCatchPreviewLabel));
            Entry(0, FishGrade.Legendary, new(T.TrophyCatchTimed, new UiMessage(T.TrophyCatchPreviewPlayer),
                new UiMessage(T.TrophyCatchPreviewFish), 3, 24, 1));
        }
        else foreach (var notice in current.Notices)
        {
            if (notice != current.Notices[0]) ImGui.Separator();
            ImGui.PushID(notice.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Entry(notice.IconId, notice.Grade, notice.Message);
            ImGui.PopID();
        }
        lastHeight = ImGui.GetWindowSize().Y;
    }

    private void Entry(uint icon, FishGrade grade, UiMessage message)
    {
        if (ImGui.BeginTable("###TrophyCatchEntry", 2, ImGuiTableFlags.SizingFixedFit))
        {
            ImGui.TableSetupColumn("###Icon", ImGuiTableColumnFlags.WidthFixed, ImGui.GetTextLineHeight() * 2.2f);
            ImGui.TableSetupColumn("###Message", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableNextRow(); ImGui.TableNextColumn();
            if (icon != 0) UiWidgets.GameIcon(textures, icon, ImGui.GetTextLineHeight() * 2.2f, "");
            else ImGui.TextUnformatted("★");
            ImGui.TableNextColumn();
            ImGui.TextColored(grade == FishGrade.Legendary ? new Vector4(1, .72f, .32f, 1) : new Vector4(.5f, .82f, 1, 1),
                UiText.Get(grade == FishGrade.Legendary ? T.GradeLegendaryLabel : T.GradeBigLabel));
            ImGui.TextWrapped(message.Display);
            ImGui.EndTable();
        }
    }
}
