using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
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
    private float scale = TrophyCatchSettings.DefaultScalePercent / 100f;
    private float Unit => ImGui.GetFontSize() * scale;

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
        scale = settings.ScalePercent / 100f;
        var unit = Unit;
        var naturalWidth = unit * 24;
        for (var i = 0; i < Count; i++) naturalWidth = Math.Max(naturalWidth, NaturalWidth(Notice(i)));
        var width = Math.Max(1, Math.Min(Math.Min(naturalWidth, unit * 44), viewport.WorkSize.X - unit));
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
        var height = Unit * .6f;
        for (var i = firstNotice; i < Count; i++) height += Measure(Notice(i), width).Height + Unit * .5f;
        return height;
    }

    public override void Draw()
    {
        var unit = Unit;
        var contentStart = ImGui.GetCursorScreenPos();
        var origin = contentStart + new Vector2(unit * .3f);
        var width = ImGui.GetWindowSize().X;
        for (var i = firstNotice; i < Count; i++)
        {
            var notice = Notice(i);
            var layout = Measure(notice, width);
            var age = observer.Age(notice.StartedAt);
            var animation = TrophyCatchVisuals.Animation(notice.Style, age);
            if (animation.Opacity > 0)
                Entry(origin, width - unit * .6f, notice, layout, age, animation);
            origin.Y += layout.Height + unit * .5f;
        }
        ImGui.SetCursorScreenPos(contentStart);
        ImGui.Dummy(new Vector2(width, Math.Max(1, StackHeight(width))));
    }

    private readonly record struct Layout(float Height, float Padding, float Icon, float Symbol, float TextWidth,
        float HeaderHeight, float GradeHeight, float MessageHeight, float TextHeight, bool StackedHeader);

    private float ItemIconSize(TrophyCatchNotice notice) => Unit *
        (TrophyCatchVisuals.IsFishing(notice.Style) && notice.Grade == FishGrade.Legendary ? 4.5f : 3.35f);
    private float FishSymbolSize(TrophyCatchNotice notice) => TrophyCatchVisuals.IsFishing(notice.Style)
        ? Unit * (notice.Grade == FishGrade.Legendary ? 5.8f : 3.8f) : 0;
    private float Padding(TrophyCatchNotice notice) => Unit *
        (TrophyCatchVisuals.IsFishing(notice.Style) && notice.Design == TrophyBannerDesign.Mist ? 1 : .8f);
    private static float MessageSize(TrophyCatchNotice notice) => !notice.FishFocus ? 1.2f
        : TrophyCatchVisuals.IsFishing(notice.Style) ? notice.Design switch
        { TrophyBannerDesign.Abyss => 1.7f, TrophyBannerDesign.Storm => 1.6f, TrophyBannerDesign.Trophy => 1.6f,
            TrophyBannerDesign.Mist => 1.4f, _ => 1.5f } : 1.5f;

    private float NaturalWidth(TrophyCatchNotice notice)
    {
        var grade = UiText.Get(notice.Grade == FishGrade.Legendary ? T.GradeLegendaryLabel : T.GradeBigLabel);
        var header = ImGui.CalcTextSize(grade).X * .84f * scale;
        if (notice.Timing is { } timing) header += ImGui.CalcTextSize(timing.Display).X * .84f * scale + Unit * 2;
        var copyWidth = notice.FishFocus
            ? Math.Max(ImGui.CalcTextSize(notice.FishTitle.Display).X * MessageSize(notice) * scale,
                ImGui.CalcTextSize(notice.Catcher.Display).X * .9f * scale)
            : ImGui.CalcTextSize(notice.Message.Display).X * 1.2f * scale;
        return Math.Max(header, copyWidth) +
            Unit * .6f + Padding(notice) * (TrophyCatchVisuals.IsFishing(notice.Style) ? 4 : 3) + ItemIconSize(notice) + FishSymbolSize(notice);
    }

    private Layout Measure(TrophyCatchNotice notice, float width)
    {
        var unit = Unit;
        var padding = Padding(notice);
        var icon = ItemIconSize(notice);
        var symbol = FishSymbolSize(notice);
        var textWidth = Math.Max(1, width - unit * .6f - padding * (symbol > 0 ? 4 : 3) - icon - symbol);
        var messageScale = MessageSize(notice) * scale;
        var message = notice.FishFocus ? notice.FishTitle.Display : notice.Message.Display;
        var messageHeight = ImGui.CalcTextSize(message, false, textWidth / messageScale).Y * messageScale;
        var catcherHeight = notice.FishFocus
            ? ImGui.CalcTextSize(notice.Catcher.Display, false, textWidth / (.9f * scale)).Y * .9f * scale + unit * .3f : 0;
        var grade = UiText.Get(notice.Grade == FishGrade.Legendary ? T.GradeLegendaryLabel : T.GradeBigLabel);
        var gradeHeight = ImGui.CalcTextSize(grade, false, textWidth / (.84f * scale)).Y * .84f * scale;
        var stacked = notice.Timing is { } timing &&
            (ImGui.CalcTextSize(grade).X + ImGui.CalcTextSize(timing.Display).X) * .84f * scale + unit * 2 > textWidth;
        var headerHeight = gradeHeight + unit * .55f;
        if (stacked && notice.Timing is { } wrappedTiming)
            headerHeight += ImGui.CalcTextSize(wrappedTiming.Display, false, textWidth / (.84f * scale)).Y * .84f * scale + unit * .3f;
        var textHeight = headerHeight + messageHeight + catcherHeight;
        return new(Math.Max(Math.Max(icon, symbol), textHeight) + padding * 2, padding, icon, symbol,
            textWidth, headerHeight, gradeHeight, messageHeight, textHeight, stacked);
    }

    private void Entry(Vector2 start, float width, TrophyCatchNotice notice, Layout layout, double age, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        var unit = Unit;
        var end = start + new Vector2(width, layout.Height);
        var accent = TrophyCatchVisuals.Accent(notice.Style, notice.Grade == FishGrade.Legendary, notice.Design);
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * animation.Opacity });
        draw.PushClipRect(start, new Vector2(start.X + width * animation.Reveal, end.Y + unit * .25f), true);
        var fishing = TrophyCatchVisuals.IsFishing(notice.Style);
        var legendary = notice.Grade == FishGrade.Legendary;
        var iconStart = new Vector2(fishing ? end.X - layout.Padding - layout.Icon : start.X + layout.Padding,
            start.Y + (layout.Height - layout.Icon) / 2);
        var iconCenter = iconStart + new Vector2(layout.Icon / 2);
        var fishCenter = start + new Vector2(layout.Padding + layout.Symbol / 2, layout.Height / 2);
        TrophyCatchVisuals.Draw(start, end, fishing ? fishCenter : iconCenter, unit, notice, age, animation);
        draw.AddRectFilled(iconStart - new Vector2(unit * .2f), iconStart + new Vector2(layout.Icon + unit * .2f),
            Paint(accent with { W = .09f }), unit * .25f);
        draw.AddRect(iconStart - new Vector2(unit * .2f), iconStart + new Vector2(layout.Icon + unit * .2f),
            Paint(accent with { W = .5f }), unit * .25f);
        var intense = TrophyCatchVisuals.IsIntense(notice.Style);
        var iconScale = 1 + animation.Flash * (fishing
            ? legendary ? intense ? .2f : .14f : intense ? .12f : .075f
            : legendary ? intense ? .12f : .075f : intense ? .08f : .04f);
        var iconSize = layout.Icon * iconScale;
        DrawItemIcon(notice.IconId, iconCenter, iconSize, animation.Opacity);
        if (legendary)
            TrophyCatchVisuals.DrawCrown(iconCenter + (fishing
                    ? new Vector2(layout.Icon / 2 - unit * .3f, -layout.Icon / 2 + unit * .3f)
                    : new Vector2(iconSize / 2 - unit * .12f, -iconSize / 2 + unit * .12f)),
                unit * (fishing ? 1.35f : 1), accent, fishing ? animation with
                { Opacity = animation.Opacity * Math.Clamp((float)(age - .5) / .24f, 0, 1) } : animation);
        if (fishing)
            TrophyCatchVisuals.DrawFishingIcon(fishCenter, layout.Symbol, unit, notice, age, animation,
                start + Vector2.One, new Vector2(start.X + layout.Padding * 1.75f + layout.Symbol, end.Y - 1));

        var textStart = start + new Vector2(layout.Padding * 2 + (fishing ? layout.Symbol : layout.Icon),
            (layout.Height - layout.TextHeight) / 2);
        var grade = UiText.Get(notice.Grade == FishGrade.Legendary ? T.GradeLegendaryLabel : T.GradeBigLabel);
        var font = ImGui.GetFont();
        if (fishing && notice.Design is TrophyBannerDesign.Trophy or TrophyBannerDesign.Storm)
            draw.AddRectFilled(textStart - new Vector2(unit * .18f, unit * .1f),
                textStart + new Vector2(Math.Min(layout.TextWidth, ImGui.CalcTextSize(grade).X * .84f * scale + unit * .18f),
                    layout.GradeHeight + unit * .1f), Paint(accent with { W = .12f }), unit * .15f);
        draw.AddText(font, unit * .84f, textStart, Paint(accent), grade, layout.TextWidth);
        if (notice.Timing is { } timing)
        {
            var timingWidth = ImGui.CalcTextSize(timing.Display).X * .84f * scale;
            var timingStart = layout.StackedHeader ? textStart + new Vector2(0, layout.GradeHeight + unit * .3f)
                : new Vector2(textStart.X + layout.TextWidth - timingWidth, textStart.Y);
            draw.AddText(font, unit * .84f, timingStart, Paint(new(.75f, .77f, .78f, 1)), timing.Display, layout.TextWidth);
        }
        var body = textStart + new Vector2(0, layout.HeaderHeight);
        draw.AddText(font, unit * MessageSize(notice), body, Paint(new(.97f, .96f, .92f, 1)),
            notice.FishFocus ? notice.FishTitle.Display : notice.Message.Display, layout.TextWidth);
        if (notice.FishFocus)
            draw.AddText(font, unit * .9f, body + new Vector2(0, layout.MessageHeight + unit * .3f),
                Paint(new(.74f, .8f, .88f, 1)), notice.Catcher.Display, layout.TextWidth);
        draw.PopClipRect();
    }

    private void DrawItemIcon(uint iconId, Vector2 center, float size, float opacity)
    {
        var draw = ImGui.GetWindowDrawList();
        // Borrow Dalamud's texture only for this draw. AddImage needs an explicit tint to fade with the ribbon.
        if (iconId != 0 && textures.TryGetFromGameIcon(new GameIconLookup(iconId), out var texture) &&
            texture.TryGetWrap(out var image, out _))
        {
            var ratio = size / Math.Max(1, Math.Max(image.Width, image.Height));
            var actual = new Vector2(Math.Max(1, MathF.Round(image.Width * ratio)), Math.Max(1, MathF.Round(image.Height * ratio)));
            var position = center - actual / 2;
            draw.AddImage(image.Handle, position, position + actual, Vector2.Zero, Vector2.One,
                ImGui.GetColorU32(new Vector4(1, 1, 1, opacity)));
        }
        else
            draw.AddText(center - new Vector2(size * .25f, size * .5f),
                ImGui.GetColorU32(new Vector4(.6f, .65f, .7f, opacity)), "?");
    }
}
