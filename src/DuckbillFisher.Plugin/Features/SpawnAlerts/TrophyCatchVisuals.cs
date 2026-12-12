using System.Numerics;
using Dalamud.Bindings.ImGui;
using DuckbillFisher.Core;

namespace DuckbillFisher.Plugin;

/// <summary>Deterministic, local decoration and an original vector fish. No retained particles or game access.</summary>
internal static class TrophyCatchVisuals
{
    public static bool IsIntense(TrophyCatchStyle style) => style is TrophyCatchStyle.AchievementIntense or TrophyCatchStyle.FishingIntense;
    public static bool IsFishing(TrophyCatchStyle style) => style is TrophyCatchStyle.Fishing or TrophyCatchStyle.FishingIntense;
    public static Vector4 Accent(TrophyCatchStyle style, bool legendary) => IsFishing(style)
        ? legendary ? new(.63f, .82f, 1, 1) : new(.39f, .66f, 1, 1)
        : legendary ? new(.96f, .8f, .45f, 1) : new(.65f, .81f, .89f, 1);

    public static void Draw(Vector2 start, Vector2 end, Vector2 center, float unit, TrophyCatchNotice notice,
        double age, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        var legendary = notice.Grade == FishGrade.Legendary;
        var intense = IsIntense(notice.Style);
        var fishing = IsFishing(notice.Style);
        var accent = Accent(notice.Style, legendary);
        var strength = legendary ? 1f : .72f;
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * animation.Opacity });
        uint Glow(float alpha) => Paint(accent with { W = alpha * strength });
        var radius = unit * .32f;
        draw.AddRectFilled(start + new Vector2(0, unit * .2f), end + new Vector2(0, unit * .2f),
            Paint(new(0, 0, 0, .3f)), radius);
        draw.AddRectFilled(start, end, Paint(fishing ? new(.025f, .055f, .13f, .96f) : new(.035f, .035f, .04f, .95f)), radius);
        draw.AddRectFilledMultiColor(start + Vector2.One, end - Vector2.One,
            Glow(.12f), Glow(.025f), Paint(new(.025f, .035f, .06f, .12f)), Glow(.025f));
        draw.AddRect(start, end, Glow((intense ? .64f : .42f) + animation.Flash * .2f),
            radius, ImDrawFlags.None, unit * (intense ? .075f : .055f));
        draw.PushClipRect(start + Vector2.One, end - Vector2.One, true);

        if (!fishing)
        {
            // Strong gold uses one clean light ribbon, not radial beams or confetti.
            if (intense && age is > .12 and < .95)
            {
                var impact = MathF.Sin((float)(age - .12) / .83f * MathF.PI);
                var bandStart = new Vector2(center.X, center.Y - unit * .6f);
                var bandEnd = new Vector2(end.X, center.Y + unit * .6f);
                draw.AddRectFilledMultiColor(bandStart, bandEnd, Glow(impact * .18f), Glow(0), Glow(0), Glow(impact * .18f));
                draw.AddLine(new(start.X + unit * .8f, start.Y + unit * .17f),
                    new(end.X - unit * .8f, start.Y + unit * .17f), Glow(.35f + impact * .6f), unit * .08f);
            }
            draw.AddLine(start + new Vector2(unit, 1), new(end.X - unit, start.Y + 1), Glow(.7f), unit * .06f);
            draw.AddLine(new(start.X + unit, end.Y - 2), end - new Vector2(unit, 2), Glow(.22f));
            var diamond = new Vector2(end.X - unit * .55f, (start.Y + end.Y) / 2);
            draw.AddQuadFilled(diamond - new Vector2(unit * .11f, 0), diamond - new Vector2(0, unit * .24f),
                diamond + new Vector2(unit * .11f, 0), diamond + new Vector2(0, unit * .24f), Glow(.6f));
            if (!intense)
            {
                // Retain the ordinary version's small sparkle treatment.
                var count = legendary ? 28 : 14;
                for (var i = 0; i < count; i++)
                {
                    var p = (float)(age - .12 - i % 5 * .035);
                    if (p is < 0 or > 1.65f) continue;
                    var angle = i * 2.399963f;
                    var distance = unit * (1.4f + p * (1.8f + i % 7 * .65f));
                    var position = center + new Vector2(MathF.Cos(angle) * distance * 1.55f + p * unit * 1.8f,
                        MathF.Sin(angle) * distance * .6f - p * unit * .22f);
                    var opacity = MathF.Pow(1 - p / 1.65f, 2) * .65f;
                    var size = unit * (i % 4 == 0 ? .075f : .035f);
                    draw.AddCircleFilled(position, size, Glow(opacity), 8);
                    if (i % 4 == 0)
                    {
                        draw.AddLine(position - new Vector2(size * 2.5f, 0), position + new Vector2(size * 2.5f, 0), Glow(opacity * .7f));
                        draw.AddLine(position - new Vector2(0, size * 2.5f), position + new Vector2(0, size * 2.5f), Glow(opacity * .7f));
                    }
                }
            }
        }
        else if (intense && age is > .22 and < .85)
        {
            var impact = MathF.Sin((float)(age - .22) / .63f * MathF.PI);
            draw.AddRectFilledMultiColor(new(start.X, center.Y - unit * .45f), new(end.X, center.Y + unit * .45f),
                Glow(impact * .14f), Glow(0), Glow(0), Glow(impact * .14f));
        }

        if (animation.Sweep is > 0 and < 1)
        {
            var band = unit * (intense ? 4 : 3);
            var x = start.X + (end.X - start.X + band) * animation.Sweep - band;
            draw.AddRectFilledMultiColor(new(x, start.Y), new(x + band, end.Y),
                Glow(0), Glow(intense ? .19f : .1f), Glow(.015f), Glow(0));
        }
        draw.PopClipRect();
    }

    public static void DrawFishingIcon(Vector2 center, float iconSize, float unit, TrophyCatchNotice notice,
        double age, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        var intense = IsIntense(notice.Style);
        var legendary = notice.Grade == FishGrade.Legendary;
        var accent = Accent(notice.Style, legendary);
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * animation.Opacity });
        var progress = Math.Clamp((float)(age - .06) / .54f, 0, 1);
        var lift = 1 - MathF.Pow(1 - progress, 3);
        var back = progress - 1;
        var pop = 1 + 2.70158f * back * back * back + 1.70158f * back * back;
        var fishCenter = center + new Vector2(0, (1 - lift) * iconSize * .8f - MathF.Sin(progress * MathF.PI) * iconSize * .12f);
        var size = iconSize / 1.8f * (.65f + .35f * pop) * (intense ? 1.12f : 1);
        var angle = -.5f * (1 - progress);
        var sine = MathF.Sin(angle);
        var cosine = MathF.Cos(angle);
        Vector2 Point(float x, float y) => fishCenter + new Vector2((x + .15f) * cosine - y * sine,
            (x + .15f) * sine + y * cosine) * size;

        // The line ends at the fish's mouth and visibly lifts with it.
        if (age < 1.1)
        {
            var mouth = Point(.65f, 0);
            var lineStart = new Vector2(center.X + iconSize * .25f, center.Y - iconSize * .62f);
            var bend = Vector2.Lerp(lineStart + new Vector2(-unit * .6f, unit * 1.4f),
                (lineStart + mouth) / 2, lift);
            var alpha = Math.Clamp((1.1f - (float)age) / .35f, 0, 1);
            draw.AddBezierCubic(lineStart, bend, mouth - new Vector2(0, unit * .3f), mouth,
                Paint(new(.86f, .94f, 1, alpha * .8f)), unit * .075f);
        }

        // Only a few launch droplets: the silhouette, rather than a water background, is the focal point.
        var dropletCount = intense ? 10 : 6;
        for (var i = 0; i < dropletCount; i++)
        {
            var p = (float)(age - .12 - i % 3 * .035);
            if (p is < 0 or > .75f) continue;
            var direction = i % 2 == 0 ? -1 : 1;
            var origin = center + new Vector2(0, iconSize * .42f);
            var position = origin + new Vector2(direction * unit * p * (1.8f + i % 5 * .6f),
                -MathF.Sin(p / .75f * MathF.PI) * unit * (.4f + i % 3 * .3f));
            draw.AddCircleFilled(position, unit * (intense ? .075f : .05f),
                Paint(accent with { W = (1 - p / .75f) * .65f }), 10);
        }

        // A single compact catch stamp lands with the icon, instead of a burst of rays.
        if (age is > .24 and < .85)
        {
            var p = (float)(age - .24) / .61f;
            draw.AddCircle(center, iconSize * (.47f + p * .15f),
                Paint(accent with { W = (1 - p) * (intense ? .75f : .32f) }), 48, unit * (intense ? .1f : .06f));
        }

        var body = Paint(new(.9f, .96f, 1, .98f));
        draw.AddTriangleFilled(Point(-.95f, -.34f), Point(-.48f, 0), Point(-.95f, .34f), body);
        draw.AddTriangleFilled(Point(-.15f, -.2f), Point(.12f, -.49f), Point(.32f, -.17f), body);
        draw.AddTriangleFilled(Point(-.06f, .18f), Point(.14f, .37f), Point(.32f, .17f), body);
        for (var i = 0; i < 24; i++)
        {
            var theta = i * MathF.Tau / 24;
            draw.PathLineTo(Point(.05f + MathF.Cos(theta) * .6f, MathF.Sin(theta) * .28f));
        }
        draw.PathFillConvex(body);
        draw.AddCircleFilled(Point(.43f, -.07f), size * .045f, Paint(new(.035f, .12f, .27f, 1)), 12);
    }
}
