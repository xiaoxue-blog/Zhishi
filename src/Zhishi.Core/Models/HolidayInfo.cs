namespace Zhishi.Core.Models;

public class HolidayInfo
{
    public string Date { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsOffDay { get; set; }

    /// <summary>
    /// Display text for calendar cell.
    /// Holiday: only shown on first day of consecutive same-name period.
    /// Make-up workday on weekend: "班".
    /// Otherwise empty.
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
}
