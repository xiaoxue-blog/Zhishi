using System.Collections.Generic;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Controls.Shapes;
using Zhishi.Services;
using Zhishi.ViewModels;
using Zhishi.Converters;

namespace Zhishi.Views;

public partial class SettingsView : UserControl
{
    private SettingsViewModel? _vm;
    private string? _selectedColor;
    private readonly List<Ellipse> _colorDots = new();
    private readonly List<Ellipse> _colorRings = new();

    private string? _selectedHolidayColor;
    private readonly List<Ellipse> _holidayColorDots = new();
    private readonly List<Ellipse> _holidayColorRings = new();

    private static readonly SolidColorBrush ChipBgLight = new(Color.Parse("#E5E5EA"));
    private static readonly SolidColorBrush ChipBgDark = new(Color.Parse("#3A3A3C"));

    private static bool IsDark =>
        Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark;
    private static SolidColorBrush ChipBg => IsDark ? ChipBgDark : ChipBgLight;

    public SettingsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        if (_vm != null) _vm.PropertyChanged -= OnVmPropertyChanged;
        _vm = DataContext as SettingsViewModel;
        if (_vm == null) return;
        _vm.PropertyChanged += OnVmPropertyChanged;

        AddCategoryBtn.Click += OnAddCategory;
        BuildColorPicker();
        RebuildChips();

        AddHolidayBtn.Click += OnAddHoliday;
        BuildHolidayColorPicker();
        RebuildHolidayChips();

