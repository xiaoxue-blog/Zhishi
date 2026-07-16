using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Zhishi.Views.Controls;

public partial class TimePickerPopup : UserControl
{
    private bool _isOpen;
    private bool _syncing;

    public static readonly StyledProperty<TimeSpan?> SelectedTimeProperty =
        AvaloniaProperty.Register<TimePickerPopup, TimeSpan?>(nameof(SelectedTime), defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public TimeSpan? SelectedTime
    {
        get => GetValue(SelectedTimeProperty);
        set => SetValue(SelectedTimeProperty, value);
    }

    private static readonly List<int> Hours = Enumerable.Range(0, 24).ToList();
    private static readonly List<int> Minutes = new() { 0, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55 };

    public TimePickerPopup()
    {
        InitializeComponent();

        HourPicker.ItemsSource = Hours;
        MinutePicker.ItemsSource = Minutes;

        HourPicker.SelectedItem = 9;
        MinutePicker.SelectedItem = 0;

        HourPicker.PropertyChanged += OnPickerChanged;
        MinutePicker.PropertyChanged += OnPickerChanged;

        UpdateButtonText();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedTimeProperty && !_syncing)
        {
            SyncPickersFromValue();
            UpdateButtonText();
        }
    }

    private void SyncPickersFromValue()
    {
        if (SelectedTime.HasValue)
        {
            _syncing = true;
            HourPicker.SelectedItem = SelectedTime.Value.Hours;
            var rounded = (SelectedTime.Value.Minutes / 5) * 5;
            MinutePicker.SelectedItem = rounded;
            _syncing = false;
        }
    }

    private void OnPickerChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != ScrollPicker.SelectedItemProperty) return;
        if (_syncing) return;

        if (HourPicker.SelectedItem is int h && MinutePicker.SelectedItem is int m)
        {
            SelectedTime = new TimeSpan(h, m, 0);
        }
    }

    private void UpdateButtonText()
    {
        if (SelectedTime.HasValue)
        {
            TimeText.Text = $"{SelectedTime.Value.Hours:D2}:{SelectedTime.Value.Minutes:D2}";
            TimeText.Opacity = 1;
        }
        else
        {
            TimeText.Text = "选择时间";
            TimeText.Opacity = 0.5;
        }
    }

    private void OnTimeButtonClick(object? sender, RoutedEventArgs e)
    {
        _isOpen = !_isOpen;
        TimePanel.IsVisible = _isOpen;

        if (_isOpen)
        {
            var time = SelectedTime;
            // Delay sync until after the panel is laid out and visible
            Dispatcher.UIThread.Post(() =>
            {
                if (time.HasValue)
                {
                    _syncing = true;
                    HourPicker.SelectedItem = time.Value.Hours;
                    _syncing = false;
                }
            }, DispatcherPriority.Loaded);

            Dispatcher.UIThread.Post(() =>
            {
                if (time.HasValue)
                {
                    _syncing = true;
                    var rounded = (time.Value.Minutes / 5) * 5;
                    MinutePicker.SelectedItem = rounded;
                    _syncing = false;
                }
            }, DispatcherPriority.Render);
        }
    }

    private void OnConfirmClick(object? sender, RoutedEventArgs e)
    {
        _isOpen = false;
        TimePanel.IsVisible = false;
    }
}
