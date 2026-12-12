using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin.Services;
using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

/// <summary>Local, click-through ribbon. Preview and live catches use the same measured layout.</summary>
internal sealed class TrophyCatchBanner : Window
{
    private readonly TrophyCatchObserver observer;
    private readonly FishPreferences preferences;
    private readonly ITextureProvider textures;
    private TrophyCatchView current = new(TrophyCatchState.Waiting, [], false);
    private int firstNotice;

    public TrophyCatchBanner(TrophyCatchObserver observer, FishPreferences preferences, ITextureProvider textures)
        : base("###DuckbillFisher.TrophyCatchBanner")
    {
        this.observer = observer; this.preferences = preferences; this.textures = textures;
        IsOpen = true;
        ShowCloseButton = false;
        RespectCloseHotkey = false;
        Flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoNav |
            ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoBackground |
            ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoScrollWithMouse;
    }

    public override bool DrawConditions() => observer.View is { Preview: true, PreviewNotice: not null } ||
        preferences.View.TrophyCatch.Enabled && observer.View.Notices.Count > 0;

    private int Count => current.Preview ? current.PreviewNotice is null ? 0 : 1 : current.Notices.Count;
    private TrophyCatchNotice Notice(int index) => current.Preview ? current.PreviewNotice! : current.Notices[index];

    public override void PreDraw()
    {
        current = observer.View;
        firstNotice = 0;
        var viewport = ImGui.GetMainViewport();
        var settings = preferences.View.TrophyCatch;
        var unit = ImGui.GetFontSize();
        var width = Math.Max(1, Math.Min(unit * 42, viewport.WorkSize.X - unit));
        var height = StackHeight(width);
        // Keep the latest entry visible if a large UI scale cannot fit the whole stack.
        while (height > viewport.WorkSize.Y && firstNotice + 1 < Count)
        { firstNotice++; height = StackHeight(width); }
        height = Math.Min(height, Math.Max(1, viewport.WorkSize.Y));
        var x = viewport.WorkPos.X + (viewport.WorkSize.X - width) / 2 + settings.OffsetX;
        var y = viewport.WorkPos.Y + viewport.WorkSize.Y * .12f + settings.OffsetY;
        Position = new Vector2(Math.Clamp(x, viewport.WorkPos.X, viewport.WorkPos.X + Math.Max(0, viewport.WorkSize.X - width)),
            Math.Clamp(y, viewport.WorkPos.Y, viewport.WorkPos.Y + Math.Max(0, viewport.WorkSize.Y - height)));
        PositionCondition = ImGuiCond.Always;
        Size = new Vector2(width, Math.Max(1, height));
        SizeCondition = ImGuiCond.Always;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
    }

    public override void PostDraw() => ImGui.PopStyleVar(2);

    private float StackHeight(float width)
    {
        var height = ImGui.GetFontSize() * .6f;
        for (var i = firstNotice; i < Count; i++) height += Measure(Notice(i), width).Height + ImGui.GetFontSize() * .5f;
        return height;
    }

    public override void Draw()
    {
        var unit = ImGui.GetFontSize();
        var contentStart = ImGui.GetCursorScreenPos();
        var origin = contentStart + new Vector2(unit * .3f);
        var width = ImGui.GetWindowSize().X;
        for (var i = firstNotice; i < Count; i++)
        {
            var notice = Notice(i);
            var layout = Measure(notice, width);
            Entry(origin, width - unit * .6f, notice, layout);
            origin.Y += layout.Height + unit * .5f;
        }
        ImGui.SetCursorScreenPos(contentStart);
        ImGui.Dummy(new Vector2(width, Math.Max(1, StackHeight(width))));
    }

    private readonly record struct Layout(float Height, float Padding, float Icon, float TextWidth,
        float HeaderHeight, float GradeHeight, bool StackedHeader);

