using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace DuckbillFisher.Plugin;

// Original vector treatments for the temporary comparison. All share the agreed silhouette/text/item layout.
internal static class TrophyCatchPreviewDesigns
{
    public static Vector4 Background(TrophyBannerDesign design, bool legendary) => design switch
    {
        TrophyBannerDesign.Lagoon => new(.025f, .105f, .17f, .97f),
        TrophyBannerDesign.Mist => new(.12f, .18f, .24f, .96f),
        TrophyBannerDesign.Abyss => new(.006f, .018f, .055f, .98f),
        TrophyBannerDesign.Storm => new(.015f, .05f, .095f, .98f),
        TrophyBannerDesign.Trophy => new(.025f, .055f, .105f, .98f),
        _ => legendary ? new(.015f, .045f, .12f, .98f) : new(.018f, .045f, .105f, .97f),
    };

    public static void Draw(Vector2 start, Vector2 end, float unit, TrophyBannerDesign design,
        Vector4 accent, double age, float opacity)
    {
        var draw = ImGui.GetWindowDrawList();
        uint Paint(Vector4 color) => ImGui.GetColorU32(color with { W = color.W * opacity });
        var width = end.X - start.X;
        var height = end.Y - start.Y;
        switch (design)
        {
            case TrophyBannerDesign.Lagoon:
                draw.AddRectFilledMultiColor(new(start.X, end.Y - height * .45f), end,
                    Paint(accent with { W = 0 }), Paint(accent with { W = 0 }),
                    Paint(accent with { W = .17f }), Paint(accent with { W = .24f }));
                for (var i = 0; i < 2; i++)
                {
                    var y = end.Y - unit * (.65f + i * .45f);
                    draw.AddBezierCubic(new(start.X, y), new(start.X + width * .3f, y - unit * MathF.Sin((float)age * 2 + i)),
                        new(start.X + width * .7f, y + unit * .65f), new(end.X, y - unit * .2f),
                        Paint(accent with { W = .22f - i * .07f }), unit * (.2f - i * .07f));
                }
                break;
            case TrophyBannerDesign.Mist:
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
                break;
            case TrophyBannerDesign.Abyss:
                draw.AddRectFilledMultiColor(start, new(start.X + width * .4f, end.Y),
                    Paint(accent with { W = .15f }), Paint(accent with { W = 0 }), Paint(accent with { W = 0 }), Paint(accent with { W = .06f }));
                draw.AddLine(start + new Vector2(unit * .25f, unit * .75f), new(start.X + unit * .25f, end.Y - unit * .75f),
                    Paint(accent with { W = .9f }), unit * .13f);
                draw.AddLine(new(end.X - unit * .25f, start.Y + unit * .75f), end - new Vector2(unit * .25f, unit * .75f),
                    Paint(accent with { W = .65f }), unit * .09f);
                break;
            case TrophyBannerDesign.Storm:
                for (var i = 0; i < 4; i++)
                {
                    var y = start.Y + height * (.18f + i * .23f);
                    var swell = unit * (.5f + MathF.Sin((float)age * 3 + i) * .3f);
                    draw.AddBezierCubic(new(start.X, y + unit), new(start.X + width * .2f, y - swell),
                        new(start.X + width * .62f, y + swell), new(end.X, y - unit * .7f),
                        Paint(accent with { W = .06f }), unit * .65f);
                }
                draw.AddLine(start + new Vector2(unit * .7f, unit * .24f), new(end.X - unit * 2, start.Y + unit * .24f),
                    Paint(accent with { W = .9f }), unit * .14f);
                break;
            case TrophyBannerDesign.Trophy:
                var inset = new Vector2(unit * .4f);
                draw.AddRect(start + inset, end - inset, Paint(accent with { W = .55f }), unit * .15f, ImDrawFlags.None, unit * .05f);
                for (var side = 0; side < 2; side++)
                {
                    var x = side == 0 ? start.X : end.X;
                    var direction = side == 0 ? 1 : -1;
                    var y = (start.Y + end.Y) / 2;
                    if (side == 0)
                        draw.AddQuadFilled(new(x, start.Y), new(x + unit * .65f, start.Y + unit * .65f),
                            new(x + unit * .65f, end.Y - unit * .65f), new(x, end.Y), Paint(accent with { W = .15f }));
                    else
                        draw.AddQuadFilled(new(x, start.Y), new(x, end.Y), new(x - unit * .65f, end.Y - unit * .65f),
                            new(x - unit * .65f, start.Y + unit * .65f), Paint(accent with { W = .15f }));
                    draw.AddLine(new(x + direction * unit * .22f, y - unit * .5f), new(x + direction * unit * .48f, y),
                        Paint(accent with { W = .9f }), unit * .075f);
                    draw.AddLine(new(x + direction * unit * .48f, y), new(x + direction * unit * .22f, y + unit * .5f),
                        Paint(accent with { W = .9f }), unit * .075f);
                }
                break;
        }
    }
}
