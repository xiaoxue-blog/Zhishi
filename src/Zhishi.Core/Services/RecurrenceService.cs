using System.Text.Json;
using Zhishi.Core.Interfaces;
using Zhishi.Core.Models;

namespace Zhishi.Core.Services;

public class RecurrenceService : IRecurrenceService
{
    public List<DateTime> ExpandOccurrences(CalendarEvent calendarEvent, DateTime rangeStart, DateTime rangeEnd)
    {
        if (string.IsNullOrEmpty(calendarEvent.RecurrenceRule))
        {
            if (calendarEvent.StartTime >= rangeStart && calendarEvent.StartTime <= rangeEnd)
                return new List<DateTime> { calendarEvent.StartTime };
            return new List<DateTime>();
        }

        var rule = RecurrenceRule.Parse(calendarEvent.RecurrenceRule);
        var exceptions = ParseExceptions(calendarEvent.RecurrenceExceptionDates);
        var occurrences = new List<DateTime>();
        var current = calendarEvent.StartTime;
        var count = 0;

        while (current <= rangeEnd)
        {
            if (rule.Until.HasValue && current > rule.Until.Value)
                break;
            if (rule.Count.HasValue && count >= rule.Count.Value)
                break;

            var dates = ExpandSingleOccurrence(rule, current, rangeStart, rangeEnd);

            foreach (var date in dates)
            {
                if (date > rangeEnd) break;
                if (date < rangeStart) continue;

                var dateOnly = date.Date;
                if (exceptions.Contains(dateOnly)) continue;

                occurrences.Add(date);
                count++;

                if (rule.Count.HasValue && count >= rule.Count.Value) break;
            }

            current = GetNextDate(rule, calendarEvent.StartTime, current);
            if (current <= calendarEvent.StartTime && occurrences.Count > 0)
                break;
        }

        return occurrences.OrderBy(d => d).ToList();
    }

    private static List<DateTime> ExpandSingleOccurrence(
        RecurrenceRule rule, DateTime baseDate, DateTime rangeStart, DateTime rangeEnd)
    {
        var results = new List<DateTime>();

        if (rule.ByDay is { Length: > 0 } && rule.Frequency == RecurrenceFrequency.Weekly)
        {
            var weekStart = baseDate.AddDays(-(int)baseDate.DayOfWeek + (int)DayOfWeek.Monday);
            if (weekStart > baseDate) weekStart = weekStart.AddDays(-7);

            foreach (var day in rule.ByDay)
            {
                var candidate = weekStart.AddDays(((int)day + 6) % 7);
                candidate = candidate.Add(baseDate.TimeOfDay);
                if (candidate >= rangeStart && candidate <= rangeEnd)
                    results.Add(candidate);
            }
        }
        else
        {
            if (baseDate >= rangeStart && baseDate <= rangeEnd)
                results.Add(baseDate);
        }

        return results;
    }

    private static DateTime GetNextDate(RecurrenceRule rule, DateTime startDate, DateTime current)
    {
        return rule.Frequency switch
        {
            RecurrenceFrequency.Daily => current.AddDays(rule.Interval),
            RecurrenceFrequency.Weekly => current.AddDays(7 * rule.Interval),
            RecurrenceFrequency.Monthly => current.AddMonths(rule.Interval),
            RecurrenceFrequency.Yearly => current.AddYears(rule.Interval),
            _ => current.AddDays(1)
        };
    }

    private static HashSet<DateTime> ParseExceptions(string? json)
    {
        if (string.IsNullOrEmpty(json))
            return new HashSet<DateTime>();

        try
        {
            var dates = JsonSerializer.Deserialize<List<string>>(json);
            return dates?.Select(d => DateTime.Parse(d).Date).ToHashSet() ?? new HashSet<DateTime>();
        }
        catch
        {
            return new HashSet<DateTime>();
        }
    }
}
