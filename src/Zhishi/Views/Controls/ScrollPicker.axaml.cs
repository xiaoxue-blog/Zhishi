using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Zhishi.Views.Controls;

public partial class ScrollPicker : UserControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<ScrollPicker, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<ScrollPicker, object?>(nameof(SelectedItem),
            defaultBindingMode: BindingMode.TwoWay);

    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    private readonly ObservableCollection<PickerItem> _items = new();
    private ScrollViewer? _scroller;
    private int _spacerCount;
    private const int ItemH = 34;

    public ScrollPicker()
    {
        InitializeComponent();

        ItemsHost.ItemsSource = _items;

        // Build items from DataTemplate in code (no XAML DataTemplate, full control)
        ItemsHost.ItemTemplate = new FuncDataTemplate<PickerItem>((item, _) => BuildItem(item));

        ItemsSourceProperty.Changed.AddClassHandler<ScrollPicker>((x, _) => x.RebuildItems());
        SelectedItemProperty.Changed.AddClassHandler<ScrollPicker>((x, _) => x.SyncFromSelected());

        Scroller.PointerWheelChanged += OnWheel;
    }

    private Control BuildItem(PickerItem item)
    {
        var border = new Border
        {
            Height = ItemH,
            Background = Brushes.Transparent,
            Padding = new Thickness(8, 0),
        };

        var tb = new TextBlock
        {
            Text = item.Display,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontSize = 17,
            FontWeight = FontWeight.Medium,
        };

        border.Child = tb;

        border.Tapped += (_, _) =>
        {
            if (item.Value is not null)
                SelectedItem = item.Value;
        };

        return border;
    }

    private void RebuildItems()
    {
        if (ItemsSource is not IEnumerable source) return;

        var values = source.Cast<object>().ToList();
        _spacerCount = Math.Max(2, (int)(Bounds.Height > 0 ? Bounds.Height : 148) / 2 / ItemH);

        _items.Clear();
        for (int i = 0; i < _spacerCount; i++) _items.Add(PickerItem.Spacer);
        foreach (var v in values) _items.Add(new PickerItem { Value = v, Display = v.ToString()! });
        for (int i = 0; i < _spacerCount; i++) _items.Add(PickerItem.Spacer);

        SyncFromSelected();
    }

    private void SyncFromSelected()
    {
        // Center the scroll position on the currently selected item.
        if (SelectedItem is not null)
            CenterOn(SelectedItem);
    }

    private void CenterOn(object? target)
    {
        if (target is null) return;

        _scroller ??= Scroller;
        if (_scroller is null) return;

        var idx = FindRealIndex(target);
        if (idx < 0) return;

        var viewH = _scroller.Viewport.Height;
        if (viewH <= 0)
        {
            // Layout incomplete — retry after layout
            Dispatcher.UIThread.Post(() => CenterOn(target), DispatcherPriority.Background);
            return;
        }

        var targetOffset = idx * ItemH - (viewH - ItemH) / 2;
        _scroller.Offset = new Vector(0, Math.Max(0, targetOffset));
    }

    private int FindRealIndex(object? value)
    {
        for (int i = 0; i < _items.Count; i++)
            if (_items[i].Value is not null && Equals(_items[i].Value, value))
                return i;
        return -1;
    }

    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        e.Handled = true;
        if (_items.Count == 0) return;

        var sel = SelectedItem;
        var cur = sel is not null ? FindRealIndex(sel) : _spacerCount;
        if (cur < 0) cur = _spacerCount;

        var nxt = Math.Clamp(cur + (e.Delta.Y > 0 ? -1 : 1), _spacerCount, _items.Count - _spacerCount - 1);
        var newVal = _items[nxt].Value;
        if (newVal is not null)
            SelectedItem = newVal;
    }
}

/// <summary>Data item for ScrollPicker. Spacers have Value = null.</summary>
public class PickerItem
{
    public object? Value { get; set; }
    public string Display { get; set; } = string.Empty;

    public static PickerItem Spacer => new() { Value = null, Display = string.Empty };
}
