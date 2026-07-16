using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zhishi.Core.Interfaces;
using Zhishi.Core.Models;
using Zhishi.Services;

namespace Zhishi.ViewModels;

public partial class EventEditorViewModel : ViewModelBase
{
    private readonly IEventRepository _eventRepo;
    private readonly ITagRepository _tagRepo;
    private int? _editingEventId;

    [ObservableProperty]
    private string _windowTitle = "新建事件";

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _description = string.Empty;

    // Date/time as individual fields
    [ObservableProperty] private int _startYear = DateTime.Today.Year;
    [ObservableProperty] private int _startMonth = DateTime.Today.Month;
    [ObservableProperty] private int _startDay = DateTime.Today.Day;
    [ObservableProperty] private int _startHour = 9;
    [ObservableProperty] private int _startMinute;

    [ObservableProperty] private int _endYear = DateTime.Today.Year;
    [ObservableProperty] private int _endMonth = DateTime.Today.Month;
    [ObservableProperty] private int _endDay = DateTime.Today.Day;
    [ObservableProperty] private int _endHour = 10;
    [ObservableProperty] private int _endMinute;

    // DatePicker / TimePicker binding properties
    [ObservableProperty] private DateTime? _startDate = DateTime.Today;
    [ObservableProperty] private DateTime? _endDate = DateTime.Today;
    [ObservableProperty] private TimeSpan? _startTime = new TimeSpan(9, 0, 0);
    [ObservableProperty] private TimeSpan? _endTime = new TimeSpan(10, 0, 0);
    [ObservableProperty] private DateTime? _recurrenceEndDate;

    partial void OnStartDateChanged(DateTime? value)
    {
        if (value.HasValue)
        {
            StartYear = value.Value.Year;
            StartMonth = value.Value.Month;
            StartDay = value.Value.Day;
        }
    }

    partial void OnEndDateChanged(DateTime? value)
    {
        if (value.HasValue)
        {
            EndYear = value.Value.Year;
            EndMonth = value.Value.Month;
            EndDay = value.Value.Day;
        }
    }

    partial void OnStartTimeChanged(TimeSpan? value)
    {
        if (value.HasValue)
        {
            StartHour = value.Value.Hours;
            StartMinute = value.Value.Minutes;
        }
    }

    partial void OnEndTimeChanged(TimeSpan? value)
    {
        if (value.HasValue)
        {
            EndHour = value.Value.Hours;
            EndMinute = value.Value.Minutes;
        }
    }

    partial void OnRecurrenceEndDateChanged(DateTime? value)
    {
        if (value.HasValue)
        {
            RecurrenceEndYear = value.Value.Year;
            RecurrenceEndMonth = value.Value.Month;
            RecurrenceEndDay = value.Value.Day;
        }
    }

    partial void OnStartYearChanged(int value) => UpdateStartDays();
    partial void OnStartMonthChanged(int value) => UpdateStartDays();
    partial void OnEndYearChanged(int value) => UpdateEndDays();
    partial void OnEndMonthChanged(int value) => UpdateEndDays();

    partial void OnStartDayChanged(int value)
    {
        if (StartYear > 0 && StartMonth > 0)
            StartDate = new DateTime(StartYear, StartMonth, Math.Min(value, DateTime.DaysInMonth(StartYear, StartMonth)));
    }

    partial void OnEndDayChanged(int value)
    {
        if (EndYear > 0 && EndMonth > 0)
            EndDate = new DateTime(EndYear, EndMonth, Math.Min(value, DateTime.DaysInMonth(EndYear, EndMonth)));
    }

    partial void OnStartHourChanged(int value) => StartTime = new TimeSpan(value, StartMinute, 0);
    partial void OnStartMinuteChanged(int value) => StartTime = new TimeSpan(StartHour, value, 0);
    partial void OnEndHourChanged(int value) => EndTime = new TimeSpan(value, EndMinute, 0);
    partial void OnEndMinuteChanged(int value) => EndTime = new TimeSpan(EndHour, value, 0);
    partial void OnRecurrenceEndYearChanged(int value) => UpdateRecurrenceEndDays();
    partial void OnRecurrenceEndMonthChanged(int value) => UpdateRecurrenceEndDays();

