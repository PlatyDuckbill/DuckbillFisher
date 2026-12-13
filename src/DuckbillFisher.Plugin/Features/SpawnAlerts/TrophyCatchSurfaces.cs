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
        draw.AddRectFilledMultiColor(start, end, Paint(new(.8f, .94f, 1, .09f)),
            Paint(new(.8f, .94f, 1, .025f)), Paint(new(.8f, .94f, 1, .09f)), Paint(new(.8f, .94f, 1, .025f)));
        for (var i = 0; i < 5; i++)
        {
            var x = start.X + width * (i + .5f) / 5 + unit * MathF.Sin((float)age * .8f + i) * .3f;
            var y = i % 2 == 0 ? start.Y : end.Y;
            draw.AddCircleFilled(new(x, y), unit * (1.8f + i % 3 * .5f), Paint(new(.78f, .92f, 1, .028f)), 48);
        }
        draw.AddRect(start + new Vector2(unit * .18f), end - new Vector2(unit * .18f),
            Paint(new(.8f, .94f, 1, .42f)), unit * .45f);

        // Soft water light behind both pieces of artwork gives the item the same weight as the rising fish.
        // Nested low-alpha discs make a diffuse glow, with no ring or capture marker.
        var duration = legendary ? 4.6f : 3.2f;
        var strength = Math.Clamp((float)age / .2f, 0, 1) * Math.Clamp((duration - (float)age) / .9f, 0, 1);
        for (var side = 0; side < 2; side++)
        {
            var center = side == 0 ? fish : icon;
            for (var i = 0; i < 8; i++)
            {
                var radius = unit * (3.3f - i * .3f) * (legendary ? 1.2f : 1);
                var alpha = (legendary ? .011f : .007f) * (.35f + strength * .65f) + animation.Flash * .008f;
                draw.AddCircleFilled(center, radius, Paint(new(.6f, .88f, 1, alpha)), 48);
            }
        }
        // Broad, short washes of reflected water light celebrate the catch without a sweeping stripe.
        var swells = legendary ? 3 : 2;
        for (var i = 0; i < swells; i++)
        {
            var p = (float)(age - .18 - i * .4);
            if (p is < 0 or > .95f) continue;
            var alpha = MathF.Sin(p / .95f * MathF.PI) * (legendary ? .12f : .075f);
            draw.AddRectFilledMultiColor(start, end, Paint(new(.55f, .84f, 1, alpha)),
                Paint(new(.7f, .92f, 1, alpha * .15f)), Paint(new(.7f, .92f, 1, alpha)),
                Paint(new(.55f, .84f, 1, alpha * .15f)));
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
}
