namespace Zhishi.Core.Models;

public class CalendarEvent
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool IsAllDay { get; set; }
    public string? Location { get; set; }
    public string? Color { get; set; }
    public bool IsCountdown { get; set; }
    public bool IsAnniversary { get; set; }

    /// <summary>Category name from EventCategory system (birthday, work, etc.).</summary>
    public string? EventCategoryName { get; set; }

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    public string? RecurrenceRule { get; set; }
    public string? RecurrenceExceptionDates { get; set; }

    public int? ParentEventId { get; set; }
    public CalendarEvent? ParentEvent { get; set; }

    public ICollection<Tag> Tags { get; set; } = new List<Tag>();
    public ICollection<Reminder> Reminders { get; set; } = new List<Reminder>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
