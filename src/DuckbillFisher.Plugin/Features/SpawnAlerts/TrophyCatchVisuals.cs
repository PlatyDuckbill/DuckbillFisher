using System.Numerics;
using Dalamud.Bindings.ImGui;
using DuckbillFisher.Core;

namespace DuckbillFisher.Plugin;

/// <summary>Deterministic, local decoration and an original vector fish. No retained particles or game access.</summary>
internal static class TrophyCatchVisuals
{
    // One joined silhouette: body/fin triangles share edges instead of layering translucent shapes.
    private static readonly Vector2[] FishVertices =
    [
        new(-.53f, -.07f), new(-.48f, -.135f), new(-.38f, -.205f), new(-.24f, -.255f),
        new(-.16f, -.265f), new(.08f, -.46f), new(.30f, -.25f), new(.43f, -.205f),
        new(.54f, -.135f), new(.62f, -.06f), new(.65f, 0), new(.62f, .06f),
        new(.54f, .135f), new(.43f, .205f), new(.30f, .25f), new(.12f, .4f),
        new(-.08f, .275f), new(-.24f, .255f), new(-.38f, .205f), new(-.48f, .135f),
        new(-.53f, .07f), new(.05f, 0), new(-.95f, -.32f), new(-.95f, .32f), new(-.81f, 0),
    ];
    private static readonly int[] FishBoundary =
        [22, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 23, 24];

    public static bool IsIntense(TrophyCatchStyle style) => style is TrophyCatchStyle.AchievementIntense or TrophyCatchStyle.FishingIntense;
    public static bool IsFishing(TrophyCatchStyle style) => style is TrophyCatchStyle.Fishing or TrophyCatchStyle.FishingIntense;
    public const double CatchImpactSeconds = .6;
    public static TrophyCatchAnimation Animation(TrophyCatchStyle style, double age)
    {
        var animation = TrophyCatchAnimation.At(age);
        return IsFishing(style) ? animation with
        {
            // Show both sides together; reserve the motion for the line and the struggling fish.
            Reveal = 1,
            Flash = Math.Clamp(1 - MathF.Abs((float)(age - CatchImpactSeconds)) / .2f, 0, 1),
            Sweep = 1,
        } : animation;
    }
    public static Vector4 Accent(TrophyCatchStyle style, bool legendary, TrophyBannerDesign design = TrophyBannerDesign.Current)
    {
        if (!IsFishing(style)) return legendary ? new(1, .78f, .32f, 1) : new(.65f, .81f, .89f, 1);
        var color = design switch
        {
            TrophyBannerDesign.Lagoon => new Vector4(.32f, .88f, 1, 1),
            TrophyBannerDesign.Mist => new Vector4(.76f, .9f, 1, 1),
            TrophyBannerDesign.Abyss => new Vector4(.32f, .61f, 1, 1),
            TrophyBannerDesign.Storm => new Vector4(.4f, .8f, 1, 1),
            TrophyBannerDesign.Trophy => new Vector4(.78f, .91f, 1, 1),
            _ => new Vector4(.62f, .87f, 1, 1),
        };
        return legendary ? design == TrophyBannerDesign.Current ? new(.8f, .95f, 1, 1)
            : Vector4.Lerp(color, Vector4.One, .45f) : color;
    }

