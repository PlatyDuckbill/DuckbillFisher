using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;
using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

internal sealed record RecommendationRowInfo(string Timing, string Context, string TimingHint, Vector4 Tint, Vector4? ContextTint = null)
{
    public string Range { get; init; } = "";
    public string Next { get; init; } = "";
    public string Frequency { get; init; } = "";
    public string Reason { get; init; } = "";
    public Action? OpenDetail { get; init; }
    public Action? OpenEvidence { get; init; }
}

/// <summary>Shared catalog/favorite/recommendation rows. Uses managed data and borrowed textures only.</summary>
internal sealed class FishRowRenderer(ITextureProvider textures, FishingMapService maps, FishingItemLinkService links)
{
    private static Vector4 OpenBackground => UiThemeScope.Current is not null
        ? new Vector4(UiThemeColors.Positive.X, UiThemeColors.Positive.Y, UiThemeColors.Positive.Z, .065f)
        : new(0.10f, 0.48f, 0.30f, 0.14f);
    private static Vector4 OpenAccent => UiThemeScope.Current is not null ? UiThemeColors.Positive : new(0.55f, 0.88f, 0.68f, 1);
    private readonly Dictionary<uint, (FishGuideRow Row, FishRowSummary Summary)> summaries = [];
    private readonly Dictionary<uint, (RowToken[] Bait, RowToken[] Conditions)> tokens = [];
    private CultureInfo? culture;
    private static bool IsWide(float width) => width >= ImGui.GetFontSize() * 21;
    private static int LineCount(float width) => IsWide(width) ? 3 : 4;
    public static float GetHeight(float width) => ImGui.GetTextLineHeightWithSpacing() * LineCount(width) + 8;
    public static float GetRecommendationHeight() => ImGui.GetTextLineHeightWithSpacing() * 3 + 8;

