using System;
using Avalonia;
using Avalonia.Controls;

namespace Zhishi.Views.Controls;

public class TimelinePanel : Canvas
{
    public static readonly StyledProperty<double> HourHeightProperty =
        AvaloniaProperty.Register<TimelinePanel, double>(nameof(HourHeight), 60.0);

    public static readonly StyledProperty<double> StartHourProperty =
        AvaloniaProperty.Register<TimelinePanel, double>(nameof(StartHour), 0.0);

    public static readonly StyledProperty<double> EndHourProperty =
        AvaloniaProperty.Register<TimelinePanel, double>(nameof(EndHour), 24.0);

    public double HourHeight
    {
        get => GetValue(HourHeightProperty);
        set => SetValue(HourHeightProperty, value);
    }

    public double StartHour
    {
        get => GetValue(StartHourProperty);
        set => SetValue(StartHourProperty, value);
    }

    public double EndHour
    {
        get => GetValue(EndHourProperty);
        set => SetValue(EndHourProperty, value);
    }

    public double TotalHeight => (EndHour - StartHour) * HourHeight;

    public double TimeToY(DateTime time)
    {
        var minutes = time.Hour * 60 + time.Minute;
        return (minutes / 60.0 - StartHour) * HourHeight;
    }

    public DateTime YToTime(double y)
    {
        var hours = y / HourHeight + StartHour;
        var h = (int)hours;
        var m = (int)((hours - h) * 60);
        // Snap to 15-minute intervals
        m = (m / 15) * 15;
        return DateTime.Today.AddHours(h).AddMinutes(m);
    }
}
