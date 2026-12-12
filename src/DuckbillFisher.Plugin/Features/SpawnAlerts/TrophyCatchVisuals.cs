using System.Numerics;
using Dalamud.Bindings.ImGui;
using DuckbillFisher.Core;

namespace DuckbillFisher.Plugin;

/// <summary>Bounded, deterministic decoration. No textures, retained particles, timers or game access.</summary>
internal static class TrophyCatchVisuals
{
    public static bool IsIntense(TrophyCatchStyle style) => style is TrophyCatchStyle.AchievementIntense or TrophyCatchStyle.FishingIntense;
    public static Vector4 Accent(TrophyCatchStyle style, bool legendary) => style switch
    {
        TrophyCatchStyle.Fishing or TrophyCatchStyle.FishingIntense => legendary ? new(.5f, .95f, .82f, 1) : new(.4f, .75f, .88f, 1),
        _ => legendary ? new(.96f, .8f, .45f, 1) : new(.65f, .81f, .89f, 1),
    };

    public static void Draw(Vector2 start, Vector2 end, Vector2 center, float unit, TrophyCatchNotice notice,
        double age, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        var legendary = notice.Grade == FishGrade.Legendary;
        var intense = IsIntense(notice.Style);
        var fishing = notice.Style is TrophyCatchStyle.Fishing or TrophyCatchStyle.FishingIntense;
        var accent = Accent(notice.Style, legendary);
        var strength = legendary ? 1f : .72f;
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * animation.Opacity });
        uint Glow(float alpha) => Paint(accent with { W = alpha * strength });
        var radius = unit * .4f;
        draw.AddRectFilled(start + new Vector2(0, unit * .22f), end + new Vector2(0, unit * .22f), Paint(new(0, 0, 0, .3f)), radius);
        draw.AddRectFilled(start, end, Paint(new(.025f, .035f, .05f, .94f)), radius);
        draw.AddRectFilledMultiColor(start + Vector2.One, end - Vector2.One,
            Glow(.14f), Glow(.035f), Paint(new(.025f, .04f, .06f, .15f)), Glow(.04f));
        draw.AddRect(start, end, Glow((intense ? .72f : .42f) + animation.Flash * .28f), radius,
            ImDrawFlags.None, unit * (intense ? .1f + animation.Flash * .1f : .06f));
        draw.PushClipRect(start + Vector2.One, end - Vector2.One, true);
        // A pronounced impact, followed by a quiet hold: bright center and broad light rays only on entry.
        if (intense && age < 1.1)
        {
            var impact = MathF.Sin(Math.Clamp((float)age / .7f, 0, 1) * MathF.PI);
            draw.AddCircleFilled(center, unit * (1.8f + animation.Reveal * 2.2f), Glow(impact * .26f), 48);
            for (var ray = 0; ray < 12; ray++)
            {
                var targetY = start.Y + (end.Y - start.Y) * ray / 11;
                var target = new Vector2(end.X, targetY);
                draw.AddTriangleFilled(center, target - new Vector2(0, unit * .11f),
                    target + new Vector2(0, unit * .11f), Glow(impact * (fishing ? .1f : .22f)));
            }
        }
        switch (notice.Style)
        {
            case TrophyCatchStyle.Fishing:
            case TrophyCatchStyle.FishingIntense:
                var waterY = end.Y - unit * .48f;
                var settle = 1 - Math.Clamp((float)age / 2, 0, 1);
                for (var layer = 0; layer < 2; layer++)
                {
                    var previous = new Vector2(start.X + unit * .5f, waterY);
                    for (var segment = 1; segment <= 24; segment++)
                    {
                        var x = start.X + unit * .5f + (end.X - start.X - unit) * segment / 24;
                        var y = waterY + layer * unit * .13f + MathF.Sin(segment * .7f - (float)age * 5 + layer) * unit * .12f * settle;
                        var next = new Vector2(x, y);
                        draw.AddLine(previous, next, Glow(layer == 0 ? .55f + animation.Flash * .4f : .24f), unit * .09f);
                        previous = next;
                    }
                }
                // The line straightens as the fish is lifted, then leaves the quiet waterline behind.
                var tension = Math.Clamp((float)age / .55f, 0, 1);
                var lineStart = new Vector2(start.X + unit * .3f, start.Y + unit * .2f);
                var lineEnd = center + new Vector2(unit * .15f, -unit * 1.5f);
                var bend = Vector2.Lerp(new(center.X - unit * 2, center.Y), lineStart + (lineEnd - lineStart) * .55f, tension);
                draw.AddBezierCubic(lineStart, bend, lineEnd - new Vector2(unit * .3f, unit * .3f), lineEnd,
                    Paint(new(.94f, 1, .97f, .95f * settle)), unit * .11f);
                draw.AddCircleFilled(lineEnd, unit * .14f, Paint(new(1, .74f, .35f, .95f * settle)), 16);
                var splash = Math.Clamp((float)(age - .15) / 1.05f, 0, 1);
                if (splash is > 0 and < 1)
                {
                    var water = new Vector2(center.X, waterY);
                    var spread = unit * (.8f + splash * 2.5f);
                    var crest = unit * (intense ? 3.8f : 2.4f) * MathF.Sin(splash * MathF.PI);
                    draw.AddBezierCubic(water - new Vector2(spread, 0), water - new Vector2(spread * .8f, crest),
                        water + new Vector2(spread * .8f, -crest), water + new Vector2(spread, 0),
                        Glow((1 - splash) * .85f), unit * .13f);
                    draw.AddBezierCubic(water - new Vector2(spread * .65f, 0), water - new Vector2(spread * .5f, crest * .7f),
                        water + new Vector2(spread * .5f, -crest * .7f), water + new Vector2(spread * .65f, 0),
                        Paint(new(.9f, 1, 1, (1 - splash) * .6f)), unit * .07f);
                }
                for (var ring = 0; ring < 3; ring++)
                {
                    var progress = Math.Clamp((float)(age - .25 - ring * .16) / 1.3f, 0, 1);
                    if (progress is <= 0 or >= 1) continue;
                    var rippleCenter = new Vector2(center.X, waterY);
                    var r = unit * (.3f + progress * 3.1f);
                    var previous = rippleCenter + new Vector2(r, 0);
                    for (var segment = 1; segment <= 32; segment++)
                    {
                        var angle = segment * MathF.Tau / 32;
                        var next = rippleCenter + new Vector2(MathF.Cos(angle) * r, MathF.Sin(angle) * r * .2f);
                        draw.AddLine(previous, next, Glow((1 - progress) * .8f), unit * .09f);
                        previous = next;
                    }
                }
                break;
            default:
                draw.AddLine(start + new Vector2(unit, 1), new(end.X - unit, start.Y + 1), Glow(.7f), unit * .07f);
                draw.AddLine(new(start.X + unit * 1.2f, end.Y - 2), end - new Vector2(unit * 1.2f, 2), Glow(.22f));
                var diamond = new Vector2(end.X - unit * .55f, (start.Y + end.Y) / 2);
                draw.AddQuadFilled(diamond - new Vector2(unit * .15f, 0), diamond - new Vector2(0, unit * .35f),
                    diamond + new Vector2(unit * .15f, 0), diamond + new Vector2(0, unit * .35f), Glow(.65f));
                break;
        }
        // A single highlight sweeps across the ribbon; it does not loop during the hold.
        if (animation.Sweep is > 0 and < 1)
        {
            var x = start.X + (end.X - start.X + unit * 3) * animation.Sweep - unit * 3;
            draw.AddRectFilledMultiColor(new(x, start.Y), new(x + unit * 3, end.Y),
                Glow(0), Glow(.11f), Glow(.015f), Glow(0));
        }
        // Maximum 64 particles per banner. Everything is derived from age, so replay is identical.
        var count = legendary ? intense ? 64 : 28 : intense ? 32 : 14;
        for (var i = 0; i < count; i++)
        {
            var p = (float)(age - .12 - i % 5 * .035);
            if (p is < 0 or > 1.65f) continue;
            var angle = i * 2.399963f;
            var distance = unit * (1.4f + p * (1.8f + i % 7 * .65f));
            var position = fishing
                ? new Vector2(center.X, end.Y - unit * .6f) + new Vector2(MathF.Cos(angle) * p * unit * (2 + i % 5),
                    -MathF.Sin(p / 1.65f * MathF.PI) * unit * (1.6f + i % 4 * .7f))
                : center + new Vector2(MathF.Cos(angle) * distance * 1.55f + p * unit * 1.8f,
                    MathF.Sin(angle) * distance * .6f - p * unit * .22f);
            var opacity = MathF.Pow(1 - p / 1.65f, intense ? 1.4f : 2) * (intense ? .95f : .65f);
            var size = unit * (i % 4 == 0 ? intense ? .16f : .075f : intense ? .075f : .035f);
            draw.AddCircleFilled(position, size, Glow(opacity), 8);
            if (fishing)
                draw.AddLine(position, position + new Vector2(size, size * 3), Glow(opacity * .7f), unit * .06f);
            else if (i % 4 == 0)
            {
                draw.AddLine(position - new Vector2(size * 2.5f, 0), position + new Vector2(size * 2.5f, 0), Glow(opacity * .7f));
                draw.AddLine(position - new Vector2(0, size * 2.5f), position + new Vector2(0, size * 2.5f), Glow(opacity * .7f));
            }
        }
        draw.PopClipRect();
    }
}
