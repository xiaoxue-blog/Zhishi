using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Styling;

namespace Zhishi.Converters;

/// <summary>
/// Helper to return theme-appropriate foreground colors.
/// </summary>
internal static class ThemeColors
{
    // Light theme text
    public static readonly SolidColorBrush PrimaryText = new(Color.Parse("#1D1D1F"));
    // Dark theme text
    public static readonly SolidColorBrush PrimaryTextDark = new(Color.Parse("#F5F5F7"));
    // Light theme secondary text
    public static readonly SolidColorBrush SecondaryText = new(Color.Parse("#86868B"));
    // Dark theme secondary text
    public static readonly SolidColorBrush SecondaryTextDark = new(Color.Parse("#98989D"));

    public static bool IsDark =>
        Application.Current?.ActualThemeVariant == ThemeVariant.Dark;

    public static SolidColorBrush TextPrimary => IsDark ? PrimaryTextDark : PrimaryText;
    public static SolidColorBrush TextSecondary => IsDark ? SecondaryTextDark : SecondaryText;

    // Segment control backgrounds
    public static SolidColorBrush SegmentBgSelected => new(Color.Parse("#007AFF"));
    public static SolidColorBrush SegmentBgUnselected => IsDark
        ? new SolidColorBrush(Color.Parse("#3A3A3C"))
        : new SolidColorBrush(Color.Parse("#E5E5EA"));

    // Selected item background for list-style controls
    public static SolidColorBrush SelectedBg => IsDark
        ? new SolidColorBrush(Color.Parse("#3A3A3C"))
        : new SolidColorBrush(Colors.White);

    public static SolidColorBrush SelectedFg => IsDark
        ? new SolidColorBrush(Color.Parse("#0A84FF"))
        : new SolidColorBrush(Color.Parse("#2D6BFF"));

    // Muted/secondary foreground for headers, lunar dates, etc.
    public static SolidColorBrush TextMuted => IsDark
        ? new SolidColorBrush(Color.Parse("#8E8E93"))
        : new SolidColorBrush(Color.Parse("#86868B"));

    // Dimmed foreground for non-current-month cells
    public static SolidColorBrush TextDimmed => IsDark
        ? new SolidColorBrush(Color.Parse("#636366"))
        : new SolidColorBrush(Color.Parse("#C7C7CC"));
}

public class BoolToOpacityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? 1.0 : (ThemeColors.IsDark ? 0.55 : 0.4);
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class BoolToFontWeightConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? FontWeight.Bold : FontWeight.Normal;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class ColorToBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string colorStr && Color.TryParse(colorStr, out var color))
            return new SolidColorBrush(color);
        return new SolidColorBrush(Color.Parse("#4A90D9"));
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class ColorToGradientConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string colorStr && Color.TryParse(colorStr, out var baseColor))
        {
            var lighter = new Color(baseColor.A,
                (byte)Math.Min(255, baseColor.R + 40),
                (byte)Math.Min(255, baseColor.G + 40),
                (byte)Math.Min(255, baseColor.B + 40));
            return new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(baseColor, 0),
                    new GradientStop(lighter, 1)
                }
            };
        }
        return new SolidColorBrush(Color.Parse("#4A90D9"));
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class TodayBackgroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? Color.Parse("#007AFF") : Color.Parse("#00000000");
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class TodayForegroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? new SolidColorBrush(Colors.White) : ThemeColors.TextPrimary;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class StringIsNotEmptyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string s && !string.IsNullOrEmpty(s);
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class CanDeleteCategoryConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int id && id > 4;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class CountToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int count && count > 0;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class EventStyleIsDotConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Zhishi.Services.AppSettings.Instance.EventDisplayStyle == Zhishi.Services.EventDisplayStyle.DotAndTitle;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class EventStyleIsBlockConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Zhishi.Services.AppSettings.Instance.EventDisplayStyle == Zhishi.Services.EventDisplayStyle.ColorBlock;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class DoubleToStarGridLengthConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double d && d > 0)
            return new Avalonia.Controls.GridLength(d, Avalonia.Controls.GridUnitType.Star);
        return new Avalonia.Controls.GridLength(0, Avalonia.Controls.GridUnitType.Star);
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class BoolToSegmentBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true
            ? ThemeColors.SegmentBgSelected
            : (ThemeColors.IsDark
                ? new SolidColorBrush(Color.Parse("#3A3A3C"))
                : new SolidColorBrush(Color.Parse("#E5E5EA")));
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class BoolToSegmentFgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? new SolidColorBrush(Colors.White) : ThemeColors.TextPrimary;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class BoolToInvertedSegmentBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true
            ? (ThemeColors.IsDark
                ? new SolidColorBrush(Color.Parse("#3A3A3C"))
                : new SolidColorBrush(Color.Parse("#E5E5EA")))
            : ThemeColors.SegmentBgSelected;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class BoolToInvertedSegmentFgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? ThemeColors.TextPrimary : new SolidColorBrush(Colors.White);
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class InvertBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is not true;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is not true;
}

