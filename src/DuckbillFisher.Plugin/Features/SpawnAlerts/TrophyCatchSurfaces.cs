using System.Numerics;
using Dalamud.Bindings.ImGui;
using DuckbillFisher.Core;

namespace DuckbillFisher.Plugin;

internal static class TrophyCatchSurfaces
{
    public static void DrawMist(Vector2 start, Vector2 end, Vector2 fish, Vector2 icon, float unit, bool legendary,
        double age, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * animation.Opacity });
        var width = end.X - start.X;
        // A cool frosted upper surface and deeper lower edge give the mist some depth.
        draw.AddRectFilledMultiColor(start, end, Paint(new(.8f, .94f, 1, .1f)),
            Paint(new(.8f, .94f, 1, .035f)), Paint(new(.01f, .04f, .09f, .16f)), Paint(new(.01f, .04f, .09f, .1f)));
        for (var i = 0; i < 3; i++)
        {
            var x = start.X + width * (.18f + i * .32f) + unit * MathF.Sin((float)age * .65f + i) * .25f;
            var y = i % 2 == 0 ? start.Y : end.Y;
            MistGlow(draw, new(x, y), new(width * .2f, unit * 1.6f), .035f * animation.Opacity);
        }
        // One separated inner rim replaces the two nearly coincident outlines.
        draw.AddRect(start + new Vector2(unit * .38f), end - new Vector2(unit * .38f),
            Paint(new(.8f, .94f, 1, legendary ? .38f : .26f)), unit * .28f, ImDrawFlags.None, unit * .045f);
        draw.AddLine(start + new Vector2(unit * .8f, unit * .14f), new(fish.X + unit * 2, start.Y + unit * .14f),
            Paint(new(.82f, .95f, 1, .7f)), unit * .06f);
        draw.AddLine(new(icon.X - unit * 2, start.Y + unit * .14f), new(end.X - unit * .8f, start.Y + unit * .14f),
            Paint(new(.82f, .95f, 1, .7f)), unit * .06f);

        var duration = legendary ? 4.6f : 3.2f;
        var strength = Math.Clamp((float)age / .2f, 0, 1) * Math.Clamp((duration - (float)age) / .9f, 0, 1);
        var alpha = ((legendary ? .14f : .09f) * (.35f + strength * .65f) + animation.Flash * .06f) * animation.Opacity;
        var size = legendary ? 1.2f : 1;
        MistGlow(draw, fish, new Vector2(unit * 3.4f, unit * 2.2f) * size, alpha);
        MistGlow(draw, icon, new Vector2(unit * 2.9f, unit * 2.5f) * size, alpha * .9f);

        // Reflections brighten the illustrations and fade inward, leaving the caption's contrast steady.
        var middle = (fish.X + icon.X) / 2;
        var leftEnd = Math.Min(middle, fish.X + unit * 2.1f);
        var rightStart = Math.Max(middle, icon.X - unit * 2.3f);
        var swells = legendary ? 3 : 2;
        for (var i = 0; i < swells; i++)
        {
            var p = (float)(age - .18 - i * .4);
            if (p is < 0 or > .95f) continue;
            var wash = MathF.Sin(p / .95f * MathF.PI) * (legendary ? .12f : .075f);
            draw.AddRectFilledMultiColor(start, new(leftEnd, end.Y), Paint(new(.55f, .84f, 1, wash)),
                Paint(new(.7f, .92f, 1, 0)), Paint(new(.7f, .92f, 1, 0)), Paint(new(.55f, .84f, 1, wash * .65f)));
            draw.AddRectFilledMultiColor(new(rightStart, start.Y), end, Paint(new(.55f, .84f, 1, 0)),
                Paint(new(.7f, .92f, 1, wash * .75f)), Paint(new(.7f, .92f, 1, wash)), Paint(new(.55f, .84f, 1, 0)));
        }
        if (legendary) DrawLegendaryHold(start, end, fish, icon, unit, age, animation.Opacity);
    }

    private static void DrawLegendaryHold(Vector2 start, Vector2 end, Vector2 fish, Vector2 icon, float unit,
        double age, float opacity)
    {
        var strength = Math.Clamp((float)(age - 1.6) / .6f, 0, 1) * opacity;
        if (strength <= 0) return;
        var draw = ImGui.GetWindowDrawList();
        // Steady endpoint glow and slow edge reflections keep a long hold alive around the reading area.
        var pulse = .75f + .25f * MathF.Sin((float)age * 1.4f);
        MistGlow(draw, fish, new Vector2(unit * 2.8f, unit * 2.1f), strength * pulse * .055f);
        MistGlow(draw, icon, new Vector2(unit * 2.6f, unit * 2.2f), strength * pulse * .05f);
        for (var edge = 0; edge < 2; edge++)
        {
            var phase = (float)((age - 1.6) / 4.2 + edge * .5) % 1;
            var y = edge == 0 ? start.Y + unit * .18f : end.Y - unit * .18f;
            for (var tail = 0; tail < 12; tail++)
            {
                var fraction = phase - tail * .012f;
                if (edge != 0) fraction = 1 - fraction;
                if (fraction is < 0 or > 1) continue;
                var x = start.X + unit * .65f + (end.X - start.X - unit * 1.3f) * fraction;
                var alpha = strength * MathF.Pow(1 - tail / 12f, 2) * .65f;
                draw.AddLine(new(x - unit * .18f, y), new(x + unit * .18f, y),
                    ImGui.GetColorU32(new Vector4(.76f, .94f, 1, alpha)), unit * .075f);
            }
        }
        for (var side = 0; side < 2; side++)
            for (var i = 0; i < 4; i++)
            {
                var phase = (float)age * 1.6f + i * 1.7f + side * 2.3f;
                var alpha = MathF.Pow(Math.Max(0, MathF.Sin(phase)), 8) * strength * .48f;
                var anchor = side == 0 ? fish : icon;
                var position = anchor + new Vector2((i % 2 == 0 ? -1 : 1) * unit * (1.4f + i * .15f),
                    (i < 2 ? -1 : 1) * unit * (1 + i * .12f));
                var color = ImGui.GetColorU32(new Vector4(.8f, .95f, 1, alpha));
                var size = unit * (.09f + alpha * .08f);
                draw.AddLine(position - new Vector2(size, 0), position + new Vector2(size, 0), color, unit * .025f);
                draw.AddLine(position - new Vector2(0, size * 1.5f), position + new Vector2(0, size * 1.5f), color, unit * .025f);
            }
    }

    public static void DrawAchievement(Vector2 start, Vector2 end, Vector2 icon, float unit, bool legendary,
        Vector4 accent, double age, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        uint Glow(float alpha) => ImGui.GetColorU32(accent with { W = alpha * animation.Opacity });
        var width = end.X - start.X;
        var height = end.Y - start.Y;
        // Warm satin, with the brightest area behind the fish item rather than the caption.
        draw.AddRectFilledMultiColor(start, end, Glow(.12f), Glow(.018f), Glow(.06f), Glow(.025f));
        for (var i = 0; i < 4; i++)
        {
            var size = unit * (2.9f - i * .45f);
            draw.AddRectFilled(icon - new Vector2(size), icon + new Vector2(size),
                Glow((legendary ? .025f : .018f) + animation.Flash * .025f), size * .5f);
        }
        draw.AddRect(start + new Vector2(unit * .4f), end - new Vector2(unit * .4f),
            Glow(legendary ? .48f : .26f), unit * .24f, ImDrawFlags.None, unit * .04f);

        var duration = legendary ? 3.8f : 2.6f;
        var strength = Math.Clamp((float)age / .2f, 0, 1) * Math.Clamp((duration - (float)age) / .9f, 0, 1);
        // Light travels along both long edges; the central reading area stays quiet.
        for (var side = 0; side < 2; side++)
        {
            var top = side == 0;
            var y = top ? start.Y + unit * .6f : end.Y - unit * .6f;
            for (var i = 0; i < 40; i++)
            {
                var fraction = i / 40f;
                var shimmer = MathF.Pow(MathF.Max(0, MathF.Sin(fraction * 8 - (float)age * 3 + side)), 6);
                var x = start.X + unit * .8f + (width - unit * 1.6f) * fraction;
                draw.AddLine(new(x, y), new(x + (width - unit * 1.6f) / 40, y),
                    Glow(strength * shimmer * (legendary ? .85f : .55f)), unit * .095f);
            }
            var count = legendary ? 48 : 20;
            for (var i = 0; i < count; i++)
            {
                var fraction = (i * 37 % 101) / 100f;
                var surge = i % (legendary ? 3 : 2);
                var p = (float)(age - .18 - fraction * .35 - surge * .4);
                var life = legendary ? 1.9f : 1.4f;
                if (p < 0 || p > life) continue;
                var position = new Vector2(start.X + unit * .8f + (width - unit * 1.6f) * fraction
                        + unit * p * (side == 0 ? .5f : -.5f),
                    y + unit * (top ? .16f : -.16f) * MathF.Sin(p / life * MathF.PI));
                var alpha = MathF.Sin(p / life * MathF.PI) * (legendary ? .9f : .7f);
                var size = unit * (i % 5 == 0 ? .065f : .035f);
                draw.AddCircleFilled(position, size, Glow(alpha), 8);
                if (i % 5 == 0)
                {
                    draw.AddLine(position - new Vector2(size * 3, 0), position + new Vector2(size * 3, 0), Glow(alpha * .7f));
                    draw.AddLine(position - new Vector2(0, size * 3), position + new Vector2(0, size * 3), Glow(alpha * .7f));
                }
            }
        }
        // One short reflection across the satin; layered swells make a legendary entrance last longer.
        var swells = legendary ? 3 : 1;
        for (var i = 0; i < swells; i++)
        {
            var p = (float)(age - .12 - i * .36);
            if (p is < 0 or > .85f) continue;
            var alpha = MathF.Sin(p / .85f * MathF.PI) * (legendary ? .18f : .12f);
            draw.AddRectFilledMultiColor(new(icon.X, start.Y + height * .25f), new(end.X, end.Y - height * .25f),
                Glow(alpha), Glow(0), Glow(0), Glow(alpha));
        }
        if (animation.Sweep is > 0 and < 1)
        {
            var band = unit * 4;
            var x = start.X + (width + band) * animation.Sweep - band;
            draw.AddRectFilledMultiColor(new(x, start.Y), new(x + band, end.Y),
                Glow(0), Glow(.16f), Glow(.015f), Glow(0));
        }
    }

    private static void MistGlow(ImDrawListPtr draw, Vector2 center, Vector2 radius, float opacity)
    {
        // A single shared mesh interpolates alpha continuously instead of stacking translucent discs.
        const int rings = 6, segments = 40;
        draw.PrimReserve(segments * 3 + (rings - 1) * segments * 6, 1 + rings * segments);
        var first = draw.VtxCurrentIdx;
        var uv = ImGui.GetFontTexUvWhitePixel();
        void Triangle(int a, int b, int c)
        {
            draw.PrimWriteIdx((ushort)(first + a));
            draw.PrimWriteIdx((ushort)(first + b));
            draw.PrimWriteIdx((ushort)(first + c));
        }
        for (var i = 0; i < segments; i++) Triangle(0, 1 + i, 1 + (i + 1) % segments);
        for (var ring = 1; ring < rings; ring++)
        {
            var inner = 1 + (ring - 1) * segments;
            var outer = 1 + ring * segments;
            for (var i = 0; i < segments; i++)
            {
                var next = (i + 1) % segments;
                Triangle(inner + i, outer + i, outer + next);
                Triangle(inner + i, outer + next, inner + next);
            }
        }
        draw.PrimWriteVtx(center, uv, ImGui.GetColorU32(new Vector4(.6f, .88f, 1, opacity)));
        for (var ring = 1; ring <= rings; ring++)
        {
            var fraction = ring / (float)rings;
            var color = ImGui.GetColorU32(new Vector4(.6f, .88f, 1, opacity * (1 - fraction) * (1 - fraction)));
            for (var i = 0; i < segments; i++)
            {
                var angle = i * MathF.Tau / segments;
                draw.PrimWriteVtx(center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius * fraction, uv, color);
            }
        }
    }
}
