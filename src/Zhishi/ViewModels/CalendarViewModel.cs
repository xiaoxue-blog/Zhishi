using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Zhishi.Core.Interfaces;
using Zhishi.Core.Models;
using Zhishi.Core.Services;
using Zhishi.Services;

namespace Zhishi.ViewModels;

public enum CalendarViewMode
{
    Month,
    Week,
    Day
}

public class TimelineEventItem
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Color { get; set; } = "#4A90D9";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public double Top { get; set; }
    public double Height { get; set; }
    public double Left { get; set; }
    public double WidthPercent { get; set; } = 1.0;
    // Stacking order for overlapping events: higher index sits on top (rightmost card).
    public int StackIndex { get; set; }
    public string TimeText => $"{StartTime:HH:mm} - {EndTime:HH:mm}";
    public bool IsRecurring { get; set; }
    public bool IsCountdown { get; set; }
    public bool IsAnniversary { get; set; }
    public bool HasSpecialIcon => IsCountdown || IsAnniversary;
    public string DisplayTitle => IsRecurring && !IsCountdown && !IsAnniversary ? $"↻ {Title}" : Title;
    public string? CategoryName { get; set; }
    public string? CategoryColor { get; set; }
    public string? Location { get; set; }
    public string? Description { get; set; }

    // Use Thickness for positioning: Left=0, Top=time offset, Right=0, Bottom=0
    public Avalonia.Thickness TopMargin => new(0, Top, 0, 0);

    public double LeftStar => Left * 100;
    public double WidthStar => WidthPercent * 100;
    public double RightStar => Math.Max(0, (1.0 - Left - WidthPercent) * 100);
}

public partial class CalendarDayCell : ObservableObject
{
    // Default max visible events (used as fallback before dynamic measurement).
    public const int DefaultMaxVisibleEvents = 2;

    public DateTime Date { get; set; }
    public int Day => Date.Day;
    public bool IsCurrentMonth { get; set; }
    public bool IsToday { get; set; }
    public string LunarDate => LunarCalendarService.GetLunarDayShort(Date);

    private bool _showLunarCalendar = true;
    public bool ShowLunarCalendar
    {
        get => _showLunarCalendar;
        set { if (SetProperty(ref _showLunarCalendar, value)) OnPropertyChanged(nameof(ShowLunarCalendar)); }
    }

    [ObservableProperty]
    private ObservableCollection<HolidayLabelItem> _holidayLabels = new();

    [ObservableProperty]
    private bool _isMakeupWorkday;

    public bool HasHolidayLabels => HolidayLabels.Count > 0;

    partial void OnHolidayLabelsChanged(ObservableCollection<HolidayLabelItem> value)
    {
        OnPropertyChanged(nameof(HasHolidayLabels));
    }

    // All events for the day (source of truth; used for layout math).
    public ObservableCollection<EventDisplayItem> Events { get; set; } = new();

    // Capped subset actually rendered in the month cell.
    [ObservableProperty]
    private ObservableCollection<EventDisplayItem> _visibleEvents = new();

    [ObservableProperty]
    private int _hiddenCount;

    public bool HasMore => HiddenCount > 0;
    public string MoreText => $"+{HiddenCount} 更多";
    public bool HasEvents => Events.Count > 0;

    /// <summary>Recomputes VisibleEvents/HiddenCount with a dynamic cap.</summary>
    public void RefreshVisible(int maxVisible = DefaultMaxVisibleEvents)
    {
        var visible = Events.Take(maxVisible).ToList();
        VisibleEvents = new ObservableCollection<EventDisplayItem>(visible);
        HiddenCount = Math.Max(0, Events.Count - maxVisible);
        OnPropertyChanged(nameof(HasMore));
        OnPropertyChanged(nameof(MoreText));
        // Notify computed properties for month view badge
        OnPropertyChanged(nameof(Events));
        OnPropertyChanged(nameof(HasEvents));
    }
}

public class HolidayLabelItem
{
    public string Name { get; set; } = string.Empty;
    public string Bg { get; set; } = "#D4EDDA";
    public string Fg { get; set; } = "#2E7D32";
}

