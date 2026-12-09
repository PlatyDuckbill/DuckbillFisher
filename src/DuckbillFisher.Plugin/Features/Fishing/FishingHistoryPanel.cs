using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin.Services;
using DuckbillFisher.Core;
using DuckbillFisher.Plugin.Localization;
using T = DuckbillFisher.Plugin.Localization.TextKey;

namespace DuckbillFisher.Plugin;

internal static class FishingTimeText
{
    public static string Et(DateTimeOffset utc)
    {
        var minutes = (utc.ToUnixTimeMilliseconds() % 4_200_000 + 4_200_000) % 4_200_000 * 1440 / 4_200_000;
        return string.Create(CultureInfo.InvariantCulture, $"{minutes / 60:00}:{minutes % 60:00}");
    }
    public static string Elapsed(TimeSpan value)
    {
        if (value.TotalDays >= 1) return FishRowRenderer.Countdown(value, compact: false);
        var tenths = Math.Max(0, (long)(value.TotalMilliseconds / 100));
        return string.Create(CultureInfo.InvariantCulture, $"{tenths / 600:00}:{tenths % 600 / 10d:00.0}");
    }
    public static string Item(FishingTrackerView view, uint? id) => id is not > 0 ? UiText.Get(T.ConditionUnknown) :
        view.Items.TryGetValue(id.Value, out var item) && item.Name.Length > 0 ? item.Name : UiText.Get(T.HistoryItemUnknown, id.Value);
    public static double? DisplaySeconds(FishingAttempt row, FishingTrackerView view, TimeSpan now) =>
        row.HookSeconds ?? (row.Id == view.Active?.Id && view.CastStartedAt is { } start ? (now - start).TotalSeconds : row.DurationSeconds);
    public static string TripDuration(FishingTripSummary trip, FishingTrackerView view, TimeSpan now)
    {
        var seconds = trip.IsActive && trip.Id == view.CurrentTrip?.Id && view.TripStartedAt is { } monotonic
            ? Math.Max(0, (now - monotonic).TotalSeconds) : trip.DurationSeconds;
        if (seconds is null && trip.EndedUtc is { } end && (trip.FirstCastUtc ?? trip.StartedUtc) is { } start && end >= start)
            seconds = (end - start).TotalSeconds;
        return seconds is { } duration && double.IsFinite(duration) && duration >= 0 && duration < TimeSpan.MaxValue.TotalSeconds
            ? FishRowRenderer.Countdown(TimeSpan.FromSeconds(duration), compact: false) : UiText.Get(T.ConditionUnknown);
    }
}