    private static Layout Measure(TrophyCatchNotice notice, float width)
    {
        var unit = ImGui.GetFontSize();
        var padding = unit * .9f;
        var icon = unit * 3;
        var textWidth = Math.Max(1, width - unit * .6f - padding * 3 - icon);
        var messageHeight = ImGui.CalcTextSize(notice.Message.Display, false, textWidth / 1.05f).Y * 1.05f;
        var grade = UiText.Get(notice.Grade == FishGrade.Legendary ? T.GradeLegendaryLabel : T.GradeBigLabel);
        var gradeHeight = ImGui.CalcTextSize(grade, false, textWidth / .8f).Y * .8f;
        var stacked = notice.Timing is { } timing &&
            (ImGui.CalcTextSize(grade).X + ImGui.CalcTextSize(timing.Display).X) * .8f + unit * 2 > textWidth;
        var headerHeight = gradeHeight + unit * .55f;
        if (stacked && notice.Timing is { } wrappedTiming)
            headerHeight += ImGui.CalcTextSize(wrappedTiming.Display, false, textWidth / .8f).Y * .8f + unit * .3f;
        return new(Math.Max(icon, headerHeight + messageHeight) + padding * 2, padding, icon,
            textWidth, headerHeight, gradeHeight, stacked);
    }

    private void Entry(Vector2 start, float width, TrophyCatchNotice notice, Layout layout)
    {
        var draw = ImGui.GetWindowDrawList();
        var unit = ImGui.GetFontSize();
        var end = start + new Vector2(width, layout.Height);
        var accent = notice.Grade == FishGrade.Legendary ? new Vector4(.91f, .75f, .43f, 1) : new Vector4(.53f, .77f, .87f, 1);
        uint Paint(Vector4 color) => ImGui.GetColorU32(color);
        var radius = unit * .35f;
        draw.AddRectFilled(start + new Vector2(0, unit * .2f), end + new Vector2(0, unit * .2f), Paint(new(0, 0, 0, .3f)), radius);
        draw.AddRectFilled(start, end, Paint(new(.035f, .045f, .055f, .94f)), radius);
        draw.AddRectFilledMultiColor(start + Vector2.One, end - Vector2.One,
            Paint(new(.16f, .17f, .17f, .35f)), Paint(new(.08f, .09f, .1f, .15f)),
            Paint(new(.03f, .04f, .05f, 0)), Paint(new(.08f, .09f, .09f, .12f)));
        draw.AddRect(start, end, Paint(accent with { W = .42f }), radius);
        draw.AddLine(start + new Vector2(unit, 1), new(end.X - unit, start.Y + 1), Paint(accent with { W = .6f }));
        draw.AddRectFilled(start + new Vector2(0, unit * .75f), new(start.X + unit * .15f, end.Y - unit * .75f), Paint(accent), unit * .08f);

        var iconStart = start + new Vector2(layout.Padding, (layout.Height - layout.Icon) / 2);
        draw.AddRectFilled(iconStart - new Vector2(unit * .2f), iconStart + new Vector2(layout.Icon + unit * .2f),
            Paint(accent with { W = .09f }), unit * .25f);
        draw.AddRect(iconStart - new Vector2(unit * .2f), iconStart + new Vector2(layout.Icon + unit * .2f),
            Paint(accent with { W = .5f }), unit * .25f);
        ImGui.SetCursorScreenPos(iconStart);
        UiWidgets.GameIcon(textures, notice.IconId, layout.Icon, "");

        var textStart = start + new Vector2(layout.Padding * 2 + layout.Icon, layout.Padding);
        var grade = UiText.Get(notice.Grade == FishGrade.Legendary ? T.GradeLegendaryLabel : T.GradeBigLabel);
        var font = ImGui.GetFont();
        draw.AddText(font, unit * .8f, textStart, Paint(accent), grade, layout.TextWidth);
        if (notice.Timing is { } timing)
        {
            var timingWidth = ImGui.CalcTextSize(timing.Display).X * .8f;
            var timingStart = layout.StackedHeader ? textStart + new Vector2(0, layout.GradeHeight + unit * .3f)
                : new Vector2(textStart.X + layout.TextWidth - timingWidth, textStart.Y);
            draw.AddText(font, unit * .8f, timingStart, Paint(new(.75f, .77f, .78f, 1)), timing.Display, layout.TextWidth);
        }
        var body = textStart + new Vector2(0, layout.HeaderHeight);
        draw.AddText(font, unit * 1.05f, body, Paint(new(.97f, .96f, .92f, 1)), notice.Message.Display, layout.TextWidth);
    }
}