    public static void Draw(Vector2 start, Vector2 end, Vector2 center, float unit, TrophyCatchNotice notice,
        double age, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        var legendary = notice.Grade == FishGrade.Legendary;
        var intense = IsIntense(notice.Style);
        var fishing = IsFishing(notice.Style);
        var accent = Accent(notice.Style, legendary, notice.Design);
        var strength = fishing || legendary ? 1f : .72f;
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * animation.Opacity });
        uint Glow(float alpha) => Paint(accent with { W = alpha * strength });
        var radius = unit * (fishing ? notice.Design switch
        { TrophyBannerDesign.Lagoon => .85f, TrophyBannerDesign.Mist => .6f, TrophyBannerDesign.Abyss => .12f, _ => .32f } : .32f);
        draw.AddRectFilled(start + new Vector2(0, unit * .2f), end + new Vector2(0, unit * .2f),
            Paint(new(0, 0, 0, .3f)), radius);
        draw.AddRectFilled(start, end, Paint(fishing
            ? TrophyCatchPreviewDesigns.Background(notice.Design, legendary)
            : new(.035f, .035f, .04f, .95f)), radius);
        draw.AddRectFilledMultiColor(start + Vector2.One, end - Vector2.One,
            Glow(fishing && legendary ? .25f : .12f), Glow(.025f), Paint(new(.025f, .035f, .06f, .12f)), Glow(.025f));
        draw.AddRect(start, end, Glow((fishing && legendary ? .9f : intense ? .64f : .42f) + animation.Flash * .2f),
            radius, ImDrawFlags.None, unit * (fishing ? legendary ? .17f : .12f : legendary ? .12f : intense ? .075f : .055f));
        if (legendary || fishing)
        {
            var inset = new Vector2(unit * .22f);
            draw.AddRect(start + inset, end - inset, Glow(.6f), radius * .65f, ImDrawFlags.None, unit * .045f);
            draw.AddLine(start + new Vector2(unit * .8f, unit * .12f), new(end.X - unit * .8f, start.Y + unit * .12f),
                Glow(.9f), unit * .1f);
        }
        draw.PushClipRect(start + Vector2.One, end - Vector2.One, true);
        if (fishing)
            TrophyCatchPreviewDesigns.Draw(start, end, unit, notice.Design, accent, age, animation.Opacity);
        if (fishing)
            DrawBannerWater(start, end, unit, legendary, intense, age, animation);
        if (fishing && legendary)
            DrawRoyalFrame(start, end, unit, accent, animation);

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
        double age, TrophyCatchAnimation animation, Vector2 splashMin, Vector2 splashMax)
    {
        var draw = ImGui.GetWindowDrawList();
        var intense = IsIntense(notice.Style);
        var legendary = notice.Grade == FishGrade.Legendary;
        var focus = 1 - Math.Clamp((float)(age - 1) / .45f, 0, 1) * .2f;
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * animation.Opacity });
        var pose = FishAt(center, iconSize, legendary, intense, age);

        DrawWaterSplash(center, iconSize, unit, legendary, intense, notice.Splash, age, animation, splashMin, splashMax);

        // The line ends at the fish's mouth and visibly lifts with it.
        var lineEnd = legendary ? 1.6f : 1.3f;
        if (age < lineEnd)
        {
            var mouth = pose.Point(.65f, 0);
            var lineStart = new Vector2(center.X + iconSize * .25f, center.Y - iconSize * .62f);
            var slack = unit * ((1 - pose.Lift) * .7f + pose.Sway * .07f);
            var bend = Vector2.Lerp(lineStart, mouth, .35f) - new Vector2(slack, 0);
            var alpha = Math.Clamp((lineEnd - (float)age) / .3f, 0, 1);
            draw.AddBezierCubic(lineStart, bend, Vector2.Lerp(lineStart, mouth, .75f) - new Vector2(slack * .5f, 0), mouth,
                Paint(new(.86f, .94f, 1, alpha * .8f)), unit * .075f);
        }

        Span<Vector2> vertices = stackalloc Vector2[FishVertices.Length];
        for (var i = 0; i < vertices.Length; i++) vertices[i] = pose.Point(FishVertices[i].X, FishVertices[i].Y);
        DrawFishBody(draw, vertices, Paint(new(.9f * focus, .96f * focus, focus, 1)));
        draw.AddCircleFilled(pose.Point(.43f, -.07f), pose.Size * .045f, Paint(new(.035f, .12f, .27f, 1)), 12);
    }

    private readonly record struct FishPose(Vector2 Center, float Size, float Angle, float Lift, float Sway,
        float Struggle, double Age)
    {
        public Vector2 Point(float x, float y)
        {
            y += Math.Max(0, -.53f - x) * MathF.Sin((float)Age * 29) * Struggle * .4f;
            var sine = MathF.Sin(Angle);
            var cosine = MathF.Cos(Angle);
            return Center + new Vector2((x + .15f) * cosine - y * sine, (x + .15f) * sine + y * cosine) * Size;
        }
    }

    private static FishPose FishAt(Vector2 center, float iconSize, bool legendary, bool intense, double age)
    {
        var progress = Math.Clamp((float)(age - .06) / .54f, 0, 1);
        var lift = progress * progress * (3 - 2 * progress);
        var struggle = Math.Clamp(1 - (float)age / (legendary ? 1.65f : 1.3f), 0, 1);
        var sway = MathF.Sin((float)age * (legendary ? 23 : 20)) * struggle;
        return new(center + new Vector2(sway * iconSize * .025f,
                (1 - lift) * iconSize * .8f - MathF.Sin(progress * MathF.PI) * iconSize * .12f + sway * iconSize * .025f),
            iconSize / 1.8f * (.85f + .15f * lift) * (intense ? 1.12f : 1),
            -.5f * (1 - progress) + sway * (intense ? .14f : .09f), lift, sway, struggle, age);
    }

    private static void DrawWaterSplash(Vector2 center, float iconSize, float unit, bool legendary, bool intense,
        TrophySplashDetail detail, double age, TrophyCatchAnimation animation, Vector2 min, Vector2 max)
    {
        var draw = ImGui.GetWindowDrawList();
        // Keep the larger splash in the fishing illustration, away from the name and the item icon.
        draw.PushClipRect(min, max, true);
        var count = legendary ? intense ? 256 : 160 : intense ? 56 : 32;
        count = detail switch
        {
            TrophySplashDetail.Drops => count * 3 / 4,
            TrophySplashDetail.Spray => Math.Min(384, count * 3 / 2),
            TrophySplashDetail.Mixed => Math.Min(320, count * 5 / 4),
            _ => count,
        };
        var gravity = unit * (legendary ? 11.5f : 9);
        for (var i = 0; i < count; i++)
        {
            // A large opening spray, a following sheet of drops, and a third surge for legendary catches.
            var surge = i < count * .6f ? 0 : legendary && i >= count * .85f ? 2 : 1;
            var delay = legendary ? surge * .32f : surge * .2f;
            var emitter = i % 4;
            var bornAt = .1 + delay + i % 7 * .025 + (emitter == 0 ? 0 : .18);
            var p = (float)(age - bornAt);
            var lifetime = legendary ? 1.25f : .95f;
            if (p < 0 || p > lifetime) continue;
            var spread = (i * 37 % 101) / 100f;
            var height = (i * 61 % 97) / 96f;
            // The direction seed is independent of emitter=i%4, so each source can throw water to both sides.
            var direction = i * 53 % 101 < 50 ? -1 : 1;
            // Sample the fish at emission time, so shed water follows its ascent and tail instead of a fixed fountain.
            var pose = FishAt(center, iconSize, legendary, intense, bornAt);
            var origin = emitter switch
            {
                0 => center + new Vector2((spread - .5f) * iconSize * .95f, iconSize * (.32f + height * .12f)),
                1 => pose.Point(-.35f + spread * .75f, .22f),
                2 => pose.Point(-.82f, direction * .2f),
                _ => pose.Point(-.2f + spread * .65f, -.22f),
            };
            var power = emitter == 0 ? 1 : emitter == 2 ? 1.05f : .85f;
            var carry = emitter == 0 ? Vector2.Zero
                : (pose.Center - FishAt(center, iconSize, legendary, intense, bornAt - .025).Center) * 6;
            var velocity = carry + new Vector2(direction * unit * (1.2f + spread * (legendary ? 5.4f : 4)) * power,
                -unit * ((legendary ? 7.2f : 4.8f) + height * (legendary ? 4.5f : 3.2f)) * power);
            if (detail == TrophySplashDetail.Spray) velocity *= 1.15f;
            var position = origin + velocity * p + new Vector2(0, gravity * p * p);
            var falling = Vector2.Normalize(velocity + new Vector2(0, gravity * 2 * p));
            var large = detail == TrophySplashDetail.Drops || detail != TrophySplashDetail.Spray && i % 5 == 0;
            var thickness = unit * (large ? intense ? .15f : .11f : intense ? .065f : .045f) * (legendary ? 1.25f : 1);
            var trail = unit * (large ? .3f + spread * .24f : .1f + spread * .12f);
            if (detail == TrophySplashDetail.Drops) { thickness *= 1.6f; trail *= .8f; }
            if (detail == TrophySplashDetail.Spray) { thickness *= .72f; trail *= .45f; }
            var opacity = Math.Clamp(p / .045f, 0, 1) * MathF.Pow(1 - p / lifetime, .75f) * animation.Opacity;
            var color = detail == TrophySplashDetail.Spray
                ? ImGui.GetColorU32(new Vector4(.72f + height * .18f, .9f + height * .08f, 1, opacity * .95f))
                : ImGui.GetColorU32(new Vector4(large ? .86f : .48f + height * .25f,
                    large ? .97f : .78f + height * .15f, 1, opacity * (large ? .95f : .8f)));
            if (detail == TrophySplashDetail.Streams && i % 5 == 0 || detail == TrophySplashDetail.Mixed && i % 7 == 0)
            {
                var previousAt = Math.Max(0, p - .12f - spread * .08f);
                var previous = origin + velocity * previousAt + new Vector2(0, gravity * previousAt * previousAt);
                var duration = p - previousAt;
                var tangent = velocity + new Vector2(0, gravity * 2 * previousAt);
                var endTangent = velocity + new Vector2(0, gravity * 2 * p);
                draw.AddBezierCubic(previous, previous + tangent * duration / 3,
                    position - endTangent * duration / 3, position, color, thickness);
            }
            else if (large || detail == TrophySplashDetail.Mixed && i % 3 == 0)
                DrawDroplet(draw, position, falling, Math.Max(thickness * .8f, unit * .045f), trail, color);
            else
                draw.AddLine(position - falling * trail, position, color, thickness);
        }
        draw.PopClipRect();
    }

    private static void DrawDroplet(ImDrawListPtr draw, Vector2 position, Vector2 direction, float radius, float trail, uint color)
    {
        var normal = new Vector2(-direction.Y, direction.X);
        // One convex teardrop, with a rounded head and tapered trail rather than a rectangular spark.
        draw.PathLineTo(position + direction * radius);
        draw.PathLineTo(position + direction * radius * .6f + normal * radius * .8f);
        draw.PathLineTo(position + normal * radius);
        draw.PathLineTo(position - direction * Math.Max(trail, radius * 1.6f));
        draw.PathLineTo(position - normal * radius);
        draw.PathLineTo(position + direction * radius * .6f - normal * radius * .8f);
        draw.PathFillConvex(color);
    }

    private static void DrawBannerWater(Vector2 start, Vector2 end, float unit, bool legendary, bool intense,
        double age, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        var duration = legendary ? 3.4f : 2.4f;
        var strength = Math.Clamp((float)age / .25f, 0, 1) * Math.Clamp((duration - (float)age) / .8f, 0, 1) * animation.Opacity;
        if (strength <= 0) return;
        // Broad, faint water light links the illustration and reward across the surface, behind all text.
        for (var i = 0; i < 3; i++)
        {
            var phase = (float)age * 1.7f + i * 2.1f;
            var y = start.Y + (end.Y - start.Y) * (.2f + i * .29f);
            var width = end.X - start.X;
            var a = new Vector2(start.X, y + MathF.Sin(phase) * unit * .25f);
            var b = new Vector2(start.X + width * .32f, y + MathF.Sin(phase + 1.4f) * unit * .8f);
            var c = new Vector2(start.X + width * .7f, y + MathF.Sin(phase + 3.2f) * unit * .7f);
            var d = new Vector2(end.X, y + MathF.Sin(phase + 4.6f) * unit * .25f);
            draw.AddBezierCubic(a, b, c, d, ImGui.GetColorU32(new Vector4(.2f, .65f, 1,
                strength * (legendary ? .065f : .035f))), unit * (intense ? .7f : .45f));
            draw.AddBezierCubic(a, b, c, d, ImGui.GetColorU32(new Vector4(.5f, .85f, 1,
                strength * (legendary ? .12f : .07f))), unit * .045f);
        }
        for (var edge = 0; edge < 2; edge++)
        {
            var top = edge == 0;
            var margin = unit * .72f;
            draw.PushClipRect(new(start.X, top ? start.Y : end.Y - margin),
                new(end.X, top ? start.Y + margin : end.Y), true);
            Vector2 Wave(float fraction)
            {
                var drift = (float)age * (top ? -3.5f : 3);
                var ripple = MathF.Sin(fraction * 18 + drift) * .11f + MathF.Sin(fraction * 31 - drift * .6f) * .045f;
                return new(start.X + unit * .55f + (end.X - start.X - unit * 1.1f) * fraction,
                    (top ? start.Y + unit * .4f : end.Y - unit * .4f) + unit * ripple);
            }
            for (var i = 0; i < 48; i++)
            {
                var fraction = i / 48f;
                var glint = .45f + .55f * MathF.Pow(MathF.Sin(fraction * 9 - (float)age * 2.5f), 2);
                var color = ImGui.GetColorU32(new Vector4(.48f, .84f, 1, strength * glint * (legendary ? .7f : .48f)));
                draw.AddLine(Wave(fraction), Wave((i + 1) / 48f), color, unit * (intense ? .085f : .055f));
            }
            var count = legendary ? intense ? 40 : 26 : intense ? 14 : 9;
            for (var i = 0; i < count; i++)
            {
                var fraction = (i * 37 % 101) / 100f;
                var bornAt = .18 + fraction * .55 + i % (legendary ? 4 : 2) * .18;
                var p = (float)(age - bornAt);
                if (p is < 0 or > .7f) continue;
                var position = Wave(fraction) + new Vector2(unit * p * (i % 2 == 0 ? .65f : -.45f),
                    unit * (top ? p * .65f + p * p : -p * 1.7f + p * p * 1.8f));
                var opacity = strength * MathF.Sin(p / .7f * MathF.PI) * (legendary ? .85f : .65f);
                var color = ImGui.GetColorU32(new Vector4(.75f, .94f, 1, opacity));
                draw.AddLine(position - new Vector2(unit * .05f, unit * .13f), position, color, unit * (intense ? .085f : .055f));
            }
            draw.PopClipRect();
        }
    }

    private static void DrawFishBody(ImDrawListPtr draw, ReadOnlySpan<Vector2> vertices, uint color)
    {
        // Shared vertices avoid alpha accumulation and AA seams between body, fins and tail.
        draw.PrimReserve(72 + FishBoundary.Length * 6, vertices.Length + FishBoundary.Length);
        var first = draw.VtxCurrentIdx;
        var uv = ImGui.GetFontTexUvWhitePixel();
        void Triangle(int a, int b, int c)
        {
            draw.PrimWriteIdx((ushort)(first + a));
            draw.PrimWriteIdx((ushort)(first + b));
            draw.PrimWriteIdx((ushort)(first + c));
        }
        for (var i = 0; i < 20; i++) Triangle(21, i, i + 1);
        Triangle(21, 20, 0);
        Triangle(22, 0, 24); Triangle(0, 20, 24); Triangle(20, 23, 24);
        for (var i = 0; i < FishBoundary.Length; i++)
        {
            var next = (i + 1) % FishBoundary.Length;
            Triangle(FishBoundary[i], vertices.Length + i, vertices.Length + next);
            Triangle(FishBoundary[i], vertices.Length + next, FishBoundary[next]);
        }
        foreach (var vertex in vertices) draw.PrimWriteVtx(vertex, uv, color);
        for (var i = 0; i < FishBoundary.Length; i++)
        {
            var previous = vertices[FishBoundary[(i + FishBoundary.Length - 1) % FishBoundary.Length]];
            var current = vertices[FishBoundary[i]];
            var next = vertices[FishBoundary[(i + 1) % FishBoundary.Length]];
            var before = Vector2.Normalize(current - previous);
            var after = Vector2.Normalize(next - current);
            var normal = (new Vector2(before.Y, -before.X) + new Vector2(after.Y, -after.X)) * .5f;
            var offset = normal * Math.Min(2, .75f / Math.Max(.25f, normal.LengthSquared()));
            draw.PrimWriteVtx(current + offset, uv, color & 0x00FFFFFFu);
        }
    }

    private static void DrawRoyalFrame(Vector2 start, Vector2 end, float unit, Vector4 accent,
        TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        uint Glow(float alpha) => ImGui.GetColorU32(accent with { W = alpha * animation.Opacity });
        // The corner ornaments remain after the entrance, preserving the grade difference for all six seconds.
        for (var i = 0; i < 4; i++)
        {
            var right = i % 2 != 0;
            var bottom = i >= 2;
            var corner = new Vector2(right ? end.X : start.X, bottom ? end.Y : start.Y);
            var direction = new Vector2(right ? -1 : 1, bottom ? -1 : 1);
            var inset = corner + direction * unit * .36f;
            draw.AddLine(inset, inset + new Vector2(direction.X * unit * 1.45f, 0), Glow(.95f), unit * .1f);
            draw.AddLine(inset, inset + new Vector2(0, direction.Y * unit * .65f), Glow(.95f), unit * .1f);
            var jewel = corner + new Vector2(direction.X * unit * 2, direction.Y * unit * .36f);
            draw.AddQuadFilled(jewel - new Vector2(unit * .14f, 0), jewel - new Vector2(0, unit * .2f),
                jewel + new Vector2(unit * .14f, 0), jewel + new Vector2(0, unit * .2f), Glow(.85f));
        }
    }

    public static void DrawCrown(Vector2 center, float unit, Vector4 accent, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * animation.Opacity });
        draw.AddCircleFilled(center, unit * .55f, Paint(new(.025f, .055f, .11f, .98f)), 24);
        draw.AddCircle(center, unit * .55f, Paint(accent), 24, unit * .065f);
        Vector2 Point(float x, float y) => center + new Vector2(x, y) * unit;
        var color = Paint(accent);
        draw.AddTriangleFilled(Point(-.36f, -.19f), Point(-.29f, .16f), Point(-.05f, .16f), color);
        draw.AddTriangleFilled(Point(0, -.32f), Point(-.23f, .16f), Point(.23f, .16f), color);
        draw.AddTriangleFilled(Point(.36f, -.19f), Point(.05f, .16f), Point(.29f, .16f), color);
        draw.AddRectFilled(Point(-.29f, .12f), Point(.29f, .26f), color, unit * .035f);
    }
}
