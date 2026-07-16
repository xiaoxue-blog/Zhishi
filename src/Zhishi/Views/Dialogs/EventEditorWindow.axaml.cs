using System.Collections.Generic;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Zhishi.Services;
using Zhishi.ViewModels;

namespace Zhishi.Views.Dialogs;

public partial class EventEditorWindow : Window
{
    private EventEditorViewModel? _vm;
    private readonly List<Ellipse> _colorDots = new();
    private readonly List<Ellipse> _colorRings = new();

    private static readonly SolidColorBrush SelectedBg = new(Color.Parse("#007AFF"));
    private static readonly SolidColorBrush UnselectedBgLight = new(Color.Parse("#E5E5EA"));
    private static readonly SolidColorBrush UnselectedBgDark = new(Color.Parse("#3A3A3C"));
    private static readonly SolidColorBrush TextLight = new(Color.Parse("#1D1D1F"));
    private static readonly SolidColorBrush TextDark = new(Color.Parse("#F5F5F7"));
    private static readonly SolidColorBrush HoverBg = new(Color.Parse("#D1D1D6"));
    private static readonly SolidColorBrush HoverBgDark = new(Color.Parse("#48484A"));

    private static bool IsDark =>
        Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
    private static SolidColorBrush UnselectedBg => IsDark ? UnselectedBgDark : UnselectedBgLight;
    private static SolidColorBrush TextPrimary => IsDark ? TextDark : TextLight;
    private static SolidColorBrush HoverChipBg => IsDark ? HoverBgDark : HoverBg;

    public EventEditorWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        if (_vm != null) _vm.PropertyChanged -= OnVmPropertyChanged;
        _vm = DataContext as EventEditorViewModel;
        if (_vm == null) return;
        _vm.PropertyChanged += OnVmPropertyChanged;
        RebuildChips();
        BuildColorPicker();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EventEditorViewModel.SelectedCategoryName))
            UpdateChipStyles();
        else if (e.PropertyName == nameof(EventEditorViewModel.CategoryItems))
            RebuildChips();
        else if (e.PropertyName == nameof(EventEditorViewModel.CustomColor))
            UpdateColorPickerStyles();
    }

    private void RebuildChips()
    {
        var panel = CategoryChipsPanel;
        panel.Children.Clear();
        if (_vm == null) return;

        foreach (var item in _vm.CategoryItems)
        {
            var dot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = new SolidColorBrush(Color.Parse(item.Color)),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };

            var textBlock = new TextBlock { Text = item.Name, FontSize = 12 };

            var content = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Spacing = 6
            };
            content.Children.Add(dot);
            content.Children.Add(textBlock);

            var chip = new Border
            {
                Child = content,
                Tag = item.Name,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 6),
                Margin = new Thickness(0, 0, 8, 4),
                Cursor = new Cursor(StandardCursorType.Hand),
                Background = UnselectedBg
            };

            var name = item.Name;
            chip.PointerPressed += (_, _) => _vm.SelectCategoryCommand.Execute(name);
            chip.PointerEntered += (_, _) =>
            {
                if (_vm.SelectedCategoryName != name)
                    chip.Background = HoverChipBg;
            };
            chip.PointerExited += (_, _) =>
            {
                if (_vm.SelectedCategoryName != name)
                    chip.Background = UnselectedBg;
            };

            panel.Children.Add(chip);
        }

        UpdateChipStyles();
    }

    private void UpdateChipStyles()
    {
        if (_vm == null) return;
        foreach (var child in CategoryChipsPanel.Children)
        {
            if (child is Border chip && chip.Tag is string name)
            {
                var selected = name == _vm.SelectedCategoryName;
                if (selected)
                {
                    chip.Background = SelectedBg;
                    if (chip.Child is StackPanel sp)
                    {
                        foreach (var c in sp.Children)
                        {
                            if (c is TextBlock tb)
                                tb.Foreground = new SolidColorBrush(Colors.White);
                        }
                    }
                }
                else
                {
                    chip.Background = UnselectedBg;
                    if (chip.Child is StackPanel sp)
                    {
                        foreach (var c in sp.Children)
                        {
                            if (c is TextBlock tb)
                                tb.Foreground = TextPrimary;
                        }
                    }
                }
            }
        }
    }

    private void BuildColorPicker()
    {
        var panel = ColorPickerPanel;
        panel.Children.Clear();
        _colorDots.Clear();
        _colorRings.Clear();

        if (_vm == null) return;

        foreach (var hex in _vm.PresetColors)
        {
            var ring = new Ellipse
            {
                Width = 28,
                Height = 28,
                Stroke = new SolidColorBrush(Color.Parse(hex)),
                StrokeThickness = 0,
                Fill = new SolidColorBrush(Colors.Transparent)
            };

            var dot = new Ellipse
            {
                Width = 20,
                Height = 20,
                Fill = new SolidColorBrush(Color.Parse(hex)),
                Cursor = new Cursor(StandardCursorType.Hand),
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };

            var container = new Grid
            {
                Width = 28,
                Height = 28,
                Margin = new Thickness(0, 0, 6, 6)
            };
            container.Children.Add(ring);
            container.Children.Add(dot);

            var color = hex;
            container.PointerPressed += (_, _) =>
            {
                _vm?.SelectColorCommand.Execute(color);
            };

            _colorDots.Add(dot);
            _colorRings.Add(ring);
            panel.Children.Add(container);
        }

        UpdateColorPickerStyles();
    }

    private void UpdateColorPickerStyles()
    {
        if (_vm == null) return;

        for (int i = 0; i < _colorDots.Count && i < _vm.PresetColors.Count; i++)
        {
            var hex = _vm.PresetColors[i];
            var isSelected = _vm.CustomColor == hex;
            _colorRings[i].StrokeThickness = isSelected ? 2 : 0;
        }
    }
}
