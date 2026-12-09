using System;

namespace XivChecklist;

public static class ResetSchedule
{
    private const int DailyResetHourUtc = 15;
    private const int WeeklyResetHourUtc = 8;
    private const DayOfWeek WeeklyResetDay = DayOfWeek.Tuesday;

    public static DateTime LastDailyReset(DateTime nowUtc)
    {
        var todayReset = nowUtc.Date.AddHours(DailyResetHourUtc);
        return nowUtc >= todayReset ? todayReset : todayReset.AddDays(-1);
    }

    public static DateTime LastWeeklyReset(DateTime nowUtc)
    {
        var daysSince = ((int)nowUtc.DayOfWeek - (int)WeeklyResetDay + 7) % 7;
        var thisWeekReset = nowUtc.Date.AddDays(-daysSince).AddHours(WeeklyResetHourUtc);
        return nowUtc >= thisWeekReset ? thisWeekReset : thisWeekReset.AddDays(-7);
    }

    public static DateTime NextDailyReset(DateTime nowUtc) => LastDailyReset(nowUtc).AddDays(1);

    public static DateTime NextWeeklyReset(DateTime nowUtc) => LastWeeklyReset(nowUtc).AddDays(7);

    public static bool ShouldReset(ChecklistItem item, DateTime nowUtc)
    {
        if (!item.Done || item.Reset == ResetType.None)
            return false;

        if (item.CompletedAtUtc is not { } completedAt)
            return true;

        var lastReset = item.Reset == ResetType.Daily ? LastDailyReset(nowUtc) : LastWeeklyReset(nowUtc);
        return completedAt < lastReset;
    }

    public static string FormatRemaining(TimeSpan span)
    {
        if (span < TimeSpan.Zero)
            span = TimeSpan.Zero;

        if (span.TotalDays >= 1)
            return $"{(int)span.TotalDays}d {span.Hours}h";

        return span.TotalHours >= 1 ? $"{(int)span.TotalHours}h {span.Minutes}m" : $"{span.Minutes}m";
    }
}
