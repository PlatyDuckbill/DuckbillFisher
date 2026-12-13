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

    public static bool IsFishing(TrophyCatchStyle style) => style is TrophyCatchStyle.Fishing or TrophyCatchStyle.FishingIntense;
    public const double CatchImpactSeconds = .6;
    public static TrophyCatchAnimation Animation(TrophyCatchStyle style, double age, int durationSeconds)
    {
        var animation = TrophyCatchAnimation.At(age, durationSeconds);
        return IsFishing(style) ? animation with
        {
            // Show both sides together; reserve the motion for the line and the struggling fish.
            Reveal = 1,
            Flash = Math.Clamp(1 - MathF.Abs((float)(age - CatchImpactSeconds)) / .2f, 0, 1),
            Sweep = 1,
        } : animation;
    }
    public static Vector4 Accent(TrophyCatchStyle style, bool legendary) => IsFishing(style)
        ? legendary ? Vector4.Lerp(new(.76f, .9f, 1, 1), Vector4.One, .45f) : new(.76f, .9f, 1, 1)
        : legendary ? new(1, .88f, .55f, 1) : new(1, .78f, .4f, 1);

    public static void Draw(Vector2 start, Vector2 end, Vector2 fishCenter, Vector2 iconCenter, float unit, TrophyCatchNotice notice,
        double age, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        var legendary = notice.Grade == FishGrade.Legendary;
        var fishing = IsFishing(notice.Style);
        var accent = Accent(notice.Style, legendary);
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * animation.Opacity });
        uint Glow(float alpha) => Paint(accent with { W = alpha });
        var radius = unit * .6f;
        draw.AddRectFilled(start + new Vector2(0, unit * .2f), end + new Vector2(0, unit * .2f),
            Paint(new(0, 0, 0, .3f)), radius);
        draw.AddRectFilled(start, end, Paint(fishing ? new(.12f, .18f, .24f, .96f)
            : new(.12f, .085f, .045f, .97f)), radius);
        draw.AddRectFilledMultiColor(start + Vector2.One, end - Vector2.One,
            Glow(legendary ? .25f : .12f), Glow(.025f), Paint(new(.025f, .035f, .06f, .12f)), Glow(.025f));
        draw.AddRect(start, end, Glow((legendary ? .9f : .64f) + animation.Flash * .2f),
            radius, ImDrawFlags.None, unit * (legendary ? .17f : .12f));
        if (!fishing)
        {
            var inset = new Vector2(unit * .22f);
            draw.AddRect(start + inset, end - inset, Glow(.6f), radius * .65f, ImDrawFlags.None, unit * .045f);
            draw.AddLine(start + new Vector2(unit * .8f, unit * .12f), new(end.X - unit * .8f, start.Y + unit * .12f),
                Glow(.9f), unit * .1f);
        }
        draw.PushClipRect(start + Vector2.One, end - Vector2.One, true);
        if (fishing)
        {
            TrophyCatchSurfaces.DrawMist(start, end, fishCenter, iconCenter, unit, legendary, age, animation);
            DrawBannerWater(start, end, unit, legendary, age, animation);
        }
        else
            TrophyCatchSurfaces.DrawAchievement(start, end, iconCenter, unit, legendary, accent, age, animation);
        if (legendary) DrawRoyalFrame(start, end, unit, accent, animation);
        draw.PopClipRect();
    }

    public static void DrawFishingIcon(Vector2 center, float iconSize, float unit, TrophyCatchNotice notice,
        double age, TrophyCatchAnimation animation, Vector2 splashMin, Vector2 splashMax)
    {
        var draw = ImGui.GetWindowDrawList();
        var legendary = notice.Grade == FishGrade.Legendary;
        var focus = 1 - Math.Clamp((float)(age - 1) / .45f, 0, 1) * .2f;
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * animation.Opacity });
        var pose = FishAt(center, iconSize, legendary, age);

        DrawWaterSplash(center, iconSize, unit, legendary, age, animation, splashMin, splashMax);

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
        DrawFishBody(draw, vertices, focus, animation.Opacity);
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

    private static FishPose FishAt(Vector2 center, float iconSize, bool legendary, double age)
    {
        var progress = Math.Clamp((float)(age - .06) / .54f, 0, 1);
        var lift = progress * progress * (3 - 2 * progress);
        var struggle = Math.Clamp(1 - (float)age / (legendary ? 1.65f : 1.3f), 0, 1);
        var sway = MathF.Sin((float)age * (legendary ? 23 : 20)) * struggle;
        return new(center + new Vector2(sway * iconSize * .025f,
                (1 - lift) * iconSize * .8f - MathF.Sin(progress * MathF.PI) * iconSize * .12f + sway * iconSize * .025f),
            iconSize / 1.8f * (.85f + .15f * lift) * 1.12f,
            -.5f * (1 - progress) + sway * .14f, lift, sway, struggle, age);
    }

    private static void DrawWaterSplash(Vector2 center, float iconSize, float unit, bool legendary,
        double age, TrophyCatchAnimation animation, Vector2 min, Vector2 max)
    {
        var draw = ImGui.GetWindowDrawList();
        // Keep the larger splash in the fishing illustration, away from the name and the item icon.
        draw.PushClipRect(min, max, true);
        if (legendary) DrawLegendaryImpact(draw, center, iconSize, unit, age, animation);
        var count = legendary ? 384 : 84;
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
            var pose = FishAt(center, iconSize, legendary, bornAt);
            var origin = emitter switch
            {
                0 => center + new Vector2((spread - .5f) * iconSize * .95f, iconSize * (.32f + height * .12f)),
                1 => pose.Point(-.35f + spread * .75f, .22f),
                2 => pose.Point(-.82f, direction * .2f),
                _ => pose.Point(-.2f + spread * .65f, -.22f),
            };
            var power = emitter == 0 ? 1 : emitter == 2 ? 1.05f : .85f;
            var carry = emitter == 0 ? Vector2.Zero
                : (pose.Center - FishAt(center, iconSize, legendary, bornAt - .025).Center) * 6;
            var velocity = carry + new Vector2(direction * unit * (1.2f + spread * (legendary ? 5.4f : 4)) * power,
                -unit * ((legendary ? 7.2f : 4.8f) + height * (legendary ? 4.5f : 3.2f)) * power);
            velocity *= 1.15f;
            var position = origin + velocity * p + new Vector2(0, gravity * p * p);
            var falling = Vector2.Normalize(velocity + new Vector2(0, gravity * 2 * p));
            var thickness = unit * .065f * (legendary ? 1.25f : 1) * .72f * (.82f + height * .34f);
            var trail = unit * (.1f + spread * .12f) * .45f;
            var distance = Math.Min(Math.Min(position.X - min.X, max.X - position.X),
                Math.Min(position.Y - min.Y, max.Y - position.Y));
            var edgeFade = Math.Clamp(distance / (unit * .4f), 0, 1);
            if (edgeFade <= 0) continue;
            var opacity = Math.Clamp(p / .045f, 0, 1) * MathF.Pow(1 - p / lifetime, .75f) * animation.Opacity * edgeFade;
            var color = ImGui.GetColorU32(new Vector4(.72f + height * .18f, .9f + height * .08f, 1, opacity * .95f));
            if (i % 7 == 0) draw.AddCircleFilled(position, thickness * .85f, color, 8);
            else draw.AddLine(position - falling * trail, position, color, thickness);
        }
        draw.PopClipRect();
    }

    private static void DrawLegendaryImpact(ImDrawListPtr draw, Vector2 center, float iconSize, float unit,
        double age, TrophyCatchAnimation animation)
    {
        var impactAge = (float)(age - CatchImpactSeconds);
        if (impactAge is < 0 or > 1.65f) return;
        var origin = center + new Vector2(0, iconSize * .29f);
        // Two spreading water rings belong to one catch impact; their timing does not stretch with the hold.
        for (var ring = 0; ring < 2; ring++)
        {
            var progress = (impactAge - ring * .22f) / 1.4f;
            if (progress is < 0 or > 1) continue;
            var opacity = Math.Clamp(progress / .08f, 0, 1) * MathF.Pow(1 - progress, 1.4f) * animation.Opacity;
            var radius = new Vector2(iconSize * (.12f + progress * .43f), unit * (.12f + progress * .5f));
            for (var segment = 0; segment < 36; segment++)
            {
                var angle = MathF.Tau * segment / 36;
                var next = MathF.Tau * (segment + 1) / 36;
                var a = origin + new Vector2(MathF.Cos(angle) * radius.X, MathF.Sin(angle) * radius.Y);
                var b = origin + new Vector2(MathF.Cos(next) * radius.X, MathF.Sin(next) * radius.Y);
                var color = ImGui.GetColorU32(new Vector4(.65f, .91f, 1, opacity * (.45f + .35f * (1 + MathF.Sin(angle)) / 2)));
                draw.AddLine(a, b, color, unit * .075f);
            }
        }
        // Broad translucent arcs make a crest behind the fine spray without adding more particles.
        var lift = Math.Clamp(impactAge / .45f, 0, 1);
        var sprayAlpha = MathF.Sin(Math.Clamp(impactAge / 1.1f, 0, 1) * MathF.PI) * animation.Opacity;
        if (sprayAlpha <= 0) return;
        for (var side = -1; side <= 1; side += 2)
            for (var strand = 0; strand < 5; strand++)
            {
                var spread = unit * (1 + strand * .42f) * lift * side;
                var height = unit * (1.7f + strand * .36f) * lift;
                var end = origin + new Vector2(spread, -height * .6f + impactAge * unit * .55f);
                var bend = origin + new Vector2(spread * .35f, -height);
                var color = ImGui.GetColorU32(new Vector4(.58f, .86f, 1, sprayAlpha * .24f));
                draw.AddBezierCubic(origin, bend, bend + new Vector2(spread * .4f, 0), end, color, unit * .24f);
                draw.AddBezierCubic(origin, bend, bend + new Vector2(spread * .4f, 0), end,
                    ImGui.GetColorU32(new Vector4(.86f, .97f, 1, sprayAlpha * .65f)), unit * .055f);
            }
    }

    private static void DrawBannerWater(Vector2 start, Vector2 end, float unit, bool legendary,
        double age, TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        var duration = legendary ? 4.6f : 3.2f;
        var strength = Math.Clamp((float)age / .25f, 0, 1) * Math.Clamp((duration - (float)age) / .8f, 0, 1) * animation.Opacity;
        if (strength <= 0) return;
        // Broad, faint water light links the illustration and reward across the surface, behind all text.
        var ribbons = legendary ? 4 : 3;
        for (var i = 0; i < ribbons; i++)
        {
            var phase = (float)age * 1.7f + i * 2.1f;
            var y = start.Y + (end.Y - start.Y) * ((i + .6f) / ribbons);
            var width = end.X - start.X;
            var a = new Vector2(start.X, y + MathF.Sin(phase) * unit * .25f);
            var b = new Vector2(start.X + width * .32f, y + MathF.Sin(phase + 1.4f) * unit * .8f);
            var c = new Vector2(start.X + width * .7f, y + MathF.Sin(phase + 3.2f) * unit * .7f);
            var d = new Vector2(end.X, y + MathF.Sin(phase + 4.6f) * unit * .25f);
            var surface = i == ribbons / 2 ? .4f : 1;
            draw.AddBezierCubic(a, b, c, d, ImGui.GetColorU32(new Vector4(.2f, .65f, 1,
                strength * surface * (legendary ? .1f : .06f))), unit * (legendary ? .95f : .8f));
            draw.AddBezierCubic(a, b, c, d, ImGui.GetColorU32(new Vector4(.5f, .85f, 1,
                strength * surface * (legendary ? .18f : .11f))), unit * .06f);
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
                var color = ImGui.GetColorU32(new Vector4(.65f, .9f, 1, strength * glint * (legendary ? .95f : .7f)));
                draw.AddLine(Wave(fraction), Wave((i + 1) / 48f), color, unit * .1f);
            }
            var count = legendary ? 48 : 20;
            for (var i = 0; i < count; i++)
            {
                var fraction = (i * 37 % 101) / 100f;
                var bornAt = .18 + fraction * .55 + i % (legendary ? 3 : 2) * .36;
                var p = (float)(age - bornAt);
                var life = legendary ? 1.9f : 1.35f;
                if (p < 0 || p > life) continue;
                var position = Wave(fraction) + new Vector2(unit * p * (i % 2 == 0 ? .65f : -.45f),
                    unit * (top ? p * .2f + p * p * .14f : -p * .85f + p * p * .5f));
                var opacity = strength * MathF.Sin(p / life * MathF.PI) * (legendary ? .95f : .8f);
                var color = ImGui.GetColorU32(new Vector4(.82f, .97f, 1, opacity));
                draw.AddLine(position - new Vector2(unit * .05f, unit * .13f), position, color, unit * .1f);
            }
            draw.PopClipRect();
        }
    }

    private static void DrawFishBody(ImDrawListPtr draw, ReadOnlySpan<Vector2> vertices, float focus, float opacity)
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
        uint Color(int index, float alpha)
        {
            var light = Math.Clamp(.55f - FishVertices[index].Y * 1.3f, 0, 1);
            var tint = Vector3.Lerp(new(.58f, .78f, .91f), new(.93f, .98f, 1), light) * focus;
            return ImGui.GetColorU32(new Vector4(tint, alpha));
        }
        for (var i = 0; i < vertices.Length; i++) draw.PrimWriteVtx(vertices[i], uv, Color(i, opacity));
        for (var i = 0; i < FishBoundary.Length; i++)
        {
            var previous = vertices[FishBoundary[(i + FishBoundary.Length - 1) % FishBoundary.Length]];
            var current = vertices[FishBoundary[i]];
            var next = vertices[FishBoundary[(i + 1) % FishBoundary.Length]];
            var before = Vector2.Normalize(current - previous);
            var after = Vector2.Normalize(next - current);
            var normal = (new Vector2(before.Y, -before.X) + new Vector2(after.Y, -after.X)) * .5f;
            var offset = normal * Math.Min(2, .75f / Math.Max(.25f, normal.LengthSquared()));
            draw.PrimWriteVtx(current + offset, uv, Color(FishBoundary[i], 0));
        }
    }

    private static void DrawRoyalFrame(Vector2 start, Vector2 end, float unit, Vector4 accent,
        TrophyCatchAnimation animation)
    {
        var draw = ImGui.GetWindowDrawList();
        uint Glow(float alpha) => ImGui.GetColorU32(accent with { W = alpha * animation.Opacity });
        // The corner ornaments remain for the configured hold, preserving the grade difference.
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

    public static void DrawCrown(Vector2 center, float unit, Vector4 accent, TrophyCatchAnimation animation,
        double age, bool shimmer)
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
        if (shimmer)
        {
            var pulse = MathF.Pow(Math.Max(0, MathF.Sin((float)age * 2.2f)), 6);
            var glint = Point(.25f, -.29f);
            var light = Paint(new(1, .95f, .63f, pulse * .9f));
            draw.AddCircleFilled(center, unit * .68f, Paint(accent with { W = .06f + pulse * .05f }), 24);
            draw.AddLine(glint - new Vector2(unit * .16f, 0), glint + new Vector2(unit * .16f, 0), light, unit * .035f);
            draw.AddLine(glint - new Vector2(0, unit * .23f), glint + new Vector2(0, unit * .23f), light, unit * .035f);
        }
    }
}
