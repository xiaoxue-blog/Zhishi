using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Zhishi.ViewModels;

namespace Zhishi.Views;

public partial class CalendarView : UserControl
{
    public CalendarView()
    {
        InitializeComponent();
    }

    private void DayCell_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border { DataContext: CalendarDayCell cell }
            && DataContext is CalendarViewModel vm)
        {
            vm.CreateEventAt9Command.Execute(cell.Date);
        }
    }

    // Close the day-detail popup only when the dimmed backdrop itself is tapped,
    // not when a tap bubbles up from the card or its contents.
    private void DayDetailBackdrop_Tapped(object? sender, TappedEventArgs e)
    {
        if (ReferenceEquals(e.Source, sender)
            && DataContext is CalendarViewModel vm)
        {
            vm.CloseDayDetailCommand.Execute(null);
        }
    }

    // Dynamically adjust visible event count based on cell height.
    private void EventList_SizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (sender is not ItemsControl { DataContext: CalendarDayCell cell })
            return;

        const double eventChipHeight = 24; // Approximate height per event chip (margin included)
        const double moreButtonHeight = 22; // "+N more" button height
        const double minCellHeight = 40; // Safety margin

        var availableHeight = e.NewSize.Height;
        if (availableHeight < minCellHeight)
            return; // Too small, skip adjustment

        // Calculate how many event chips fit, reserving space for the "+N" button if needed.
        var maxVisible = (int)Math.Floor((availableHeight - moreButtonHeight) / eventChipHeight);
        maxVisible = Math.Clamp(maxVisible, 1, 5); // Min 1, max 5

        // Only refresh if the calculated max differs from current visible count.
        if (cell.VisibleEvents.Count != maxVisible || cell.HasMore)
        {
            cell.RefreshVisible(maxVisible);
        }
    }

    private void TimelineEvent_Tapped(object? sender, TappedEventArgs e)
    {
        if (sender is Border { DataContext: TimelineEventItem item }
            && DataContext is CalendarViewModel vm)
        {
            vm.EditEventCommand.Execute(item.EventId);
        }
    }

    private void TimelineEventEdit_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: TimelineEventItem item }
            && DataContext is CalendarViewModel vm)
        {
            vm.EditEventCommand.Execute(item.EventId);
        }
    }

    private void TimelineEventDelete_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: TimelineEventItem item }
            && DataContext is CalendarViewModel vm)
        {
            vm.DeleteEventCommand.Execute(item.EventId);
        }
    }
}
