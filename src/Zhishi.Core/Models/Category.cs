namespace Zhishi.Core.Models;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#4A90D9";

    public ICollection<CalendarEvent> Events { get; set; } = new List<CalendarEvent>();
}
