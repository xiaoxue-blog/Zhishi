namespace Zhishi.Core.Models;

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<CalendarEvent> Events { get; set; } = new List<CalendarEvent>();
}