public class EventDisplayItem
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Color { get; set; } = "#4A90D9";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool IsAllDay { get; set; }
    public string? CategoryName { get; set; }
    public string? CategoryColor { get; set; }
    public bool IsRecurring { get; set; }
    public bool IsCountdown { get; set; }
    public bool IsAnniversary { get; set; }
    public bool HasSpecialIcon => IsCountdown || IsAnniversary;
    public string DisplayTitle => IsRecurring && !IsCountdown && !IsAnniversary ? $"↻ {Title}" : Title;
    public string? Location { get; set; }
    public string? Description { get; set; }
    public string TimeText
    {
        get
        {
            if (IsAllDay) return "全天";
            if (StartTime.Date == EndTime.Date)
                return $"{StartTime:HH:mm} - {EndTime:HH:mm}";
            return $"{StartTime:MM/dd HH:mm} - {EndTime:MM/dd HH:mm}";
        }
    }
}

public partial class CalendarViewModel : ViewModelBase
{
    private readonly NavigationService _navigation;
    private readonly IEventRepository _eventRepo;
    private readonly IRecurrenceService _recurrenceService;
    private readonly IHolidayService _holidayService;

    [ObservableProperty]
    private DateTime _currentDate = DateTime.Today;

    [ObservableProperty]
    private CalendarViewMode _viewMode = CalendarViewMode.Month;

    [ObservableProperty]
    private DateTime _selectedDate = DateTime.Today;

    [ObservableProperty]
    private ObservableCollection<CalendarDayCell> _gridCells = new();

    [ObservableProperty]
    private bool _showLunarCalendar = Services.AppSettings.Instance.ShowLunarCalendar;

    [ObservableProperty]
    private string _headerText = string.Empty;

    [ObservableProperty]
    private Category? _selectedCategory;

    // Day-detail popup (month view "+N more" / day-cell click)
    [ObservableProperty]
    private bool _isDayDetailOpen;

    [ObservableProperty]
    private string _dayDetailTitle = string.Empty;

    [ObservableProperty]
    private ObservableCollection<EventDisplayItem> _dayDetailEvents = new();

    public bool IsMonthView => ViewMode == CalendarViewMode.Month;
    public bool IsWeekView => ViewMode == CalendarViewMode.Week;
    public bool IsDayView => ViewMode == CalendarViewMode.Day;

    public bool IsDotStyle => Services.AppSettings.Instance.EventDisplayStyle == Services.EventDisplayStyle.DotAndTitle;
    public bool IsBlockStyle => Services.AppSettings.Instance.EventDisplayStyle == Services.EventDisplayStyle.ColorBlock;

    // Events for day/week timeline (7 columns, one per day)
    [ObservableProperty]
    private ObservableCollection<ObservableCollection<TimelineEventItem>> _weekTimelineColumns = new();

    // Events for the single day timeline
    [ObservableProperty]
    private ObservableCollection<TimelineEventItem> _dayTimelineEvents = new();

    // All-day events for day view
    [ObservableProperty]
    private ObservableCollection<TimelineEventItem> _dayAllDayEvents = new();

    [ObservableProperty]
    private bool _hasDayAllDayEvents;

    // All-day events for week view (7 columns)
    [ObservableProperty]
    private ObservableCollection<ObservableCollection<TimelineEventItem>> _weekAllDayColumns = new();

    [ObservableProperty]
    private bool _hasWeekAllDayEvents;