        RebuildIconRow();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.Categories))
            RebuildChips();
        if (e.PropertyName == nameof(SettingsViewModel.CustomHolidays))
            RebuildHolidayChips();
        if (e.PropertyName == "CustomIconsChanged" || e.PropertyName == nameof(SettingsViewModel.AppIconIndex))
            RebuildIconRow();
    }

    private void OnAddCategory(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_vm == null) return;
        _vm.NewCategoryName = NewCategoryInput.Text ?? "";
        _vm.NewCategoryColor = _selectedColor;
        _vm.AddCategoryCommand.Execute(null);
        NewCategoryInput.Text = "";
        _selectedColor = null;
        _vm.NewCategoryColor = null;
        UpdateColorPickerStyles();
    }

    private void BuildColorPicker()
    {
        var panel = ColorPickerPanel;
        panel.Children.Clear();
        _colorDots.Clear();
        _colorRings.Clear();

        foreach (var hex in CategorySettings.CustomPalette)
        {
            var ring = new Ellipse
            {
                Width = 28,
                Height = 28,
                Stroke = new SolidColorBrush(Color.Parse(hex)),
                StrokeThickness = 0,
                Fill = new SolidColorBrush(Colors.Transparent),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };

            var dot = new Ellipse
            {
                Width = 20,
                Height = 20,
                Fill = new SolidColorBrush(Color.Parse(hex)),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
            };

            // Center the dot inside the ring using a Grid
            var container = new Grid
            {
                Width = 28,
                Height = 28,
                Margin = new Thickness(0, 0, 6, 0)
            };
            ring.Margin = new Thickness(0);
            dot.Margin = new Thickness(0);
            dot.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center;
            dot.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
            container.Children.Add(ring);
            container.Children.Add(dot);

            var color = hex;
            container.PointerPressed += (_, _) =>
            {
                _selectedColor = _selectedColor == color ? null : color;
                if (_vm != null) _vm.NewCategoryColor = _selectedColor;
                UpdateColorPickerStyles();
            };

            _colorDots.Add(dot);
            _colorRings.Add(ring);
            panel.Children.Add(container);
        }

        // Hint text
        var hint = new TextBlock
        {
            Text = "← 选颜色（不选则随机）",
            FontSize = 11,
            Opacity = 0.35,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 0, 0)
        };
        panel.Children.Add(hint);

        UpdateColorPickerStyles();
    }

    private void UpdateColorPickerStyles()
    {
        for (int i = 0; i < _colorDots.Count; i++)
        {
            var hex = CategorySettings.CustomPalette[i];
            var isSelected = _selectedColor == hex;

            _colorRings[i].StrokeThickness = isSelected ? 2 : 0;
        }
    }

    private void RebuildChips()
    {
        var panel = CategoryChipsPanel;
        panel.Children.Clear();
        if (_vm == null) return;

        var items = CategorySettings.Instance.AllItems;

        foreach (var item in items)
        {
            var chip = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Spacing = 2,
                Margin = new Thickness(0, 0, 8, 4)
            };

            // Color dot
            var colorDot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = new SolidColorBrush(Color.Parse(item.Color)),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };

            var labelContent = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Spacing = 6
            };
            labelContent.Children.Add(colorDot);
            labelContent.Children.Add(new TextBlock { Text = item.Name, FontSize = 12 });

            var label = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 5),
                Background = ChipBg,
                Child = labelContent
            };

            chip.Children.Add(label);

            if (!item.IsDefault)
            {
                var removeBtn = new Button
                {
                    Content = "×",
                    Padding = new Thickness(4, 2),
                    CornerRadius = new CornerRadius(8),
                    FontSize = 12,
                    Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                    Background = new SolidColorBrush(Colors.Transparent)
                };
                removeBtn.Click += (_, _) => _vm.RemoveCategoryCommand.Execute(item.Name);
                chip.Children.Add(removeBtn);
            }

            panel.Children.Add(chip);
        }

        AddCategoryBtn.IsEnabled = CategorySettings.Instance.CanAdd;
    }

    private void OnAddHoliday(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_vm == null) return;
        _vm.NewHolidayName = NewHolidayInput.Text ?? "";
        _vm.NewHolidayColor = _selectedHolidayColor;
        _vm.AddHolidayCommand.Execute(null);
        NewHolidayInput.Text = "";
        _selectedHolidayColor = null;
        _vm.NewHolidayColor = null;
        UpdateHolidayColorPickerStyles();
    }

    private void BuildHolidayColorPicker()
    {
        var panel = HolidayColorPickerPanel;
        panel.Children.Clear();
        _holidayColorDots.Clear();
        _holidayColorRings.Clear();

        foreach (var hex in CategorySettings.CustomPalette)
        {
            var ring = new Ellipse
            {
                Width = 28, Height = 28,
                Stroke = new SolidColorBrush(Color.Parse(hex)),
                StrokeThickness = 0,
                Fill = new SolidColorBrush(Colors.Transparent)
            };
            var dot = new Ellipse
            {
                Width = 20, Height = 20,
                Fill = new SolidColorBrush(Color.Parse(hex)),
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };
            var container = new Grid { Width = 28, Height = 28, Margin = new Thickness(0, 0, 6, 0) };
            container.Children.Add(ring);
            container.Children.Add(dot);

            var color = hex;
            container.PointerPressed += (_, _) =>
            {
                _selectedHolidayColor = _selectedHolidayColor == color ? null : color;
                if (_vm != null) _vm.NewHolidayColor = _selectedHolidayColor;
                UpdateHolidayColorPickerStyles();
            };

            _holidayColorDots.Add(dot);
            _holidayColorRings.Add(ring);
            panel.Children.Add(container);
        }

        var hint = new TextBlock
        {
            Text = "← 选颜色（不选则随机）",
            FontSize = 11, Opacity = 0.35,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 0, 0)
        };
        panel.Children.Add(hint);
        UpdateHolidayColorPickerStyles();
    }

    private void UpdateHolidayColorPickerStyles()
    {
        for (int i = 0; i < _holidayColorDots.Count; i++)
        {
            var hex = CategorySettings.CustomPalette[i];
            _holidayColorRings[i].StrokeThickness = _selectedHolidayColor == hex ? 2 : 0;
        }
    }

    private void RebuildHolidayChips()
    {
        var panel = HolidayChipsPanel;
        panel.Children.Clear();
        if (_vm == null) return;

        foreach (var item in CustomHolidaySettings.Instance.AllItems)
        {
            var chip = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Spacing = 2,
                Margin = new Thickness(0, 0, 8, 4)
            };

            var colorDot = new Ellipse
            {
                Width = 8, Height = 8,
                Fill = new SolidColorBrush(Color.Parse(item.Color)),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };

            var dateText = new TextBlock { Text = $"{item.Month}/{item.Day}", FontSize = 11, Opacity = 0.5, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            var nameText = new TextBlock { Text = item.Name, FontSize = 12 };

            var labelContent = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 4 };
            labelContent.Children.Add(colorDot);
            labelContent.Children.Add(dateText);
            labelContent.Children.Add(nameText);

            var label = new Border
            {
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 5),
                Background = ChipBg,
                Child = labelContent
            };

            chip.Children.Add(label);

            var removeBtn = new Button
            {
                Content = "×",
                Padding = new Thickness(4, 2),
                CornerRadius = new CornerRadius(8),
                FontSize = 12,
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Background = new SolidColorBrush(Colors.Transparent)
            };
            removeBtn.Click += (_, _) => _vm.RemoveHolidayCommand.Execute(item.Name);
            chip.Children.Add(removeBtn);

            panel.Children.Add(chip);
        }

        AddHolidayBtn.IsEnabled = CustomHolidaySettings.Instance.CanAdd;
    }

    private static readonly string[] BuiltInIconUris = { "avares://Zhishi/Assets/ZhishiLogo.png", "avares://Zhishi/Assets/logo01.png" };

    private void RebuildIconRow()
    {
        var panel = IconRowPanel;
        panel.Children.Clear();
        if (_vm == null) return;

        var selectedIndex = _vm.AppIconIndex;

        // Built-in icons (index 0, 1)
        for (int i = 0; i < BuiltInIconUris.Length; i++)
        {
            var index = i;
            var border = MakeIconBorder(selectedIndex == i, () => _vm.AppIconIndex = index);
            var inner = new Border { CornerRadius = new CornerRadius(14), ClipToBounds = true, Margin = new Thickness(4) };
            try
            {
                inner.Child = new Image
                {
                    Source = new Bitmap(Avalonia.Platform.AssetLoader.Open(new System.Uri(BuiltInIconUris[i]))),
                    Stretch = Stretch.Fill,
                    IsHitTestVisible = false
                };
            }
            catch { }
            border.Child = inner;
            panel.Children.Add(border);
        }

        // Custom icons (index 2, 3, 4)
        for (int slot = 0; slot < 3; slot++)
        {
            var preview = _vm.GetCustomIconPreview(slot);
            if (preview == null) break;

            var index = BuiltInIconUris.Length + slot;
            var border = MakeIconBorder(selectedIndex == index, () => _vm.AppIconIndex = index);
            var inner = new Border { CornerRadius = new CornerRadius(14), ClipToBounds = true, Margin = new Thickness(4) };
            inner.Child = new Image { Source = preview, Stretch = Stretch.Fill, IsHitTestVisible = false };
            border.Child = inner;

            // Delete button overlay
            var deleteBtn = new Border
            {
                Width = 18, Height = 18,
                CornerRadius = new CornerRadius(9),
                Background = new SolidColorBrush(Color.Parse("#CC000000")),
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
                Margin = new Thickness(0, -4, -4, 0),
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = new TextBlock
                {
                    Text = "×", FontSize = 12, Foreground = Brushes.White,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                    IsHitTestVisible = false
                }
            };
            var slotIndex = slot;
            deleteBtn.PointerPressed += (_, _) => _vm.DeleteCustomIconCommand.Execute(slotIndex);

            var wrapper = new Grid();
            wrapper.Children.Add(border);
            wrapper.Children.Add(deleteBtn);
            wrapper.Margin = new Thickness(4, 4, 4, 0);
            panel.Children.Add(wrapper);
        }

        // "+" button (if can add more)
        if (_vm.CanAddCustomIcon)
        {
            var plusBorder = new Border
            {
                Width = 72, Height = 72,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Colors.Transparent),
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            var plusInner = new Border
            {
                CornerRadius = new CornerRadius(14),
                ClipToBounds = true,
                Margin = new Thickness(4),
                Background = (IBrush?)Application.Current?.Resources["ListHoverBrush"]
            };
            plusInner.Child = new TextBlock
            {
                Text = "+", FontSize = 28, FontWeight = FontWeight.Light,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Opacity = 0.3, IsHitTestVisible = false
            };
            plusBorder.Child = plusInner;
            plusBorder.PointerPressed += (_, _) => _vm.PickCustomIconCommand.Execute(null);
            panel.Children.Add(plusBorder);
        }
    }

    private Border MakeIconBorder(bool isSelected, System.Action onSelect)
    {
        var border = new Border
        {
            Width = 72, Height = 72,
            CornerRadius = new CornerRadius(18),
            BorderThickness = isSelected ? new Thickness(2) : new Thickness(0),
            BorderBrush = new SolidColorBrush(Color.Parse("#007AFF")),
            Background = new SolidColorBrush(Colors.Transparent),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        border.PointerPressed += (_, _) => onSelect();
        return border;
    }
}
