namespace Zhishi.Core.Models;

/// <summary>
/// Category for countdowns and anniversaries (separate from calendar event Categories).
/// </summary>
public class EventCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#007AFF";
    public bool IsDefault { get; set; }
    public int SortOrder { get; set; }
}