    partial void OnRecurrenceEndDayChanged(int value)
    {
        if (RecurrenceEndYear > 0 && RecurrenceEndMonth > 0)
            RecurrenceEndDate = new DateTime(RecurrenceEndYear, RecurrenceEndMonth, Math.Min(value, DateTime.DaysInMonth(RecurrenceEndYear, RecurrenceEndMonth)));
    }

    public List<int> Years { get; } = Enumerable.Range(DateTime.Today.Year - 5, 20).ToList();
    public List<int> Months { get; } = Enumerable.Range(1, 12).ToList();
    public List<int> Hours { get; } = Enumerable.Range(0, 24).ToList();
    public List<int> Minutes { get; } = new() { 0, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55 };

    // Dynamic days list that updates based on selected month/year.
    [ObservableProperty]
    private List<int> _startDays = Enumerable.Range(1, DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month)).ToList();

    [ObservableProperty]
    private List<int> _endDays = Enumerable.Range(1, DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month)).ToList();

    private static int DaysInMonth(int year, int month)
    {
        if (month < 1 || month > 12) return 30;
        return DateTime.DaysInMonth(year, month);
    }

    private void UpdateStartDays()
    {
        var max = DaysInMonth(StartYear, StartMonth);
        StartDays = Enumerable.Range(1, max).ToList();
        if (StartDay > max) StartDay = max;
    }

    private void UpdateEndDays()
    {
        var max = DaysInMonth(EndYear, EndMonth);
        EndDays = Enumerable.Range(1, max).ToList();
        if (EndDay > max) EndDay = max;
    }

    [ObservableProperty]
    private bool _isAllDay;

    [ObservableProperty]
    private string _location = string.Empty;

    [ObservableProperty]
    private List<CategoryInfo> _categoryItems = CategorySettings.Instance.AllItems;

    [ObservableProperty]
    private string? _selectedCategoryName;

    [ObservableProperty]
    private string? _customColor;

    public List<string> PresetColors { get; } = new()
    {
        "#007AFF", "#34C759", "#FF9500", "#FF3B30",
        "#AF52DE", "#FF6B6B", "#5AC8FA", "#FFCC00",
        "#8E8E93", "#4A90D9", "#7ED321", "#D0021B",
        "#F5A623", "#50E3C2"
    };

    [RelayCommand]
    private void SelectCategory(string? name)
    {
        SelectedCategoryName = SelectedCategoryName == name ? null : name;
    }

    [RelayCommand]
    private void SelectColor(string color)
    {
        CustomColor = CustomColor == color ? null : color;
    }

    [ObservableProperty]
    private string _tagInput = string.Empty;

    [ObservableProperty]
    private ObservableCollection<string> _selectedTags = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRecurrence))]
    [NotifyPropertyChangedFor(nameof(IntervalUnit))]
    private int _recurrenceType; // 0=不重复, 1=每天, 2=每周, 3=每月, 4=每年

    public bool HasRecurrence => RecurrenceType > 0;

    public string IntervalUnit => RecurrenceType switch
    {
        1 => "天",
        2 => "周",
        3 => "月",
        4 => "年",
        _ => ""
    };

    [ObservableProperty]
    private int _recurrenceInterval = 1;

    [ObservableProperty]
    private bool _hasRecurrenceEnd;

    [ObservableProperty]
    private int _recurrenceEndYear = DateTime.Today.Year + 1;

    [ObservableProperty]
    private int _recurrenceEndMonth = DateTime.Today.Month;

    [ObservableProperty]
    private int _recurrenceEndDay = DateTime.Today.Day;

    [ObservableProperty]
    private List<int> _recurrenceEndDays = Enumerable.Range(1, 31).ToList();

    private void UpdateRecurrenceEndDays()
    {
        var max = DaysInMonth(RecurrenceEndYear, RecurrenceEndMonth);
        RecurrenceEndDays = Enumerable.Range(1, max).ToList();
        if (RecurrenceEndDay > max) RecurrenceEndDay = max;
    }

    [ObservableProperty]
    private int _reminderIndex;

    private static readonly int[] ReminderMinutesMap = { -1, 5, 10, 15, 30, 60 };

    public event Action? Saved;
    public event Action? Cancelled;
    public event Action<int>? Deleted;

    public EventEditorViewModel(
        IEventRepository eventRepo,
        ITagRepository tagRepo)
    {
        _eventRepo = eventRepo;
        _tagRepo = tagRepo;
    }

    public async Task LoadAsync(int? eventId = null)
    {
        CategoryItems = CategorySettings.Instance.AllItems;

        if (eventId.HasValue)
        {
            _editingEventId = eventId;
            IsEditing = true;
            WindowTitle = "编辑事件";

            var evt = await _eventRepo.GetByIdAsync(eventId.Value);
            if (evt != null)
            {
                Title = evt.Title;
                Description = evt.Description ?? string.Empty;

                StartYear = evt.StartTime.Year;
                StartMonth = evt.StartTime.Month;
                StartDay = evt.StartTime.Day;
                StartHour = evt.StartTime.Hour;
                StartMinute = RoundMinute(evt.StartTime.Minute);

                EndYear = evt.EndTime.Year;
                EndMonth = evt.EndTime.Month;
                EndDay = evt.EndTime.Day;
                EndHour = evt.EndTime.Hour;
                EndMinute = RoundMinute(evt.EndTime.Minute);

                IsAllDay = evt.IsAllDay;
                Location = evt.Location ?? string.Empty;
                SelectedCategoryName = evt.EventCategoryName;

                // Load custom color: only if it differs from the category color
                var catColor = evt.EventCategoryName != null ? CategorySettings.Instance.GetColor(evt.EventCategoryName) : null;
                if (!string.IsNullOrEmpty(evt.Color) && evt.Color != catColor)
                    CustomColor = evt.Color;

                if (evt.Tags.Count > 0)
                    SelectedTags = new ObservableCollection<string>(evt.Tags.Select(t => t.Name));

                var hasRule = !string.IsNullOrEmpty(evt.RecurrenceRule);
                if (hasRule)
                {
                    var rule = RecurrenceRule.Parse(evt.RecurrenceRule!);
                    RecurrenceType = (int)rule.Frequency + 1;
                    RecurrenceInterval = rule.Interval;
                    if (rule.Until.HasValue)
                    {
                        HasRecurrenceEnd = true;
                        RecurrenceEndYear = rule.Until.Value.Year;
                        RecurrenceEndMonth = rule.Until.Value.Month;
                        RecurrenceEndDay = rule.Until.Value.Day;
                    }
                }

                if (evt.Reminders.Count > 0)
                {
                    var mins = evt.Reminders.First().MinutesBefore;
                    ReminderIndex = Array.IndexOf(ReminderMinutesMap, mins);
                    if (ReminderIndex < 0) ReminderIndex = 0;
                }
            }
        }
        else
        {
            IsEditing = false;
            WindowTitle = "新建事件";
        }
    }

    public void InitForDate(DateTime date)
    {
        var now = DateTime.Now;
        var isToday = date.Date == now.Date;

        StartYear = date.Year;
        StartMonth = date.Month;
        StartDay = date.Day;
        StartHour = isToday ? now.Hour : 9;
        StartMinute = isToday ? RoundMinute(now.Minute) : 0;

        var endHour = isToday ? now.Hour + 1 : 10;
        if (endHour >= 24) endHour = 23;

        EndYear = date.Year;
        EndMonth = date.Month;
        EndDay = date.Day;
        EndHour = endHour;
        EndMinute = StartMinute;
    }

    public void InitForDateAt9(DateTime date)
    {
        StartYear = date.Year;
        StartMonth = date.Month;
        StartDay = date.Day;
        StartHour = 9;
        StartMinute = 0;

        EndYear = date.Year;
        EndMonth = date.Month;
        EndDay = date.Day;
        EndHour = 10;
        EndMinute = 0;
    }

    private static int RoundMinute(int minute)
    {
        return (minute / 5) * 5;
    }

    private DateTime BuildDateTime(int year, int month, int day, int hour, int minute)
    {
        var d = Math.Min(day, DateTime.DaysInMonth(year, month));
        return new DateTime(year, month, d, hour, minute, 0);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title)) return;

        var startTime = BuildDateTime(StartYear, StartMonth, StartDay, StartHour, StartMinute);
        var endTime = BuildDateTime(EndYear, EndMonth, EndDay, EndHour, EndMinute);

        // Ensure end is after start, regardless of all-day
        if (endTime <= startTime)
            endTime = startTime.AddHours(1);

        if (IsAllDay)
        {
            startTime = startTime.Date;
            endTime = endTime.Date;
            if (endTime <= startTime)
                endTime = startTime.AddDays(1);
        }

        string? recurrenceRule = null;
        if (RecurrenceType > 0)
        {
            var rule = new RecurrenceRule
            {
                Frequency = (Core.Models.RecurrenceFrequency)(RecurrenceType - 1),
                Interval = RecurrenceInterval
            };
            if (HasRecurrenceEnd)
            {
                rule.Until = new DateTime(RecurrenceEndYear, RecurrenceEndMonth, RecurrenceEndDay);
            }
            recurrenceRule = rule.ToRruleString();
        }

        CalendarEvent evt;

        if (_editingEventId.HasValue)
        {
            // Edit mode: fetch existing tracked entity and update in place
            evt = (await _eventRepo.GetByIdAsync(_editingEventId.Value))!;
            if (evt == null) return;

            evt.Title = Title.Trim();
            evt.Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
            evt.StartTime = startTime;
            evt.EndTime = endTime;
            evt.IsAllDay = IsAllDay;
            evt.Location = string.IsNullOrWhiteSpace(Location) ? null : Location.Trim();
            evt.EventCategoryName = SelectedCategoryName;
            evt.Color = GetEventColor();
            evt.RecurrenceRule = recurrenceRule;

            // Clear and re-add tags
            evt.Tags.Clear();
            foreach (var tagName in SelectedTags)
            {
                var tag = await _tagRepo.GetByNameAsync(tagName) ?? await _tagRepo.AddAsync(new Tag { Name = tagName });
                evt.Tags.Add(tag);
            }

            // Clear and re-add reminders
            evt.Reminders.Clear();
            if (ReminderIndex > 0 && ReminderIndex < ReminderMinutesMap.Length)
            {
                evt.Reminders.Add(new Reminder { MinutesBefore = ReminderMinutesMap[ReminderIndex] });
            }

            await _eventRepo.UpdateAsync(evt);
        }
        else
        {
            // New event
            evt = new CalendarEvent
            {
                Title = Title.Trim(),
                Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
                StartTime = startTime,
                EndTime = endTime,
                IsAllDay = IsAllDay,
                Location = string.IsNullOrWhiteSpace(Location) ? null : Location.Trim(),
                EventCategoryName = SelectedCategoryName,
                Color = GetEventColor(),
                RecurrenceRule = recurrenceRule
            };

            foreach (var tagName in SelectedTags)
            {
                var tag = await _tagRepo.GetByNameAsync(tagName) ?? await _tagRepo.AddAsync(new Tag { Name = tagName });
                evt.Tags.Add(tag);
            }

            if (ReminderIndex > 0 && ReminderIndex < ReminderMinutesMap.Length)
            {
                evt.Reminders.Add(new Reminder { MinutesBefore = ReminderMinutesMap[ReminderIndex] });
            }

            await _eventRepo.AddAsync(evt);
        }

        Saved?.Invoke();
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (_editingEventId.HasValue)
        {
            await _eventRepo.DeleteAsync(_editingEventId.Value);
            Deleted?.Invoke(_editingEventId.Value);
            Cancelled?.Invoke();
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        Cancelled?.Invoke();
    }

    [RelayCommand]
    private void AddTag()
    {
        if (!string.IsNullOrWhiteSpace(TagInput) && !SelectedTags.Contains(TagInput.Trim()))
        {
            SelectedTags.Add(TagInput.Trim());
            TagInput = string.Empty;
        }
    }

    [RelayCommand]
    private void RemoveTag(string tag)
    {
        SelectedTags.Remove(tag);
    }

    private string? GetEventColor()
    {
        if (!string.IsNullOrEmpty(CustomColor))
            return CustomColor;
        if (!string.IsNullOrEmpty(SelectedCategoryName))
            return CategorySettings.Instance.GetColor(SelectedCategoryName);
        return null;
    }
}