public class BoolToSelectedBgConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? ThemeColors.SelectedBg : null;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class BoolToSelectedFgConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? ThemeColors.SelectedFg : ThemeColors.TextPrimary;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

public class TopToTranslateConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double top)
            return new Avalonia.Media.TranslateTransform(0, top);
        return new Avalonia.Media.TranslateTransform(0, 0);
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Returns true when FilterCategory is null (i.e. "全部" is selected).</summary>
public class FilterAllSelectedConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value == null;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Returns true when FilterCategory equals the ConverterParameter string.</summary>
public class FilterMatchConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string v && parameter is string p && v == p;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Background brush for filter chips: accent when selected, subtle when not.</summary>
public class FilterChipBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var selected = value is string v && parameter is string p && v == p;
        if (selected) return new SolidColorBrush(Color.Parse("#007AFF"));
        return ThemeColors.IsDark
            ? new SolidColorBrush(Color.Parse("#3A3A3C"))
            : new SolidColorBrush(Color.Parse("#E5E5EA"));
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Foreground brush for filter chips: white when selected, default text when not.</summary>
public class FilterChipFgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var selected = value is string v && parameter is string p && v == p;
        return selected ? new SolidColorBrush(Colors.White) : ThemeColors.TextPrimary;
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Background brush for "全部" chip: accent when nothing is selected.</summary>
public class FilterAllChipBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null) return new SolidColorBrush(Color.Parse("#007AFF"));
        return ThemeColors.IsDark
            ? new SolidColorBrush(Color.Parse("#3A3A3C"))
            : new SolidColorBrush(Color.Parse("#E5E5EA"));
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Foreground brush for "全部" chip: white when nothing is selected.</summary>
public class FilterAllChipFgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null) return new SolidColorBrush(Colors.White);
        return ThemeColors.TextPrimary;
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Returns large font for numeric days, smaller for text like "今天"/"已过".</summary>
public class BoolToDaysFontSizeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? 28.0 : 18.0;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Holiday label badge background: red tint for makeup workday, green tint for holiday.</summary>
public class HolidayLabelBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? Color.Parse("#FFE0E0") : Color.Parse("#D4EDDA");
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Holiday label badge foreground: red for makeup workday, green for holiday.</summary>
public class HolidayLabelFgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? Color.Parse("#D32F2F") : Color.Parse("#2E7D32");
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Returns 2px border when icon index == 0 (selected), 0px otherwise.</summary>
public class IconBorder0Converter : IValueConverter
{
    public static readonly IconBorder0Converter Instance = new();
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int i && i == 0 ? new Thickness(2) : new Thickness(0);
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Returns 2px border when icon index == 1 (selected), 0px otherwise.</summary>
public class IconBorder1Converter : IValueConverter
{
    public static readonly IconBorder1Converter Instance = new();
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int i && i == 1 ? new Thickness(2) : new Thickness(0);
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>Returns 2px border when icon index == 2 (custom, selected), 0px otherwise.</summary>
public class IconBorder2Converter : IValueConverter
{
    public static readonly IconBorder2Converter Instance = new();
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int i && i == 2 ? new Thickness(2) : new Thickness(0);
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotImplementedException();
}
