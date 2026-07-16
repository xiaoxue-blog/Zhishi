using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace Zhishi.Views.Controls;

public partial class TimelineHoursGrid : UserControl
{
    public TimelineHoursGrid()
    {
        InitializeComponent();
        BuildHourLines();
        ActualThemeVariantChanged += (_, _) => BuildHourLines();
    }

    private void BuildHourLines()
    {
        var panel = this.FindControl<StackPanel>("HourLines");
        if (panel == null) return;

        var isDark = ActualThemeVariant == ThemeVariant.Dark;
        var labelColor = isDark ? Color.Parse("#98989D") : Color.Parse("#888888");
        var lineColor = isDark ? Color.Parse("#2C2C2E") : Color.Parse("#E0E0E0");

        panel.Children.Clear();
        var hourHeight = 60.0;

        for (int h = 6; h <= 23; h++)
        {
            var row = new Grid
            {
                Height = hourHeight,
                ColumnDefinitions = new ColumnDefinitions("52,*")
            };

            var label = new TextBlock
            {
                Text = $"{h:D2}:00",
                FontSize = 11,
                Foreground = new SolidColorBrush(labelColor),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
                Margin = new Thickness(4, 0, 8, 0)
            };
            Grid.SetColumn(label, 0);
            row.Children.Add(label);

            var line = new Border
            {
                Height = 0.5,
                Background = new SolidColorBrush(lineColor),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top
            };
            Grid.SetColumn(line, 1);
            row.Children.Add(line);

            panel.Children.Add(row);
        }
    }
}
