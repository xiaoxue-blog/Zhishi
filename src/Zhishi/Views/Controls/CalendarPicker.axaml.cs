using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Zhishi.Views.Controls;

public partial class CalendarPicker : UserControl
{
    private DateTime _displayMonth;
    private bool _isOpen;

    private static readonly SolidColorBrush PrimaryBrush = new(Color.Parse("#007AFF"));
    private static readonly SolidColorBrush TodayBorderBrush = new(Color.Parse("#007AFF"));
    private static readonly SolidColorBrush NormalDayBrush = new(Color.Parse("#1C1C1E"));
    private static readonly SolidColorBrush NormalDayBrushDark = new(Color.Parse("#F5F5F7"));
    private static readonly SolidColorBrush OtherMonthBrush = new(Color.Parse("#8E8E93"));

    private static bool IsDark =>
        Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;

    private static IBrush NormalTextBrush => IsDark ? NormalDayBrushDark : NormalDayBrush;

    public static readonly StyledProperty<DateTime?> SelectedDateProperty =
        AvaloniaProperty.Register<CalendarPicker, DateTime?>(nameof(SelectedDate), defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<string> PlaceholderTextProperty =
        AvaloniaProperty.Register<CalendarPicker, string>(nameof(PlaceholderText), "选择日期");

    public DateTime? SelectedDate
    {
        get => GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public string PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public CalendarPicker()
    {
        InitializeComponent();
        _displayMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        UpdateButtonText();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedDateProperty)
        {
            UpdateButtonText();
            if (_isOpen)
                BuildCalendar();
        }
    }

    private void UpdateButtonText()
    {
        if (SelectedDate.HasValue)
        {
            DateText.Text = SelectedDate.Value.ToString("yyyy年M月d日");
            DateText.Opacity = 1;
        }
        else
        {
            DateText.Text = PlaceholderText;
            DateText.Opacity = 0.5;
        }
    }

    private void OnDateButtonClick(object? sender, RoutedEventArgs e)
    {
        _isOpen = !_isOpen;
        CalendarPanel.IsVisible = _isOpen;

        if (_isOpen)
        {
            if (SelectedDate.HasValue)
                _displayMonth = new DateTime(SelectedDate.Value.Year, SelectedDate.Value.Month, 1);
            else
                _displayMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            BuildCalendar();
        }
    }

    private void BuildCalendar()
    {
        DaysGrid.Children.Clear();
        DaysGrid.RowDefinitions.Clear();
        DaysGrid.ColumnDefinitions.Clear();

        for (int c = 0; c < 7; c++)
            DaysGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int r = 0; r < 6; r++)
            DaysGrid.RowDefinitions.Add(new RowDefinition(new GridLength(34)));

        var year = _displayMonth.Year;
        var month = _displayMonth.Month;
        HeaderText.Text = $"{year}年{month}月";

        var firstOfMonth = new DateTime(year, month, 1);
        int dayOfWeek = ((int)firstOfMonth.DayOfWeek + 6) % 7; // Monday = 0
        int daysInMonth = DateTime.DaysInMonth(year, month);

        int prevMonthDays = month > 1
            ? DateTime.DaysInMonth(year, month - 1)
            : DateTime.DaysInMonth(year - 1, 12);

        for (int i = 0; i < dayOfWeek; i++)
        {
            int day = prevMonthDays - dayOfWeek + 1 + i;
            AddDayCell(i, 0, day, true);
        }

        for (int day = 1; day <= daysInMonth; day++)
        {
            int pos = dayOfWeek + day - 1;
            int row = pos / 7;
            int col = pos % 7;
            var date = new DateTime(year, month, day);
            AddDayCell(col, row, day, false, date);
        }

        int totalCells = dayOfWeek + daysInMonth;
        int remaining = (totalCells % 7 == 0) ? 0 : 7 - (totalCells % 7);
        for (int i = 1; i <= remaining; i++)
        {
            int pos = totalCells + i - 1;
            int row = pos / 7;
            int col = pos % 7;
            AddDayCell(col, row, i, true);
        }
    }

    private void AddDayCell(int col, int row, int day, bool isOtherMonth, DateTime? date = null)
    {
        bool isSelected = date.HasValue && SelectedDate.HasValue && date.Value.Date == SelectedDate.Value.Date;
        bool isToday = date.HasValue && date.Value.Date == DateTime.Today;

        var btn = new Button
        {
            Content = new TextBlock
            {
                Text = day.ToString(),
                FontSize = 13,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Foreground = isSelected ? Brushes.White
                    : isOtherMonth ? OtherMonthBrush
                    : isToday ? PrimaryBrush
                    : NormalTextBrush
            },
            Width = 34,
            Height = 34,
            CornerRadius = new CornerRadius(17),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Cursor = isOtherMonth ? null : new Cursor(StandardCursorType.Hand),
            Padding = new Thickness(0),
            Tag = date,
            BorderThickness = isToday && !isSelected ? new Thickness(1.5) : new Thickness(0),
            BorderBrush = isToday && !isSelected ? TodayBorderBrush : null
        };

        btn.Classes.Add("flat");

        if (isSelected)
            btn.Background = PrimaryBrush;

        if (!isOtherMonth && date.HasValue)
        {
            var d = date.Value;
            btn.Click += (_, _) =>
            {
                SelectedDate = d;
                _isOpen = false;
                CalendarPanel.IsVisible = false;
            };
        }

        Grid.SetRow(btn, row);
        Grid.SetColumn(btn, col);
        DaysGrid.Children.Add(btn);
    }

    private void OnPrevMonthClick(object? sender, RoutedEventArgs e)
    {
        _displayMonth = _displayMonth.AddMonths(-1);
        BuildCalendar();
    }

    private void OnNextMonthClick(object? sender, RoutedEventArgs e)
    {
        _displayMonth = _displayMonth.AddMonths(1);
        BuildCalendar();
    }
}