/// <summary>Shared current-trip/detail rows. No synthetic group headers or reserved separator rows.</summary>
internal sealed class FishingHistoryPanel(FishingTracker tracker, ITextureProvider textures, Action<FishGuideRow> showDetail)
{
    public void Draw(FishingTrackerView view, IReadOnlyList<FishingAttempt> records, string id, bool table = false, bool effectIcons = false)
    {
        if (view.Storage is FishingStorageState.ReadFailed or FishingStorageState.InvalidFile or FishingStorageState.WriteFailed || view.DetailError && table)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, UiThemeScope.Current is not null ? UiThemeColors.Attention
                : UiWidgets.ReadableColor(new Vector4(1, .72f, .3f, 1)));
            ImGui.TextWrapped(StorageMessage(view));
            ImGui.PopStyleColor();
        }
        if (ImGui.BeginChild(id))
        {
            if (records.Count == 0)
                ImGui.TextWrapped(UiText.Get(view.DetailLoading || view.State == FishingTrackerState.Loading ? T.HistoryLoading :
                    table ? T.HistoryEmpty : T.TimerCurrentEmpty));
            if (table && ImGui.GetContentRegionAvail().X > ImGui.GetFontSize() * 42)
                DrawTable(view, records);
            else
            {
                var height = ImGui.GetTextLineHeightWithSpacing() * (effectIcons ? 2 : 3) + 8;
                var clipper = ImGui.ImGuiListClipper();
                try
                {
                    clipper.Begin(records.Count, height + ImGui.GetStyle().ItemSpacing.Y);
                    while (clipper.Step())
                        for (var i = clipper.DisplayStart; i < clipper.DisplayEnd; i++) DrawCompact(records, i, view, height, effectIcons);
                }
                finally { clipper.Destroy(); }
            }
        }
        ImGui.EndChild();
    }

    internal static string StorageMessage(FishingTrackerView view) =>
        view.Storage == FishingStorageState.WriteFailed && view.HistoryWritable && !view.DetailError
            ? UiText.Get(T.HistoryWriteRetry, (int)FishingHistoryStore.RetryInterval.TotalSeconds)
            : UiText.Get(T.HistoryStorageError);

    private void DrawTable(FishingTrackerView view, IReadOnlyList<FishingAttempt> records)
    {
        if (!ImGui.BeginTable("TripAttempts", 7, ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp |
            ImGuiTableFlags.Resizable | ImGuiTableFlags.BordersInnerV)) return;
        ImGui.TableSetupColumn(UiText.Label(T.TripResultColumn, "Result"), ImGuiTableColumnFlags.WidthStretch, 2);
        ImGui.TableSetupColumn(UiText.Label(T.TripBaitColumn, "Bait"), ImGuiTableColumnFlags.WidthStretch, 2);
        ImGui.TableSetupColumn(UiText.Label(T.TripCastColumn, "CastAt"), ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 7);
        ImGui.TableSetupColumn(UiText.Label(T.TripEtColumn, "CastEt"), ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 5);
        ImGui.TableSetupColumn(UiText.Label(T.TripHookColumn, "CastElapsed"), ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 7);
        ImGui.TableSetupColumn(UiText.Label(T.TripResultElapsedColumn, "ResultElapsed"), ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 7);
        ImGui.TableSetupColumn(UiText.Label(T.TripCastEffectsColumn, "CastEffects"), ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 10);
        ImGui.TableHeadersRow();
        var height = ImGui.GetTextLineHeight() + ImGui.GetStyle().CellPadding.Y * 2;
        var clipper = ImGui.ImGuiListClipper();
        try
        {
            clipper.Begin(records.Count, height);
            while (clipper.Step())
                for (var i = clipper.DisplayStart; i < clipper.DisplayEnd; i++)
                {
                    var row = records[i];
                    ImGui.PushID(row.Id.ToString("N"));
                    ImGui.TableNextRow(ImGuiTableRowFlags.None, height);
                    ImGui.TableNextColumn();
                    var origin = ImGui.GetCursorPos();
                    var screen = ImGui.GetCursorScreenPos();
                    var clicked = ImGui.Selectable("###Attempt", false,
                        ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowItemOverlap, new Vector2(0, height - ImGui.GetStyle().CellPadding.Y * 2));
                    var hovered = ImGui.IsItemHovered();
                    var next = ImGui.GetCursorPos();
                    DrawMoochConnection(records, i, screen - new Vector2(0, ImGui.GetStyle().CellPadding.Y), height, 0);
                    ImGui.SetCursorPos(origin + new Vector2(ConnectionGutter, 0));
                    var cellHovered = DrawItemCell(view, row.Outcome == FishingOutcome.Caught ? row.FishItemId : null, Result(row, view), OutcomeColor(row.Outcome));
                    ImGui.SetCursorPos(next);
                    ImGui.TableNextColumn(); cellHovered |= DrawItemCell(view, row.BaitItemId, Bait(row, view));
                    ImGui.TableNextColumn(); ImGui.TextUnformatted(row.StartedUtc?.ToLocalTime().ToString("HH:mm:ss", UiText.Culture) ?? "—");
                    ImGui.TableNextColumn(); ImGui.TextUnformatted(row.StartedUtc is { } utc ? FishingTimeText.Et(utc) : "—");
                    ImGui.TableNextColumn(); ImGui.TextUnformatted(row.HookSeconds is { } hook ? UiText.Get(T.HistorySeconds, hook)
                        : row.Id == view.Active?.Id ? Duration(row, view) : UiText.Get(T.ConditionUnknown));
                    ImGui.TableNextColumn(); ImGui.TextUnformatted(row.DurationSeconds is { } total
                        ? UiText.Get(T.HistorySeconds, total) : UiText.Get(T.ConditionUnknown));
                    ImGui.TableNextColumn();
                    cellHovered |= DrawEffectsCell(row, view);
                    if (hovered && !cellHovered) Tooltip(row, view, compact: true);
                    OpenResult(clicked, row);
                    ImGui.PopID();
                }
        }
        finally { clipper.Destroy(); }
        ImGui.EndTable();
    }

    private bool DrawEffectsCell(FishingAttempt row, FishingTrackerView view)
    {
        var start = ImGui.GetCursorScreenPos();
        var right = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X;
        ImGui.PushClipRect(start, start + new Vector2(Math.Max(1, ImGui.GetContentRegionAvail().X), ImGui.GetTextLineHeight()), true);
        var hasIcons = FishingCastEffectsIcons.Width(row) > 0;
        var hovered = FishingCastEffectsIcons.Draw(textures, row, view);
        if (row.Effects?.LastLure is not null)
        {
            if (hasIcons) ImGui.SameLine(0, ImGui.GetStyle().ItemInnerSpacing.X);
            var elapsed = FishingCastEffectsText.LastElapsedSeconds(row, view, tracker.Now) is { } seconds
                ? FishingTimeText.Elapsed(TimeSpan.FromSeconds(seconds)) : UiText.Get(T.ConditionUnknown);
            Clipped(elapsed, Math.Max(1, right - ImGui.GetCursorPosX()));
            if (ImGui.IsItemHovered())
            {
                UiWidgets.Tooltip(FishingCastEffectsText.LastElapsed(row, view, tracker.Now));
                hovered = true;
            }
        }
        else if (!hasIcons)
        {
            var known = row.Effects is { CompleteObservation: true, ChumApplied: not null };
            Clipped(known ? "—" : UiText.Get(T.ConditionUnknown), Math.Max(1, ImGui.GetContentRegionAvail().X));
        }
        ImGui.PopClipRect();
        return hovered;
    }

    private void DrawCompact(IReadOnlyList<FishingAttempt> records, int index, FishingTrackerView view, float height, bool effectIcons)
    {
        var row = records[index];
        ImGui.PushID(row.Id.ToString("N"));
        var start = ImGui.GetCursorPos();
        var screen = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var clicked = ImGui.Selectable("###Attempt", false, ImGuiSelectableFlags.AllowItemOverlap, new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        var next = ImGui.GetCursorPos();
        var line = ImGui.GetTextLineHeightWithSpacing();
        DrawMoochConnection(records, index, screen, height, ImGui.GetStyle().ItemSpacing.Y);
        ImGui.PushClipRect(screen, screen + new Vector2(width, height), true);
        var icon = line * 2;
        var itemId = row.Outcome == FishingOutcome.Caught ? row.FishItemId : null;
        var iconId = itemId is { } value && view.Items.TryGetValue(value, out var item) ? item.IconId : 0;
        ImGui.SetCursorPos(start + new Vector2(ConnectionGutter + 4, 4));
        var iconHovered = false;
        if (itemId is > 0)
        {
            UiWidgets.GameIcon(textures, iconId, icon, FishingTimeText.Item(view, itemId));
            iconHovered = ImGui.IsItemHovered();
        }
        var textX = ConnectionGutter + icon + 12;
        var textWidth = Math.Max(1, width - textX - 4);
        var effectsWidth = effectIcons ? FishingCastEffectsIcons.Width(row) : 0;
        var time = row.StartedUtc?.ToLocalTime().ToString("HH:mm:ss", UiText.Culture) ?? "—";
        var timeWidth = Math.Min(ImGui.CalcTextSize(time).X, textWidth * .35f);
        ImGui.SetCursorPos(start + new Vector2(textX, 4));
        ImGui.PushStyleColor(ImGuiCol.Text, UiWidgets.ReadableColor(OutcomeColor(row.Outcome)));
        Clipped(Result(row, view), Math.Max(1, textWidth - timeWidth - 8));
        ImGui.PopStyleColor();
        ImGui.SetCursorPos(start + new Vector2(width - timeWidth - 4, 4));
        Clipped(time, timeWidth);
        ImGui.SetCursorPos(start + new Vector2(textX, 4 + line));
        var baitIconSize = ImGui.GetTextLineHeight();
        if (row.BaitItemId is { } baitId && view.Items.TryGetValue(baitId, out var bait))
        {
            UiWidgets.GameIcon(textures, bait.IconId, baitIconSize, Bait(row, view));
            iconHovered |= ImGui.IsItemHovered();
            ImGui.SameLine(0, 4);
            textWidth = Math.Max(1, textWidth - baitIconSize - 4);
        }
        Clipped(UiText.Get(T.HistoryTiming, Bait(row, view), Duration(row, view),
            row.StartedUtc is { } utc ? FishingTimeText.Et(utc) : "—"),
            Math.Max(1, textWidth - (effectsWidth > 0 ? effectsWidth + ImGui.GetStyle().ItemSpacing.X : 0)));
        var effectsHovered = false;
        if (effectsWidth > 0)
        {
            ImGui.SetCursorPos(start + new Vector2(width - effectsWidth - 4, 4 + line));
            effectsHovered = FishingCastEffectsIcons.Draw(textures, row, view);
        }
        else if (!effectIcons)
        {
            ImGui.SetCursorPos(start + new Vector2(textX, 4 + line * 2));
            Clipped(FishingCastEffectsText.Compact(row, view), Math.Max(1, width - textX - 4));
        }
        ImGui.PopClipRect();
        ImGui.SetCursorPos(next);
        if (hovered && !effectsHovered && !iconHovered) Tooltip(row, view, compact: effectIcons);
        OpenResult(clicked, row);
        ImGui.PopID();
    }

    private static float ConnectionGutter => ImGui.GetFontSize() * 1.1f;

    private static void DrawMoochConnection(IReadOnlyList<FishingAttempt> records, int index, Vector2 top, float height, float gap)
    {
        // Newest first: the mooch cast sits above its source catch. Read only adjacent
        // stored IDs, including offscreen neighbours, so clipped chains stay connected.
        var toOlder = index + 1 < records.Count && records[index].MoochSourceId == records[index + 1].Id;
        var fromNewer = index > 0 && records[index - 1].MoochSourceId == records[index].Id;
        if (!toOlder && !fromNewer) return;
        var scale = ImGui.GetFontSize() / 16;
        var center = top + new Vector2(ConnectionGutter * .35f, height * .5f);
        var draw = ImGui.GetWindowDrawList();
        var color = ImGui.GetColorU32(new Vector4(.38f, .73f, .74f, 1));
        if (fromNewer)
        {
            draw.AddLine(new Vector2(center.X, top.Y - gap * .5f), center, color, 2 * scale);
            draw.AddCircleFilled(center, 2.5f * scale, color);
        }
        if (toOlder)
        {
            draw.AddLine(center, new Vector2(center.X, top.Y + height + gap * .5f), color, 2 * scale);
            var tip = center + new Vector2(7 * scale, 0);
            draw.AddLine(center, tip, color, 2 * scale);
            draw.AddLine(tip - new Vector2(3 * scale, 3 * scale), tip, color, 2 * scale);
            draw.AddLine(tip - new Vector2(3 * scale, -3 * scale), tip, color, 2 * scale);
        }
    }
    private string Duration(FishingAttempt row, FishingTrackerView view) =>
        FishingTimeText.DisplaySeconds(row, view, tracker.Now) is { } seconds ? UiText.Get(T.HistorySeconds, seconds) : UiText.Get(T.ConditionUnknown);
    private static string Bait(FishingAttempt row, FishingTrackerView view)
    {
        if (row.BaitItemId is null) return UiText.Get(row.BaitKind switch
        { FishingBaitKind.Mooch => T.HistoryMoochUnknown, FishingBaitKind.Swimbait => T.HistorySwimbaitUnknown, _ => T.ConditionUnknown });
        var name = FishingTimeText.Item(view, row.BaitItemId);
        return row.BaitKind switch
        {
            FishingBaitKind.Mooch => UiText.Get(T.HistoryMoochBait, name),
            FishingBaitKind.Swimbait => UiText.Get(T.HistorySwimbaitBait, name),
            _ => name,
        };
    }
    private static string Result(FishingAttempt row, FishingTrackerView view)
    {
        var outcome = UiText.Get(Outcome(row.Outcome));
        return row.FishItemId is > 0 ? row.Quantity is > 1
            ? UiText.Get(T.HistoryFishQuantityOutcome, FishingTimeText.Item(view, row.FishItemId), row.Quantity.Value, outcome)
            : UiText.Get(T.HistoryFishOutcome, FishingTimeText.Item(view, row.FishItemId), outcome) : outcome;
    }
    private void Tooltip(FishingAttempt row, FishingTrackerView view, bool compact = false)
    {
        if (compact && row.MoochSourceId is null && row.BiteSeconds is null && row.Effects?.LastLure is null) return;
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 26);
        if (!compact) ImGui.TextUnformatted(Result(row, view));
        if (row.MoochSourceId is not null) ImGui.TextUnformatted(UiText.Get(T.TimerMoochLink, FishingTimeText.Item(view, row.BaitItemId)));
        if (compact)
        {
            if (row.BiteSeconds is { } compactBite) ImGui.TextUnformatted(UiText.Get(T.HistoryBiteTime, compactBite));
            if (row.Effects?.LastLure is not null) ImGui.TextUnformatted(FishingCastEffectsText.LastElapsed(row, view, tracker.Now));
            ImGui.PopTextWrapPos();
            ImGui.EndTooltip();
            return;
        }
        if (row.StartedUtc is { } castUtc) ImGui.TextUnformatted(UiText.Get(T.HistoryCastAt, castUtc.ToLocalTime().ToString("G", UiText.Culture)));
        ImGui.TextUnformatted(UiText.Get(T.HistoryTiming, Bait(row, view), Duration(row, view),
            row.StartedUtc is { } utc ? FishingTimeText.Et(utc) : "—"));
        if (row.DurationSeconds is { } total) ImGui.TextUnformatted(UiText.Get(T.HistoryResultTime, total));
        if (row.HookSeconds is { } hook) ImGui.TextUnformatted(UiText.Get(T.HistoryHookTime, hook));
        if (row.BiteSeconds is { } bite) ImGui.TextUnformatted(UiText.Get(T.HistoryBiteTime, bite));
        ImGui.TextUnformatted(FishingCastEffectsText.Summary(row, view));
        ImGui.TextUnformatted(FishingCastEffectsText.LastElapsed(row, view, tracker.Now));
        ImGui.TextUnformatted(UiText.Get(T.HistoryReason, UiText.Get(Reason(row.EndReason))));
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }
    private void OpenResult(bool clicked, FishingAttempt row)
    { if (clicked && row.FishItemId is { } fish && tracker.FishForItem(fish) is { } target) showDetail(target); }
    private bool DrawItemCell(FishingTrackerView view, uint? itemId, string text, Vector4? color = null)
    {
        var hovered = false;
        if (itemId is { } id && view.Items.TryGetValue(id, out var item))
        {
            UiWidgets.GameIcon(textures, item.IconId, ImGui.GetTextLineHeight(), item.Name);
            hovered = ImGui.IsItemHovered();
            ImGui.SameLine(0, 4);
        }
        if (color is { } tint) ImGui.PushStyleColor(ImGuiCol.Text, UiWidgets.ReadableColor(tint));
        var width = Math.Max(1, ImGui.GetContentRegionAvail().X);
        Clipped(text, width);
        if (color is not null) ImGui.PopStyleColor();
        if (ImGui.IsItemHovered() && ImGui.CalcTextSize(text).X > width)
        {
            UiWidgets.Tooltip(text);
            hovered = true;
        }
        return hovered;
    }
    private static Vector4 OutcomeColor(FishingOutcome outcome) => UiThemeScope.Current is not null ? outcome switch
    {
        FishingOutcome.Caught => UiThemeColors.Positive,
        FishingOutcome.Failed => UiThemeColors.Negative,
        FishingOutcome.Pending => UiThemeColors.Information,
        _ => UiThemeColors.Secondary,
    } : outcome switch
    {
        FishingOutcome.Caught => new(.55f, .84f, .66f, 1),
        FishingOutcome.Failed => new(.94f, .65f, .48f, 1),
        FishingOutcome.Pending => new(.58f, .78f, .94f, 1),
        _ => new(.70f, .72f, .76f, 1),
    };
    internal static void Clipped(string text, float width)
    {
        var position = ImGui.GetCursorScreenPos();
        ImGui.GetWindowDrawList().AddText(ImGui.GetFont(), ImGui.GetFontSize(), position, ImGui.GetColorU32(ImGuiCol.Text), text,
            0, new Vector4(position.X, position.Y, position.X + width, position.Y + ImGui.GetTextLineHeight()));
        ImGui.Dummy(new Vector2(width, ImGui.GetTextLineHeight()));
    }
    private static T Outcome(FishingOutcome value) => value switch
    {
        FishingOutcome.Pending => T.HistoryPending, FishingOutcome.Caught => T.HistoryCaught,
        FishingOutcome.Failed => T.HistoryFailed, FishingOutcome.Cancelled => T.HistoryCancelled,
        FishingOutcome.Interrupted => T.HistoryInterrupted, _ => T.HistoryUnknown,
    };
    private static T Reason(FishingEndReason value) => value switch
    {
        FishingEndReason.None => T.HistoryPending, FishingEndReason.CatchLog => T.HistoryCaught,
        FishingEndReason.FailureLog => T.HistoryFailed,
        FishingEndReason.ManualRetrieve => T.HistoryCancelled, FishingEndReason.RodFolded => T.HistoryRodFolded,
        FishingEndReason.Logout => T.HistoryLogout, FishingEndReason.Travel => T.HistoryTravel,
        FishingEndReason.Reload => T.HistoryReload, FishingEndReason.ObservationGap => T.HistoryGap,
        FishingEndReason.ReadUnavailable or FishingEndReason.UnsupportedMode => T.HistoryUnavailable,
        _ => T.HistoryUnknown,
    };
}
