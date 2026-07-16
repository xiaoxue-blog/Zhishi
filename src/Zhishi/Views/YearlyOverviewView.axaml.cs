using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Zhishi.Services;
using Zhishi.ViewModels;

namespace Zhishi.Views;

public partial class YearlyOverviewView : UserControl
{
    public YearlyOverviewView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private YearlyOverviewViewModel? _vm;

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        if (_vm != null)
        {
            _vm.PropertyChanged -= OnVmPropertyChanged;
            if (_vm.FilterCategories is INotifyCollectionChanged nc)
                nc.CollectionChanged -= OnCategoriesChanged;
        }

        _vm = DataContext as YearlyOverviewViewModel;
        if (_vm == null) return;

        _vm.PropertyChanged += OnVmPropertyChanged;
        if (_vm.FilterCategories is INotifyCollectionChanged nc2)
            nc2.CollectionChanged += OnCategoriesChanged;

        RebuildChips();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(YearlyOverviewViewModel.FilterCategory))
            UpdateChipStyles();
        else if (e.PropertyName == nameof(YearlyOverviewViewModel.FilterCategories))
            RebuildChips();
    }

    private void OnCategoriesChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => RebuildChips();

    private void RebuildChips()
    {
        var panel = FilterChipsPanel;
        panel.Children.Clear();
        if (_vm == null) return;

        foreach (var cat in _vm.FilterCategories)
        {
            var color = GetChipColor(cat);
            var hasColorDot = color != null && cat != "倒计时" && cat != "纪念日";

            StackPanel content;
            if (hasColorDot)
            {
                var dot = new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = new SolidColorBrush(Color.Parse(color!)),
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
                };
                content = new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    Spacing = 6
                };
                content.Children.Add(dot);
                content.Children.Add(new TextBlock { Text = cat, FontSize = 12 });
            }
            else
            {
                content = new StackPanel
                {
                    Orientation = Avalonia.Layout.Orientation.Horizontal,
                    Spacing = 6
                };
                content.Children.Add(new TextBlock { Text = cat, FontSize = 12 });
            }

            var btn = new Button
            {
                Content = content,
                Padding = new Thickness(12, 6),
                CornerRadius = new CornerRadius(8),
                FontSize = 12,
                Margin = new Thickness(0, 0, 8, 0),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                Tag = cat
            };
            btn.Click += (s, e) => _vm.SetFilterCommand.Execute(cat);
            btn.PointerEntered += OnChipPointerEntered;
            btn.PointerExited += OnChipPointerExited;
            panel.Children.Add(btn);
        }

        UpdateChipStyles();
    }

    private static string? GetChipColor(string cat)
    {
        if (cat == "倒计时" || cat == "纪念日") return null;
        var color = CategorySettings.Instance.GetColor(cat);
        return string.IsNullOrEmpty(color) ? null : color;
    }

    private static readonly SolidColorBrush HoverBg = new(Color.Parse("#007AFF"));
    private static readonly SolidColorBrush HoverFg = new(Colors.White);

    private void OnChipPointerEntered(object? sender, Avalonia.Input.PointerEventArgs e)
    {
        if (sender is not Button btn) return;
        if (btn.Tag is string tag && _vm?.FilterCategory == tag) return;
        btn.Background = HoverBg;
        btn.Foreground = HoverFg;
    }

    private void OnChipPointerExited(object? sender, Avalonia.Input.PointerEventArgs e)
    {
        if (sender is not Button btn) return;
        if (btn.Tag is string tag && _vm?.FilterCategory == tag) return;
        UpdateChipStyles();
    }

    private void UpdateChipStyles()
    {
        if (_vm == null) return;
        var isDark = Avalonia.Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
        var selectedBg = new SolidColorBrush(Color.Parse("#007AFF"));
        var selectedFg = new SolidColorBrush(Colors.White);
        var unselectedBg = new SolidColorBrush(Color.Parse(isDark ? "#3A3A3C" : "#E5E5EA"));
        var unselectedFg = new SolidColorBrush(Color.Parse(isDark ? "#F5F5F7" : "#1D1D1F"));

        foreach (var child in FilterChipsPanel.Children)
        {
            if (child is Button btn)
            {
                var isSelected = btn.Tag is string tag && tag == _vm.FilterCategory;
                btn.Background = isSelected ? selectedBg : unselectedBg;
                btn.Foreground = isSelected ? selectedFg : unselectedFg;
            }
        }
    }
}
