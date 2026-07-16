namespace Zhishi.Core.Models;

public enum RecurrenceFrequency
{
    Daily,
    Weekly,
    Monthly,
    Yearly
}

public class RecurrenceRule
{
    public RecurrenceFrequency Frequency { get; set; }
    public int Interval { get; set; } = 1;
    public DayOfWeek[]? ByDay { get; set; }
    public int? ByMonthDay { get; set; }
    public int? ByMonth { get; set; }
    public int? Count { get; set; }
    public DateTime? Until { get; set; }

    public string ToRruleString()
    {
        var parts = new List<string>();
        parts.Add($"FREQ={Frequency.ToString().ToUpperInvariant()}");

        if (Interval > 1)
            parts.Add($"INTERVAL={Interval}");

        if (ByDay is { Length: > 0 })
        {
            var days = string.Join(",", ByDay.Select(DayToString));
            parts.Add($"BYDAY={days}");
        }

        if (ByMonthDay.HasValue)
            parts.Add($"BYMONTHDAY={ByMonthDay.Value}");

        if (ByMonth.HasValue)
            parts.Add($"BYMONTH={ByMonth.Value}");

        if (Count.HasValue)
            parts.Add($"COUNT={Count.Value}");

        if (Until.HasValue)
            parts.Add($"UNTIL={Until.Value:yyyyMMddTHHmmssZ}");

        return string.Join(";", parts);
    }

    public static RecurrenceRule Parse(string rrule)
    {
        var rule = new RecurrenceRule();
        var parts = rrule.Split(';', StringSplitOptions.RemoveEmptyEntries);

        foreach (var part in parts)
        {
            var kv = part.Split('=', 2);
            if (kv.Length != 2) continue;

            switch (kv[0].ToUpperInvariant())
            {
                case "FREQ":
                    rule.Frequency = Enum.Parse<RecurrenceFrequency>(kv[1], ignoreCase: true);
                    break;
                case "INTERVAL":
                    rule.Interval = int.Parse(kv[1]);
                    break;
                case "BYDAY":
                    rule.ByDay = kv[1].Split(',').Select(ParseDay).ToArray();
                    break;
                case "BYMONTHDAY":
                    rule.ByMonthDay = int.Parse(kv[1]);
                    break;
                case "BYMONTH":
                    rule.ByMonth = int.Parse(kv[1]);
                    break;
                case "COUNT":
                    rule.Count = int.Parse(kv[1]);
                    break;
                case "UNTIL":
                    rule.Until = DateTime.ParseExact(kv[1], "yyyyMMddTHHmmssZ",
                        System.Globalization.CultureInfo.InvariantCulture);
                    break;
            }
        }

        return rule;
    }

    private static string DayToString(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "MO",
        DayOfWeek.Tuesday => "TU",
        DayOfWeek.Wednesday => "WE",
        DayOfWeek.Thursday => "TH",
        DayOfWeek.Friday => "FR",
        DayOfWeek.Saturday => "SA",
        DayOfWeek.Sunday => "SU",
        _ => throw new ArgumentOutOfRangeException(nameof(day))
    };

    private static DayOfWeek ParseDay(string s) => s.Trim().ToUpperInvariant() switch
    {
        "MO" => DayOfWeek.Monday,
        "TU" => DayOfWeek.Tuesday,
        "WE" => DayOfWeek.Wednesday,
        "TH" => DayOfWeek.Thursday,
        "FR" => DayOfWeek.Friday,
        "SA" => DayOfWeek.Saturday,
        "SU" => DayOfWeek.Sunday,
        _ => throw new ArgumentException($"Unknown day: {s}")
    };
}
