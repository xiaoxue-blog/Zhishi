using Zhishi.Core.Models;

namespace Zhishi.Core.Interfaces;

public interface IRecurrenceService
{
    List<DateTime> ExpandOccurrences(CalendarEvent calendarEvent, DateTime rangeStart, DateTime rangeEnd);
}