    public CalendarViewModel(
        NavigationService navigation,
        IEventRepository eventRepo,
        IRecurrenceService recurrenceService,
        IHolidayService holidayService)
    {
        _navigation = navigation;
        _eventRepo = eventRepo;
        _recurrenceService = recurrenceService;
        _holidayService = holidayService;

        Services.AppSettings.Instance.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(Services.AppSettings.EventDisplayStyle))
            {
                OnPropertyChanged(nameof(IsDotStyle));
                OnPropertyChanged(nameof(IsBlockStyle));
            }
            if (e.PropertyName == nameof(Services.AppSettings.WeekStartDay))
            {
                OnPropertyChanged(nameof(DayHeaders));
                for (int i = 0; i < 7; i++)
                    OnPropertyChanged($"DayHeader{i}");
                UpdateGrid();
                _ = LoadEventsAsync();
            }
            if (e.PropertyName == nameof(Services.AppSettings.ShowLunarCalendar))
            {
                ShowLunarCalendar = Services.AppSettings.Instance.ShowLunarCalendar;
                foreach (var cell in GridCells)
                    cell.ShowLunarCalendar = ShowLunarCalendar;
            }
        };

        UpdateGrid();
        _ = LoadEventsAsync();
    }

    partial void OnViewModeChanged(CalendarViewMode value)
    {
        OnPropertyChanged(nameof(IsMonthView));
        OnPropertyChanged(nameof(IsWeekView));
        OnPropertyChanged(nameof(IsDayView));
    }

    [RelayCommand]
    private void PreviousPeriod()
    {
        CurrentDate = ViewMode switch
        {
            CalendarViewMode.Month => CurrentDate.AddMonths(-1),
            CalendarViewMode.Week => CurrentDate.AddDays(-7),
            CalendarViewMode.Day => CurrentDate.AddDays(-1),
            _ => CurrentDate
        };
        UpdateGrid();
        _ = LoadEventsAsync();
    }

    [RelayCommand]
    private void NextPeriod()
    {
        CurrentDate = ViewMode switch
        {
            CalendarViewMode.Month => CurrentDate.AddMonths(1),
            CalendarViewMode.Week => CurrentDate.AddDays(7),
            CalendarViewMode.Day => CurrentDate.AddDays(1),
            _ => CurrentDate
        };
        UpdateGrid();
        _ = LoadEventsAsync();
    }

    [RelayCommand]
    private void GoToToday()
    {
        CurrentDate = DateTime.Today;
        SelectedDate = DateTime.Today;
        UpdateGrid();
        _ = LoadEventsAsync();
    }

    [RelayCommand]
    private void SwitchToMonth()
    {
        ViewMode = CalendarViewMode.Month;
        UpdateGrid();
        _ = LoadEventsAsync();
    }

    [RelayCommand]
    private void SwitchToWeek()
    {
        ViewMode = CalendarViewMode.Week;
        UpdateGrid();
        _ = LoadEventsAsync();
    }

    [RelayCommand]
    private void SwitchToDay()
    {
        ViewMode = CalendarViewMode.Day;
        UpdateGrid();
        _ = LoadEventsAsync();
    }

    // Show all events for a given day in a popup overlay (month "+N more" / day-cell click).
    [RelayCommand]
    private void ShowDay(DateTime date)
    {
        var cell = GridCells.FirstOrDefault(c => c.Date.Date == date.Date);
        if (cell == null) return;

        SelectedDate = date;
        DayDetailTitle = date.ToString("M月d日 dddd");
        DayDetailEvents = new ObservableCollection<EventDisplayItem>(cell.Events);
        IsDayDetailOpen = true;
    }

    [RelayCommand]
    private void CloseDayDetail() => IsDayDetailOpen = false;

    // Jump from the day-detail popup to that day's full day-view.
    [RelayCommand]
    private void OpenDayView(DateTime date)
    {
        IsDayDetailOpen = false;
        CurrentDate = date;
        SelectedDate = date;
        ViewMode = CalendarViewMode.Day;
        UpdateGrid();
        _ = LoadEventsAsync();
    }

    [RelayCommand]
    private async Task CreateEventAsync(DateTime? date)
    {
        var targetDate = date ?? SelectedDate;
        var editorVm = App.Services.GetRequiredService<EventEditorViewModel>();
        await editorVm.LoadAsync();
        editorVm.InitForDate(targetDate);
        editorVm.Saved += () => { _ = LoadEventsAsync(); };
        await ShowEditorWindowAsync(editorVm);
    }

    [RelayCommand]
    private async Task CreateEventAt9Async(DateTime? date)
    {
        var targetDate = date ?? SelectedDate;
        var editorVm = App.Services.GetRequiredService<EventEditorViewModel>();
        await editorVm.LoadAsync();
        editorVm.InitForDateAt9(targetDate);
        editorVm.Saved += () => { _ = LoadEventsAsync(); };
        await ShowEditorWindowAsync(editorVm);
    }

    [RelayCommand]
    private async Task EditEventAsync(int eventId)
    {
        // Check if this is a countdown event → redirect to countdown edit
        var evt = await _eventRepo.GetByIdAsync(eventId);
        if (evt?.IsCountdown == true)
        {
            var countdownVm = App.Services.GetRequiredService<CountdownViewModel>();
            var match = countdownVm.Items.FirstOrDefault(i => i.CalendarEventId == eventId);
            if (match != null)
            {
                countdownVm.EditCountdownCommand.Execute(match.Id);
                _navigation.NavigateTo(countdownVm);
            }
            return;
        }

        // Check if this is an anniversary event → redirect to anniversary edit
        if (evt?.IsAnniversary == true)
        {
            var anniversaryVm = App.Services.GetRequiredService<AnniversaryViewModel>();
            var match = anniversaryVm.Items.FirstOrDefault(i => i.CalendarEventId == eventId);
            if (match != null)
            {
                anniversaryVm.EditAnniversaryCommand.Execute(match.Id);
                _navigation.NavigateTo(anniversaryVm);
            }
            return;
        }

        var editorVm = App.Services.GetRequiredService<EventEditorViewModel>();
        await editorVm.LoadAsync(eventId);
        editorVm.Saved += () => { _ = LoadEventsAsync(); };
        editorVm.Deleted += (id) => { _ = LoadEventsAsync(); };
        await ShowEditorWindowAsync(editorVm);
    }

    [RelayCommand]
    private async Task DeleteEventAsync(int eventId)
    {
        await _eventRepo.DeleteAsync(eventId);
        await LoadEventsAsync();
    }

    private async Task ShowEditorWindowAsync(EventEditorViewModel editorVm)
    {
        var window = new Views.Dialogs.EventEditorWindow
        {
            DataContext = editorVm
        };

        editorVm.Saved += () => window.Close();
        editorVm.Cancelled += () => window.Close();

        var mainWindow = Avalonia.Application.Current?.ApplicationLifetime
            is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow : null;

        if (mainWindow != null)
            await window.ShowDialog(mainWindow);
    }

    private DayOfWeek WeekStartDay =>
        Zhishi.Services.AppSettings.Instance.WeekStartDay == Zhishi.Services.WeekStartDay.Sunday
            ? DayOfWeek.Sunday
            : DayOfWeek.Monday;

    /// <summary>Day-of-week header labels based on week start day setting.</summary>
    public List<string> DayHeaders
    {
        get
        {
            var labels = new[] { "日", "一", "二", "三", "四", "五", "六" };
            var startIdx = WeekStartDay == DayOfWeek.Sunday ? 0 : 1;
            return Enumerable.Range(0, 7).Select(i => labels[(startIdx + i) % 7]).ToList();
        }
    }

    public string DayHeader0 => DayHeaders[0];
    public string DayHeader1 => DayHeaders[1];
    public string DayHeader2 => DayHeaders[2];
    public string DayHeader3 => DayHeaders[3];
    public string DayHeader4 => DayHeaders[4];
    public string DayHeader5 => DayHeaders[5];
    public string DayHeader6 => DayHeaders[6];

    private void UpdateGrid()
    {
        switch (ViewMode)
        {
            case CalendarViewMode.Month:
                var dates = CalendarService.GetMonthGridDates(CurrentDate, WeekStartDay).ToArray();
                GridCells = new ObservableCollection<CalendarDayCell>(
                    dates.Select(d => new CalendarDayCell
                    {
                        Date = d,
                        IsCurrentMonth = CalendarService.IsSameMonth(d, CurrentDate),
                        IsToday = CalendarService.IsToday(d),
                        ShowLunarCalendar = ShowLunarCalendar
                    }));
                HeaderText = CurrentDate.ToString("yyyy年 M月");
                break;
            case CalendarViewMode.Week:
                var weekStart = CalendarService.GetWeekStart(CurrentDate, WeekStartDay);
                GridCells = new ObservableCollection<CalendarDayCell>(
                    Enumerable.Range(0, 7).Select(i =>
                    {
                        var d = weekStart.AddDays(i);
                        return new CalendarDayCell
                        {
                            Date = d,
                            IsCurrentMonth = true,
                            IsToday = CalendarService.IsToday(d),
                            ShowLunarCalendar = ShowLunarCalendar
                        };
                    }));
                HeaderText = $"{weekStart:M月d日} - {weekStart.AddDays(6):M月d日}";
                break;
            case CalendarViewMode.Day:
                GridCells = new ObservableCollection<CalendarDayCell>
                {
                    new() { Date = CurrentDate, IsCurrentMonth = true, IsToday = CalendarService.IsToday(CurrentDate), ShowLunarCalendar = ShowLunarCalendar }
                };
                HeaderText = CurrentDate.ToString("yyyy年 M月 d日");
                break;
        }
    }

    private async Task LoadEventsAsync()
    {
        if (GridCells.Count == 0) return;

        var rangeStart = GridCells.First().Date;
        var rangeEnd = GridCells.Last().Date.AddDays(1);

        var events = await _eventRepo.GetByDateRangeAsync(rangeStart, rangeEnd);

        foreach (var cell in GridCells)
        {
            cell.Events.Clear();
        }

        foreach (var evt in events)
        {
            var color = evt.Color ?? evt.Category?.Color ?? "#4A90D9";
            var isRecurring = !string.IsNullOrEmpty(evt.RecurrenceRule);
            var displayItem = new EventDisplayItem
            {
                EventId = evt.Id,
                Title = evt.Title,
                Color = color,
                StartTime = evt.StartTime,
                EndTime = evt.EndTime,
                IsAllDay = evt.IsAllDay,
                IsRecurring = isRecurring,
                IsCountdown = evt.IsCountdown,
                IsAnniversary = evt.IsAnniversary,
                CategoryName = evt.EventCategoryName ?? evt.Category?.Name,
                CategoryColor = (evt.EventCategoryName != null ? Services.CategorySettings.Instance.GetColor(evt.EventCategoryName) : null)
                    ?? evt.Category?.Color,
                Location = evt.Location,
                Description = evt.Description
            };

            var cell = GridCells.FirstOrDefault(c => c.Date.Date == evt.StartTime.Date);
            cell?.Events.Add(displayItem);

            // Handle recurring events
            if (isRecurring)
            {
                var occurrences = _recurrenceService.ExpandOccurrences(evt, rangeStart, rangeEnd);
                foreach (var occ in occurrences)
                {
                    if (occ.Date == evt.StartTime.Date) continue;
                    var occCell = GridCells.FirstOrDefault(c => c.Date.Date == occ.Date);
                    if (occCell != null)
                    {
                        var duration = evt.EndTime - evt.StartTime;
                        occCell.Events.Add(new EventDisplayItem
                        {
                            EventId = evt.Id,
                            Title = evt.Title,
                            Color = color,
                            StartTime = occ,
                            EndTime = occ + duration,
                            IsAllDay = evt.IsAllDay,
                            IsRecurring = true,
                            IsCountdown = evt.IsCountdown,
                IsAnniversary = evt.IsAnniversary,
                            CategoryName = evt.EventCategoryName ?? evt.Category?.Name,
                CategoryColor = (evt.EventCategoryName != null ? Services.CategorySettings.Instance.GetColor(evt.EventCategoryName) : null)
                    ?? evt.Category?.Color,
                            Location = evt.Location,
                            Description = evt.Description
                        });
                    }
                }
            }
        }

        // Cap month-cell chips and compute the "+N more" overflow.
        foreach (var cell in GridCells)
            cell.RefreshVisible();

        // Build expanded event list (including recurrence) for timeline views
        var allEvents = new List<Core.Models.CalendarEvent>(events);
        foreach (var evt in events.Where(e => !string.IsNullOrEmpty(e.RecurrenceRule)))
        {
            var occurrences = _recurrenceService.ExpandOccurrences(evt, rangeStart, rangeEnd);
            var duration = evt.EndTime - evt.StartTime;
            foreach (var occ in occurrences.Where(o => o.Date != evt.StartTime.Date))
            {
                allEvents.Add(new Core.Models.CalendarEvent
                {
                    Id = evt.Id,
                    Title = evt.Title,
                    Color = evt.Color,
                    StartTime = occ,
                    EndTime = occ + duration,
                    IsAllDay = evt.IsAllDay,
                    Category = evt.Category,
                    Location = evt.Location,
                    Description = evt.Description,
                    RecurrenceRule = evt.RecurrenceRule
                });
            }
        }

        // Populate timeline events for day/week views
        PopulateTimelineEvents(allEvents);

        // Load holiday info for visible cells
        var years = GridCells.Select(c => c.Date.Year).Distinct();
        foreach (var year in years)
            await _holidayService.GetHolidaysAsync(year);

        foreach (var cell in GridCells)
        {
            var holidayName = LocalHolidayService.GetHolidayName(cell.Date);
            var customHolidays = CustomHolidaySettings.Instance.GetHolidays(cell.Date.Month, cell.Date.Day);
            var apiHoliday = _holidayService.GetHoliday(cell.Date);
            var isRestDay = apiHoliday?.IsOffDay ?? false;
            var isMakeupWorkday = apiHoliday != null && !apiHoliday.IsOffDay
                && (cell.Date.DayOfWeek == DayOfWeek.Saturday || cell.Date.DayOfWeek == DayOfWeek.Sunday);

            cell.IsMakeupWorkday = isMakeupWorkday;
            var labels = new ObservableCollection<HolidayLabelItem>();

            // Built-in holiday
            if (holidayName != null)
            {
                var text = isRestDay ? $"{holidayName} 休" : isMakeupWorkday ? $"{holidayName} 班" : holidayName;
                labels.Add(new HolidayLabelItem
                {
                    Name = text,
                    Bg = isMakeupWorkday ? "#FFE0E0" : "#D4EDDA",
                    Fg = isMakeupWorkday ? "#D32F2F" : "#2E7D32"
                });
            }
            else if (isRestDay)
            {
                labels.Add(new HolidayLabelItem { Name = "休", Bg = "#D4EDDA", Fg = "#2E7D32" });
            }
            else if (isMakeupWorkday)
            {
                labels.Add(new HolidayLabelItem { Name = "班", Bg = "#FFE0E0", Fg = "#D32F2F" });
            }

            // Custom holidays (may be multiple)
            foreach (var ch in customHolidays)
            {
                var text = isRestDay ? $"{ch.Name} 休" : isMakeupWorkday ? $"{ch.Name} 班" : ch.Name;
                var bg = ComputeLightBg(ch.Color);
                labels.Add(new HolidayLabelItem
                {
                    Name = text,
                    Bg = isMakeupWorkday ? "#FFE0E0" : bg,
                    Fg = isMakeupWorkday ? "#D32F2F" : ch.Color
                });
            }

            cell.HolidayLabels = labels;
        }
    }

    private static string ComputeLightBg(string hexColor)
    {
        var c = hexColor.TrimStart('#');
        if (c.Length == 6 &&
            byte.TryParse(c[..2], System.Globalization.NumberStyles.HexNumber, null, out var r) &&
            byte.TryParse(c[2..4], System.Globalization.NumberStyles.HexNumber, null, out var g) &&
            byte.TryParse(c[4..6], System.Globalization.NumberStyles.HexNumber, null, out var b))
        {
            return $"#{(byte)(255 - (255 - r) * 0.15):X2}{(byte)(255 - (255 - g) * 0.15):X2}{(byte)(255 - (255 - b) * 0.15):X2}";
        }
        return "#E8E8E8";
    }

    private void PopulateTimelineEvents(List<Core.Models.CalendarEvent> events)
    {
        const double hourHeight = 60.0;
        const double startHour = 6.0;

        // Day view - timed events
        DayTimelineEvents = BuildTimelineColumn(
            events.Where(e => e.StartTime.Date == CurrentDate.Date && !e.IsAllDay), hourHeight, startHour);

        // Day view - all-day events
        DayAllDayEvents = BuildAllDayEvents(
            events.Where(e => e.IsAllDay && e.StartTime.Date <= CurrentDate.Date && e.EndTime > CurrentDate.Date));
        HasDayAllDayEvents = DayAllDayEvents.Count > 0;

        // Week view
        var weekColumns = new ObservableCollection<ObservableCollection<TimelineEventItem>>();
        var weekAllDayColumns = new ObservableCollection<ObservableCollection<TimelineEventItem>>();
        var weekStart = Core.Services.CalendarService.GetWeekStart(CurrentDate);
        for (int i = 0; i < 7; i++)
        {
            var dayDate = weekStart.AddDays(i);
            weekColumns.Add(BuildTimelineColumn(
                events.Where(e => e.StartTime.Date == dayDate && !e.IsAllDay), hourHeight, startHour));
            weekAllDayColumns.Add(BuildAllDayEvents(
                events.Where(e => e.IsAllDay && e.StartTime.Date <= dayDate && e.EndTime > dayDate)));
        }
        WeekTimelineColumns = weekColumns;
        WeekAllDayColumns = weekAllDayColumns;
        HasWeekAllDayEvents = weekAllDayColumns.Any(c => c.Count > 0);
    }

    private ObservableCollection<TimelineEventItem> BuildAllDayEvents(IEnumerable<Core.Models.CalendarEvent> events)
    {
        var items = events.Select(evt =>
        {
            var color = evt.Color ?? evt.Category?.Color ?? "#4A90D9";
            return new TimelineEventItem
            {
                EventId = evt.Id, Title = evt.Title, Color = color,
                StartTime = evt.StartTime, EndTime = evt.EndTime,
                IsRecurring = !string.IsNullOrEmpty(evt.RecurrenceRule),
                IsCountdown = evt.IsCountdown,
                IsAnniversary = evt.IsAnniversary,
                CategoryName = evt.EventCategoryName ?? evt.Category?.Name,
                CategoryColor = (evt.EventCategoryName != null ? Services.CategorySettings.Instance.GetColor(evt.EventCategoryName) : null)
                    ?? evt.Category?.Color,
                Location = evt.Location,
                Description = evt.Description
            };
        }).ToList();
        return new ObservableCollection<TimelineEventItem>(items);
    }

    private static TimelineEventItem BuildTimelineItem(Core.Models.CalendarEvent evt, double hourHeight, double startHour)
    {
        var color = evt.Color ?? evt.Category?.Color ?? "#4A90D9";
        var top = ((evt.StartTime.Hour + evt.StartTime.Minute / 60.0) - startHour) * hourHeight;
        var durationHours = (evt.EndTime - evt.StartTime).TotalHours;
        var height = Math.Max(durationHours * hourHeight, 20);
        return new TimelineEventItem
        {
            EventId = evt.Id, Title = evt.Title, Color = color,
            StartTime = evt.StartTime, EndTime = evt.EndTime,
            Top = Math.Max(top, 0), Height = height,
            IsRecurring = !string.IsNullOrEmpty(evt.RecurrenceRule),
            CategoryName = evt.Category?.Name,
            Location = evt.Location,
            Description = evt.Description
        };
    }

    private ObservableCollection<TimelineEventItem> BuildTimelineColumn(
        IEnumerable<Core.Models.CalendarEvent> events, double hourHeight, double startHour)
    {
        var items = events.Select(evt => BuildTimelineItem(evt, hourHeight, startHour))
            .OrderBy(e => e.StartTime).ToList();

        // Calculate overlap columns
        var columns = new List<List<TimelineEventItem>>();
        foreach (var item in items)
        {
            bool placed = false;
            foreach (var col in columns)
            {
                if (col.All(other => other.EndTime <= item.StartTime || other.StartTime >= item.EndTime))
                {
                    col.Add(item);
                    placed = true;
                    break;
                }
            }
            if (!placed)
            {
                columns.Add(new List<TimelineEventItem> { item });
            }
        }

        var totalColumns = columns.Count;
        if (totalColumns <= 1)
        {
            // No overlap: single event fills the column.
            foreach (var item in items)
            {
                item.Left = 0;
                item.WidthPercent = 1.0;
                item.StackIndex = 0;
            }
        }
        else
        {
            // Cascade: each card is wider than an equal split and overlaps the
            // previous one, leaving an exposed strip so its color bar + title stay
            // visible. exposeRatio = fraction of each card left uncovered.
            const double exposeRatio = 0.5;
            // Solve so the last card's right edge lands exactly at 1.0:
            //   width + (totalColumns - 1) * step = 1.0, where step = width * exposeRatio
            var width = 1.0 / (1 + (totalColumns - 1) * exposeRatio);
            var step = width * exposeRatio;
            for (int c = 0; c < columns.Count; c++)
            {
                foreach (var item in columns[c])
                {
                    item.Left = c * step;
                    item.WidthPercent = width;
                    item.StackIndex = c; // rightmost card renders on top
                }
            }
        }

        return new ObservableCollection<TimelineEventItem>(items);
    }
}
