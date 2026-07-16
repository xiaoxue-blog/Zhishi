using System;
using Avalonia;
using Avalonia.Controls;
using Zhishi.ViewModels;

namespace Zhishi.Views.Controls;

/// <summary>
/// Arranges timeline events with percentage-based horizontal positioning so
/// overlapping events sit side by side instead of stacking on top of each other.
///
/// Vertical placement (the <c>Top</c> offset) is still applied by each event's
/// own <c>RenderTransform</c> in XAML; this panel only owns the horizontal axis
/// (x + width) derived from <see cref="TimelineEventItem.Left"/> and
/// <see cref="TimelineEventItem.WidthPercent"/>. Each child's DataContext must be
/// a <see cref="TimelineEventItem"/>.
/// </summary>
public class OverlapTimelinePanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width;

        foreach (var child in Children)
        {
            if (child.DataContext is TimelineEventItem item)
            {
                var childWidth = Math.Max(0, width * item.WidthPercent);
                child.Measure(new Size(childWidth, availableSize.Height));
            }
            else
            {
                child.Measure(availableSize);
            }
        }

        // Height is driven by the container's MinHeight; don't demand extra.
        return new Size(width, 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            if (child.DataContext is TimelineEventItem item)
            {
                var x = finalSize.Width * item.Left;
                var childWidth = Math.Max(0, finalSize.Width * item.WidthPercent);
                // y = 0: the vertical Top offset is applied via RenderTransform in XAML.
                child.Arrange(new Rect(x, 0, childWidth, finalSize.Height));
                // Rightmost cascaded card sits on top so its title stays readable.
                child.ZIndex = item.StackIndex;
            }
            else
            {
                child.Arrange(new Rect(finalSize));
            }
        }

        return finalSize;
    }
}