    public bool Draw(FishGuideRow fish, float height, bool selected, string state, string place,
        FishingWindow? forecast, DateTimeOffset now, bool usesOtherRegion = false, bool favorite = false, bool compact = false,
        FishingSpotView? spot = null, bool canOpenMap = false, CollectionStatus? collectionStatus = null,
        RecommendationRowInfo? recommendation = null, bool grouped = false)
    {
        if (culture != UiText.Culture)
        {
            summaries.Clear();
            tokens.Clear();
            culture = UiText.Culture;
        }
        ImGui.PushID((int)fish.FishParameterId);
        var start = ImGui.GetCursorPos();
        var width = ImGui.GetContentRegionAvail().X;
        var rowOrigin = ImGui.GetCursorScreenPos();
        var wide = IsWide(width);
        var line = ImGui.GetTextLineHeightWithSpacing();
        var open = recommendation is null && !fish.IsOceanFishing && forecast is { Kind: FishingWindowKind.Open } &&
            (forecast.Start is null || forecast.Start <= now) && (forecast.End is null || now < forecast.End);
        var themed = UiThemeScope.Current is not null;
        if (open && !themed)
        {
            var screen = ImGui.GetCursorScreenPos();
            ImGui.GetWindowDrawList().AddRectFilled(screen, screen + new Vector2(width, height), ImGui.GetColorU32(OpenBackground));
        }
        if (themed)
        {
            ImGui.PushStyleColor(ImGuiCol.Header, Vector4.Zero);
            ImGui.PushStyleColor(ImGuiCol.HeaderHovered, Vector4.Zero);
            ImGui.PushStyleColor(ImGuiCol.HeaderActive, Vector4.Zero);
        }
        var clicked = ImGui.Selectable("###FishRow", selected, ImGuiSelectableFlags.AllowItemOverlap | ImGuiSelectableFlags.AllowDoubleClick, new Vector2(width, height));
        var doubleClicked = ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
        if (themed)
        {
            ImGui.PopStyleColor(3);
            if (!grouped) UiThemeDecorations.ListItemSurface(rowOrigin, width, height, selected, ImGui.IsItemHovered());
        }
        if (open && !themed && (!selected || UiThemeScope.Current is null))
        {
            var screen = ImGui.GetItemRectMin();
            ImGui.GetWindowDrawList().AddRectFilled(screen, screen + new Vector2(2, height), ImGui.GetColorU32(OpenAccent));
        }
        var next = ImGui.GetCursorPos();
        // A narrower text area must not also enlarge the image and take still more text width.
        var iconSize = line * 2;
        var informationHeight = line * (recommendation is not null ? 3 : LineCount(width)) - ImGui.GetStyle().ItemSpacing.Y;
        var iconY = 4 + Math.Max(0, (informationHeight - iconSize) / 2);
        ImGui.SetCursorPos(start + new Vector2(4, iconY));
        UiWidgets.GameIcon(textures, fish.IconId, iconSize, fish.DisplayName);
        if (fish.Details is { Predators.Length: > 0 } intuition)
        {
            var badge = MathF.Round(ImGui.GetTextLineHeightWithSpacing() * 1.15f);
            ImGui.SetCursorPos(start + new Vector2(4 + iconSize - badge, iconY));
            UiWidgets.GameIcon(textures, intuition.Intuition?.IconId ?? 0, badge,
                recommendation is not null ? UiText.Get(T.RowIntuition) : FishingWindowPanel.IntuitionNotice(forecast));
        }
        if (favorite)
        {
            ImGui.SetCursorPos(start + new Vector2(6, iconY + iconSize - ImGui.GetTextLineHeight()));
            ImGui.PushStyleColor(ImGuiCol.Text, UiThemeScope.Current is not null ? UiThemeColors.Favorite
                : UiWidgets.ReadableColor(new Vector4(1, 0.8f, 0.32f, 1)));
            UiWidgets.Icon(FontAwesomeIcon.Star);
            ImGui.PopStyleColor();
            UiWidgets.Tooltip(UiText.Get(T.FavoriteToggle));
        }
        var textX = iconSize + 14;
        var textWidth = Math.Max(1, width - textX - 4);
        var identityWidth = recommendation is not null ? textWidth * 0.40f : textWidth;
        var scheduleX = textX + identityWidth + 12;
        var scheduleWidth = textWidth * 0.29f - 12;
        var comparisonX = scheduleX + scheduleWidth + 12;
        var comparisonWidth = textX + textWidth - comparisonX;
        var name = fish.IsOceanFishing ? UiText.Get(T.OceanRowLabel, fish.DisplayName)
            : fish.Grade is FishGrade.Big or FishGrade.Legendary
                ? UiText.Get(T.RowGradeLabel, new UiMessage(fish.Grade == FishGrade.Legendary ? T.GradeLegendaryLabel : T.GradeBigLabel), fish.DisplayName)
                : fish.DisplayName;
        if (recommendation is not null) state = recommendation.Frequency;
        var badgePadding = collectionStatus is not null ? ImGui.GetStyle().FramePadding.X : 0;
        var stateWidth = Math.Min(ImGui.CalcTextSize(state).X + badgePadding * 2, identityWidth * 0.45f);
        ImGui.SetCursorPos(start + new Vector2(textX, 4));
        LineText(name, Math.Max(1, identityWidth - stateWidth - 10), false);
        ImGui.SetCursorPos(start + new Vector2(textX + identityWidth - stateWidth, 4));
        var collectionColor = collectionStatus switch
        {
            CollectionStatus.Caught => new Vector4(0.85f, 1, 0.90f, 1),
            CollectionStatus.Uncaught => new Vector4(1, 0.89f, 0.86f, 1),
            _ => (Vector4?)null,
        };
        if (UiThemeScope.Current is not null && collectionStatus is not null)
            collectionColor = collectionStatus == CollectionStatus.Caught ? UiThemeColors.Positive : UiThemeColors.Secondary;
        if (collectionStatus is not null)
        {
            var badgeStart = ImGui.GetCursorScreenPos() - new Vector2(0, 2);
            var badgeEnd = badgeStart + new Vector2(stateWidth, ImGui.GetTextLineHeight() + 4);
            var background = collectionStatus switch
            {
                CollectionStatus.Caught => new Vector4(0.08f, 0.35f, 0.20f, 0.97f),
                CollectionStatus.Uncaught => new Vector4(0.48f, 0.12f, 0.10f, 0.97f),
                _ => new Vector4(0.20f, 0.22f, 0.25f, 0.97f),
            };
            if (UiThemeScope.Current is not null)
                background = UiThemeColors.Surface(collectionColor ?? UiThemeColors.Secondary, .09f);
            var draw = ImGui.GetWindowDrawList();
            draw.AddRectFilled(badgeStart, badgeEnd, ImGui.GetColorU32(background), 3);
            draw.AddRect(badgeStart, badgeEnd, ImGui.GetColorU32(collectionColor ?? ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled]), 3);
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + badgePadding);
        }
        if (collectionColor is { } color) ImGui.PushStyleColor(ImGuiCol.Text, color);
        LineText(state, Math.Max(1, stateWidth - badgePadding * 2), collectionColor is null && recommendation is null);
        if (collectionColor is not null) ImGui.PopStyleColor();

        // Location is clipped first; the timer keeps its own width on the same line.
        var time = recommendation?.Timing ?? (fish.IsOceanFishing ? UiText.Get(T.RowOceanWindow)
            : forecast is not null ? CompactWindow(forecast, now) : UiText.Get(T.ForecastUnavailable));
        var intuitionForecast = !fish.IsOceanFishing && fish.Details is { Predators.Length: > 0 };
        if (intuitionForecast && recommendation is null) time = UiText.Get(T.RowIntuitionForecast, time);
        var timerWidth = recommendation is not null ? scheduleWidth : Math.Min(ImGui.CalcTextSize(time).X, textWidth * 0.53f);
        var pinSize = MathF.Round(ImGui.GetTextLineHeightWithSpacing() - 1);
        var pinWidth = UiWidgets.MapPinWidth(pinSize);
        ImGui.SetCursorPos(start + new Vector2(textX, 4 + line));
        ImGui.BeginDisabled(!canOpenMap || spot is null);
        var pinClicked = UiWidgets.MapPinButton("RowMap", !canOpenMap ? UiText.Get(T.MapPlayerRequired) : spot is null
            ? UiText.Get(T.MapUnavailable) : UiText.Get(T.OpenFishingMap), pinSize);
        var pinHovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);
        ImGui.EndDisabled();
        if (pinClicked && spot is not null) maps.Request(spot);
        ImGui.SetCursorPos(start + new Vector2(textX + pinWidth + 5, 4 + line));
        LineText(place, Math.Max(1, identityWidth - (recommendation is null ? timerWidth : 0) - pinWidth - 16), true);
        ImGui.SetCursorPos(start + new Vector2(recommendation is not null ? scheduleX : textX + textWidth - timerWidth,
            4 + (recommendation is not null ? 0 : line)));
        if (open) ImGui.PushStyleColor(ImGuiCol.Text, UiWidgets.ReadableColor(OpenAccent));
        if (recommendation is not null) ImGui.PushStyleColor(ImGuiCol.Text, UiWidgets.ReadableColor(recommendation.Tint));
        LineText(time, timerWidth, false, showTooltip: recommendation is null);
        if (recommendation is not null) ImGui.PopStyleColor();
        if (open) ImGui.PopStyleColor();
        if (ImGui.IsItemHovered())
        {
            if (recommendation is not null)
                ImGui.SetNextWindowSize(new Vector2(Math.Min(ImGui.GetFontSize() * 30, ImGui.GetMainViewport().WorkSize.X * 0.8f)
                    + ImGui.GetStyle().WindowPadding.X * 2, 0));
            ImGui.BeginTooltip();
            ImGui.PushTextWrapPos(ImGui.GetFontSize() * 30);
            ImGui.TextUnformatted(recommendation?.TimingHint ?? (usesOtherRegion ? UiText.Get(T.RegionForecastElsewhere, time)
                : forecast is null ? time : FormatWindow(forecast, now)));
            if (intuitionForecast && recommendation is null) ImGui.TextUnformatted(FishingWindowPanel.IntuitionNotice(forecast));
            ImGui.PopTextWrapPos();
            ImGui.EndTooltip();
        }

        if (!summaries.TryGetValue(fish.FishParameterId, out var cached) || !ReferenceEquals(cached.Row, fish))
        {
            summaries[fish.FishParameterId] = cached = (fish, FishRowSummary.Create(fish));
            tokens[fish.FishParameterId] = BuildTokens(fish);
        }
        var icons = tokens[fish.FishParameterId];
        var baitWidth = recommendation is not null ? identityWidth : wide ? BaitWidth(icons.Bait, icons.Conditions, cached.Summary, textWidth) : textWidth;
        ImGui.SetCursorPos(start + new Vector2(textX, 4 + line * 2));
        DrawTokens(icons.Bait, baitWidth, cached.Summary.Bait);
        var actionClicked = false; var actionHovered = false;
        if (recommendation is not null)
        {
            ImGui.SetCursorPos(start + new Vector2(scheduleX, 4 + line));
            var range = recommendation.Context.Length > 0
                ? recommendation.Range.Length == 0 ? recommendation.Context
                    : UiText.Get(T.RecommendationNamedRange, recommendation.Context, recommendation.Range) : recommendation.Range;
            LineText(range, scheduleWidth, false);
            ImGui.SetCursorPos(start + new Vector2(comparisonX, 4 + line));
            LineText(recommendation.Next, comparisonWidth, false);
            var actionWidth = ImGui.CalcTextSize(UiText.Get(T.RecommendationDetailsButton)).X
                + ImGui.CalcTextSize(UiText.Get(T.RecommendationEvidenceButton)).X
                + ImGui.GetStyle().FramePadding.X * 4 + ImGui.GetStyle().ItemSpacing.X;
            var compactActions = actionWidth > comparisonWidth;
            if (compactActions) actionWidth = line * 2 + ImGui.GetStyle().ItemSpacing.X;
            ImGui.SetCursorPos(start + new Vector2(Math.Max(comparisonX, textX + textWidth - actionWidth), 4));
            if (compactActions
                ? UiWidgets.IconButton(FontAwesomeIcon.Fish, "RecommendationOpenDetail", UiText.Get(T.RecommendationDetailsButton), size: line)
                : UiWidgets.SmallButton(UiText.Label(T.RecommendationDetailsButton, "RecommendationOpenDetail")))
            { actionClicked = true; recommendation.OpenDetail?.Invoke(); }
            actionHovered |= ImGui.IsItemHovered();
            ImGui.SameLine();
            if (compactActions
                ? UiWidgets.IconButton(FontAwesomeIcon.InfoCircle, "RecommendationOpenEvidence", UiText.Get(T.RecommendationEvidenceButton), size: line)
                : UiWidgets.SmallButton(UiText.Label(T.RecommendationEvidenceButton, "RecommendationOpenEvidence")))
            { actionClicked = true; recommendation.OpenEvidence?.Invoke(); }
            actionHovered |= ImGui.IsItemHovered();
            ImGui.SetCursorPos(start + new Vector2(scheduleX, 4 + line * 2));
            if (recommendation.ContextTint is { } tint) ImGui.PushStyleColor(ImGuiCol.Text, UiWidgets.ReadableColor(tint));
            LineText(recommendation.Reason, textX + textWidth - scheduleX, false);
            if (recommendation.ContextTint is not null) ImGui.PopStyleColor();
        }
        else
        {
            ImGui.SetCursorPos(start + new Vector2(textX + (wide ? baitWidth + 6 : 0), 4 + line * (wide ? 2 : 3)));
            DrawTokens(icons.Conditions, wide ? Math.Max(1, textWidth - baitWidth - 6) : textWidth,
                usesOtherRegion ? UiText.Get(T.RegionForecastElsewhere, cached.Summary.Conditions) : cached.Summary.Conditions,
                forceMore: usesOtherRegion);
        }
        ImGui.SetCursorPos(next);
        ImGui.PopID();
        // A map click is its own action and must not also open/select the detail view.
        var rowClicked = clicked && !pinClicked && !pinHovered && !actionClicked && !actionHovered;
        if (doubleClicked && !pinClicked && !pinHovered && !actionClicked && !actionHovered) links.Request(fish);
        return rowClicked && !doubleClicked;
    }
    private sealed record RowToken(uint Icon, string Text, string Hint);

    private static (RowToken[] Bait, RowToken[] Conditions) BuildTokens(FishGuideRow fish)
    {
        if (fish.Details is not { } details || fish.IsOceanFishing) return ([], []);
        var bait = new List<RowToken>();
        for (var i = 0; i < details.BaitSteps.Length; i++)
        {
            if (i > 0) bait.Add(new(0, "→", UiText.Get(T.BaitPathHeading)));
            var options = details.BaitSteps[i];
            if (options.Length > 1) bait.Add(new(0, "(", UiText.Get(T.ConditionAny)));
            for (var j = 0; j < options.Length; j++)
            {
                if (j > 0) bait.Add(new(0, "/", UiText.Get(T.ConditionAny)));
                bait.Add(new(options[j].IconId, "", options[j].Name));
            }
            if (options.Length > 1) bait.Add(new(0, ")", UiText.Get(T.ConditionAny)));
        }
        if (details.Hookset is { } hook)
            bait.Add(new(hook.IconId, "", UiText.Get(T.HooksetLabel, hook.Name)));
        else
        {
            var hookName = UiText.Get(details.Rule.Hookset switch
                { "Precision" => T.HooksetPrecision, "Powerful" => T.HooksetPowerful, _ => T.ConditionUnknown });
            bait.Add(new(0, hookName, UiText.Get(T.HooksetLabel, hookName)));
        }
        var tug = details.Rule.Tug switch { "light" => "!", "medium" => "!!", "heavy" => "!!!", _ => null };
        if (tug is not null) bait.Add(new(0, tug, UiText.Get(T.StepBite, tug)));
        var conditions = new List<RowToken>();
        if (!details.Rule.ConditionsKnown)
            conditions.Add(new(0, UiText.Get(T.ConditionUnknown), details.ConditionWarning.Display));
        else
        {
            if (details.PreviousWeather.Length > 0)
            {
                AddWeather(details.PreviousWeather, T.PreviousWeatherConditionLabel);
                conditions.Add(new(0, "→", UiText.Get(T.WeatherTransitionHint)));
            }
            AddWeather(details.Weather, T.WeatherConditionLabel);
            if (details.PreviousWeather.Length > 0 && details.Weather.Length == 0)
                conditions.Add(new(0, UiText.Get(T.NoWeatherRestriction), UiText.Get(T.NoWeatherRestriction)));
        }
        if (details.Rule.ConditionsKnown && (details.Rule.StartHour != 0 || details.Rule.EndHour != 24))
            conditions.Add(new(0, UiText.Get(T.RowEtRange, EtClock(details.Rule.StartHour), EtClock(details.Rule.EndHour)), UiText.Get(T.DetailTime)));
        if (details.Rule.SnaggingRequired)
            conditions.Add(new(details.Snagging?.IconId ?? 0, details.Snagging is null ? UiText.Get(T.SnaggingRequired) : "",
                UiText.Get(T.RequiredSkill, details.Snagging?.Name ?? UiText.Get(T.SnaggingRequired))));
        if (details.Rule.Lure.Length > 0)
            conditions.Add(new(details.Lure?.IconId ?? 0, details.Lure is null ? UiText.Get(T.ConditionUnknown) : "",
                UiText.Get(T.RequiredSkill, details.Lure?.Name ?? UiText.Get(T.ConditionUnknown))));
        return (bait.ToArray(), conditions.ToArray());

        void AddWeather(FishingConditionIcon[] options, T label)
        {
            for (var i = 0; i < options.Length; i++)
            {
                if (i > 0) conditions.Add(new(0, "/", UiText.Get(T.ConditionAny)));
                conditions.Add(new(options[i].IconId, "", UiText.Get(label, options[i].Name)));
            }
        }
    }

    private static float TokenWidth(RowToken[] content) => content.Sum(token =>
        token.Text.Length == 0 ? ImGui.GetTextLineHeight() : ImGui.CalcTextSize(token.Text).X) + Math.Max(0, content.Length - 1) * 3;

    private static float BaitWidth(RowToken[] bait, RowToken[] conditions, FishRowSummary summary, float width)
    {
        var baitNatural = bait.Length == 0 ? ImGui.CalcTextSize(summary.Bait).X : TokenWidth(bait);
        var conditionNatural = conditions.Length == 0 ? ImGui.CalcTextSize(summary.Conditions).X : TokenWidth(conditions);
        var available = Math.Max(1, width - 6);
        if (baitNatural + conditionNatural <= available) return baitNatural;
        var minimum = Math.Min(baitNatural, ImGui.GetTextLineHeight() * 2);
        var maximum = Math.Max(minimum, available - Math.Min(conditionNatural, ImGui.GetFontSize() * 7));
        return Math.Clamp(available * baitNatural / Math.Max(1, baitNatural + conditionNatural), minimum, maximum);
    }

    private void DrawTokens(RowToken[] content, float width, string fullText, bool forceMore = false)
    {
        var start = ImGui.GetCursorPos();
        var markerWidth = ImGui.CalcTextSize("…").X;
        var natural = content.Length == 0 ? ImGui.CalcTextSize(fullText).X : TokenWidth(content);
        var more = forceMore || natural > width;
        var available = more ? Math.Max(0, width - markerWidth - 3) : width;
        var used = 0f;
        if (content.Length == 0) LineText(fullText, Math.Max(1, available), true);
        for (var i = 0; i < content.Length; i++)
        {
            var token = content[i];
            var needed = token.Text.Length == 0 ? ImGui.GetTextLineHeight() : ImGui.CalcTextSize(token.Text).X;
            var nextWidth = used + (i > 0 ? 3 : 0) + needed;
            if (nextWidth > available) break;
            if (i > 0) ImGui.SameLine(0, 3);
            if (token.Text.Length == 0) UiWidgets.GameIcon(textures, token.Icon, ImGui.GetTextLineHeight(), token.Hint);
            else { ImGui.TextUnformatted(token.Text); UiWidgets.Tooltip(token.Hint); }
            used = nextWidth;
        }
        if (more)
        {
            ImGui.SetCursorPos(start + new Vector2(Math.Min(available + 3, Math.Max(0, width - markerWidth)), 0));
            LineText("…", markerWidth, false);
            UiWidgets.Tooltip(fullText);
        }
    }

    private static string EtClock(double hour) => $"{(int)hour:00}:{(int)Math.Round(hour % 1 * 60):00}";

    public static string CompactWindow(FishingWindow window, DateTimeOffset now)
    {
        if (window.Kind == FishingWindowKind.NotFound)
            return UiText.Get(T.RowForecastNotFound, FishingAvailability.SearchDays);
        var target = window.Kind == FishingWindowKind.Open ? window.End : window.Start;
        if (target is null || window.Kind is not (FishingWindowKind.Open or FishingWindowKind.Upcoming))
            return UiText.Get(window.Kind switch
            {
                FishingWindowKind.Always => T.ForecastAlways,
                FishingWindowKind.Open => T.WindowOpen,
                _ => T.ForecastUnavailable,
            });
        var time = target > now ? target.Value - now : TimeSpan.Zero;
        return UiText.Get(window.Kind == FishingWindowKind.Open ? T.RowEndsIn : T.RowStartsIn,
            Countdown(time));
    }

    public static string Countdown(TimeSpan duration, bool compact = true) => duration.TotalDays >= 1
        ? UiText.Get(T.DurationDays, Math.Floor(duration.TotalDays), duration.Hours, duration.Minutes, duration.Seconds)
        : UiText.Get(compact ? T.RowCountdown : T.DurationShort, Math.Floor(duration.TotalHours), duration.Minutes, duration.Seconds);

    private static void LineText(string text, float width, bool disabled, bool showTooltip = true)
    {
        var position = ImGui.GetCursorScreenPos();
        width = Math.Max(1, width);
        var size = new Vector2(width, ImGui.GetTextLineHeight());
        ImGui.PushClipRect(position, position + size, true);
        ImGui.GetWindowDrawList().AddText(position, ImGui.GetColorU32(disabled ? ImGuiCol.TextDisabled : ImGuiCol.Text), text);
        ImGui.PopClipRect();
        ImGui.Dummy(size);
        if (showTooltip && ImGui.IsItemHovered() && ImGui.CalcTextSize(text).X > width)
        {
            ImGui.BeginTooltip();
            ImGui.PushTextWrapPos(ImGui.GetFontSize() * 35);
            ImGui.TextUnformatted(text);
            ImGui.PopTextWrapPos();
            ImGui.EndTooltip();
        }
    }

    public static T CollectionKey(FishPreferencesView personal, FishCollectionView observed, uint id) =>
        personal.ManualCaught.TryGetValue(id, out var caught) ? caught ? T.CollectionManualCaught : T.CollectionManualUncaught :
        personal.UsesSavedCollection(id, observed) ? personal.SavedCollection[id] ? T.CollectionSavedCaught : T.CollectionSavedUncaught :
        personal.Collection(id, observed) switch
        {
            CollectionStatus.Caught => T.CollectionAutomaticCaught,
            CollectionStatus.Uncaught => T.CollectionAutomaticUncaught,
            _ => T.CollectionUnknown,
        };

    public static string FormatWindow(FishingWindow window, DateTimeOffset now)
    {
        if (window.Issue == FishingForecastIssue.FishEyesSupportUnknown) return UiText.Get(T.ForecastFishEyesUnknown);
        string Remaining(DateTimeOffset time)
        {
            var duration = time > now ? time - now : TimeSpan.Zero;
            return Countdown(duration, compact: false);
        }
        return window.Kind switch
        {
            FishingWindowKind.Always => UiText.Get(T.ForecastAlways),
            FishingWindowKind.Open when window.End is { } end => UiText.Get(T.ForecastOpen, Remaining(end)),
            FishingWindowKind.Open => UiText.Get(T.ForecastOpenNoEnd),
            FishingWindowKind.Upcoming when window.Start is { } start => UiText.Get(T.ForecastUpcoming,
                Remaining(start), start.ToLocalTime().ToString("MM-dd HH:mm", UiText.Culture)),
            FishingWindowKind.NotFound => UiText.Get(T.ForecastNotFound, FishingAvailability.SearchDays),
            _ => UiText.Get(T.ForecastUnknown),
        };
    }
}
