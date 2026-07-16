using Microsoft.EntityFrameworkCore;
using Zhishi.Core.Interfaces;
using Zhishi.Core.Models;

namespace Zhishi.Data.Repositories;

public class EventRepository : IEventRepository
{
    private readonly ZhishiDbContext _db;

    public EventRepository(ZhishiDbContext db)
    {
        _db = db;
    }

    public async Task<List<CalendarEvent>> GetAllAsync()
    {
        return await _db.Events
            .Include(e => e.Category)
            .Include(e => e.Tags)
            .Include(e => e.Reminders)
            .AsSplitQuery()
            .OrderByDescending(e => e.StartTime)
            .ToListAsync();
    }

    public async Task<CalendarEvent?> GetByIdAsync(int id)
    {
        return await _db.Events
            .Include(e => e.Category)
            .Include(e => e.Tags)
            .Include(e => e.Reminders)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<List<CalendarEvent>> GetByDateRangeAsync(DateTime start, DateTime end)
    {
        return await _db.Events
            .Include(e => e.Category)
            .Include(e => e.Tags)
            .Include(e => e.Reminders)
            .AsSplitQuery()
            .Where(e => e.StartTime <= end && (e.EndTime >= start || e.RecurrenceRule != null))
            .OrderBy(e => e.StartTime)
            .ToListAsync();
    }

    public async Task<List<CalendarEvent>> GetByCategoryIdAsync(int categoryId)
    {
        return await _db.Events
            .Include(e => e.Category)
            .Include(e => e.Tags)
            .Where(e => e.CategoryId == categoryId)
            .OrderByDescending(e => e.StartTime)
            .ToListAsync();
    }

    public async Task<CalendarEvent> AddAsync(CalendarEvent calendarEvent)
    {
        calendarEvent.CreatedAt = DateTime.UtcNow;
        calendarEvent.UpdatedAt = DateTime.UtcNow;
        _db.Events.Add(calendarEvent);
        await _db.SaveChangesAsync();
        return calendarEvent;
    }

    public async Task UpdateAsync(CalendarEvent calendarEvent)
    {
        calendarEvent.UpdatedAt = DateTime.UtcNow;
        // Entity is already tracked by DbContext from GetByIdAsync, just save changes
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await _db.Events.FindAsync(id);
        if (entity != null)
        {
            _db.Events.Remove(entity);
            await _db.SaveChangesAsync();
        }
    }
}
