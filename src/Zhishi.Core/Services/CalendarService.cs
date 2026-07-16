namespace Zhishi.Core.Services;

public static class CalendarService
{
    public static DateTime GetMonthStart(DateTime date)
        => new(date.Year, date.Month, 1);

    public static DateTime GetMonthEnd(DateTime date)
        => new(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month));

    public static DateTime GetWeekStart(DateTime date, DayOfWeek weekStartDay = DayOfWeek.Monday)
    {
        var diff = ((int)date.DayOfWeek - (int)weekStartDay + 7) % 7;
        return date.Date.AddDays(-diff);
    }

    public static DateTime GetWeekEnd(DateTime date, DayOfWeek weekStartDay = DayOfWeek.Monday)
        => GetWeekStart(date, weekStartDay).AddDays(6);

    public static DateTime GetCalendarGridStart(DateTime date, DayOfWeek weekStartDay = DayOfWeek.Monday)
    {
        var monthStart = GetMonthStart(date);
        var diff = ((int)monthStart.DayOfWeek - (int)weekStartDay + 7) % 7;
        return monthStart.AddDays(-diff);
    }

    public static IEnumerable<DateTime> GetMonthGridDates(DateTime date, DayOfWeek weekStartDay = DayOfWeek.Monday)
    {
        var start = GetCalendarGridStart(date, weekStartDay);
        for (int i = 0; i < 42; i++)
        {
            yield return start.AddDays(i);
        }
    }

    public static bool IsSameMonth(DateTime a, DateTime b)
        => a.Year == b.Year && a.Month == b.Month;

    public static bool IsSameDay(DateTime a, DateTime b)
        => a.Date == b.Date;

    public static bool IsToday(DateTime date)
        => date.Date == DateTime.Today;
}
