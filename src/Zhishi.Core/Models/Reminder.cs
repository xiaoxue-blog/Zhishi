namespace Zhishi.Core.Models;

public class Reminder
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public CalendarEvent? Event { get; set; }
    public int MinutesBefore { get; set; }
    public bool IsTriggered { get; set; }
}
