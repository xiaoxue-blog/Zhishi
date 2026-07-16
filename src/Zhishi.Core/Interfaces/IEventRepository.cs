using Zhishi.Core.Models;

namespace Zhishi.Core.Interfaces;

public interface IEventRepository
{
    Task<List<CalendarEvent>> GetAllAsync();
    Task<CalendarEvent?> GetByIdAsync(int id);
    Task<List<CalendarEvent>> GetByDateRangeAsync(DateTime start, DateTime end);
    Task<List<CalendarEvent>> GetByCategoryIdAsync(int categoryId);
    Task<CalendarEvent> AddAsync(CalendarEvent calendarEvent);
    Task UpdateAsync(CalendarEvent calendarEvent);
    Task DeleteAsync(int id);
}
