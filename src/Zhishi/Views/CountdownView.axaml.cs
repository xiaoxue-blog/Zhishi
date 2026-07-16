using System.Collections.Generic;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Zhishi.Services;
using Zhishi.ViewModels;

namespace Zhishi.Views;

public partial class CountdownView : UserControl
{
    private CountdownViewModel? _vm;

    private static readonly SolidColorBrush SelectedBg = new(Color.Parse("#007AFF"));
    private static readonly SolidColorBrush SelectedFg = new(Colors.White);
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

    public CountdownView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        if (_vm != null) _vm.PropertyChanged -= OnVmPropertyChanged;
        _vm = DataContext as CountdownViewModel;
        if (_vm == null) return;
        _vm.PropertyChanged += OnVmPropertyChanged;
        RebuildAll();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CountdownViewModel.NewCategory)
            or nameof(CountdownViewModel.FilterCategory))
            UpdateSelections();
        else if (e.PropertyName == nameof(CountdownViewModel.Categories))
            RebuildAll();
    }

    private void RebuildAll()
    {
        RebuildFormChips();
        RebuildFilterChips();
    }

    private void RebuildFormChips()
    {
        var panel = FormCategoryPanel;
        panel.Children.Clear();
        if (_vm == null) return;

        foreach (var cat in _vm.Categories)
        {
            var chip = MakeChip(cat);
            chip.PointerPressed += (_, _) => _vm.SelectCategoryCommand.Execute(cat);
            panel.Children.Add(chip);
        }
        UpdateFormChipStyles();
    }

    private void RebuildFilterChips()
    {
        var panel = FilterChipsPanel;
        panel.Children.Clear();
        if (_vm == null) return;

        var allChip = MakeChip("全部", null);
        ((ChipData)allChip.Tag!).Name = "__all__";
        allChip.PointerPressed += (_, _) => _vm.SetFilterCommand.Execute(null);
        panel.Children.Add(allChip);

        foreach (var cat in _vm.Categories)
        {
            var chip = MakeChip(cat);
            chip.PointerPressed += (_, _) => _vm.SetFilterCommand.Execute(cat);
            panel.Children.Add(chip);
        }
        UpdateFilterChipStyles();
    }

    private void UpdateSelections()
    {
        UpdateFormChipStyles();
        UpdateFilterChipStyles();
    }

    private void UpdateFormChipStyles()
    {
        if (_vm == null) return;
        foreach (var child in FormCategoryPanel.Children)
        {
            if (child is Border chip && chip.Tag is ChipData data)
            {
                var selected = data.Name == _vm.NewCategory;
                data.IsSelected = selected;
                ApplyChipStyle(chip, data);
            }
        }
    }

    private void UpdateFilterChipStyles()
    {
        if (_vm == null) return;
        foreach (var child in FilterChipsPanel.Children)
        {
            if (child is not Border chip || chip.Tag is not ChipData data) continue;
            bool selected;
            if (data.Name == "__all__")
                selected = _vm.FilterCategory == null;
            else
                selected = data.Name == _vm.FilterCategory;

            data.IsSelected = selected;
            ApplyChipStyle(chip, data);
        }
    }

    private static void ApplyChipStyle(Border chip, ChipData data)
    {
        if (data.IsSelected)
        {
            chip.Background = SelectedBg;
            data.TextBlock.Foreground = new SolidColorBrush(Colors.White);
        }
        else
        {
            chip.Background = UnselectedBg;
            data.TextBlock.Foreground = TextPrimary;
        }
    }

    private Border MakeChip(string text, string? colorOverride = null)
    {
        var color = colorOverride ?? CategorySettings.Instance.GetColor(text);
        var hasColor = colorOverride == null && !string.IsNullOrEmpty(color) && text != "全部";

        Ellipse? colorDot = null;
        var content = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = 6
        };

        if (hasColor)
        {
            colorDot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = new SolidColorBrush(Color.Parse(color!)),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            content.Children.Add(colorDot);
        }

        var textBlock = new TextBlock { Text = text, FontSize = 12 };
        content.Children.Add(textBlock);

        var data = new ChipData { Name = text, ColorDot = colorDot, TextBlock = textBlock };

        var chip = new Border
        {
            Child = content,
            Tag = data,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 6),
            Margin = new Thickness(0, 0, 8, 4),
            Cursor = new Cursor(StandardCursorType.Hand),
            Background = UnselectedBg
        };

        chip.PointerEntered += (_, _) =>
        {
            if (!data.IsSelected)
                chip.Background = HoverChipBg;
        };
        chip.PointerExited += (_, _) =>
        {
            if (!data.IsSelected)
                chip.Background = UnselectedBg;
        };

        return chip;
    }

    private class ChipData
    {
        public string Name { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
        public Ellipse? ColorDot { get; set; }
        public TextBlock TextBlock { get; set; } = null!;
    }
}
