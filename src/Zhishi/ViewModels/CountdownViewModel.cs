using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zhishi.Core.Interfaces;
using Zhishi.Core.Models;
using Zhishi.Services;

namespace Zhishi.ViewModels;

public partial class CountdownItem : ObservableObject
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

    /// <summary>ID of the linked CalendarEvent in the database.</summary>
    public int CalendarEventId { get; set; }

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private DateTimeOffset _targetDate = DateTime.Today.AddDays(7);

    [ObservableProperty]
    private bool _includeTime;

    [ObservableProperty]
    private int _targetHour = 9;

    [ObservableProperty]
    private int _targetMinute;

    [ObservableProperty]
    private string _remainingText = string.Empty;

    [ObservableProperty]
    private string _daysRemaining = "0";

    [ObservableProperty]
    private bool _showDaysUnit = true;

    [ObservableProperty]
    private bool _isExpired;

    [ObservableProperty]
    private int _remainingDaysCount;

    [ObservableProperty]
    private string? _category;

    public string TargetDateDisplay =>
        IncludeTime
            ? $"{TargetDate:yyyy年 M月 d日} {TargetHour:D2}:{TargetMinute:D2}"
            : TargetDate.ToString("yyyy年 M月 d日");

    /// <summary>Hex color based on category, grayed out when expired (past).</summary>
    public string AccentColor =>
        IsExpired && DaysRemaining != "今天"
            ? "#8E8E93"
            : CategorySettings.Instance.GetColor(Category ?? "");

    /// <summary>Background accent strip with low opacity.</summary>
    public string AccentBg =>
        IsExpired && DaysRemaining != "今天"
            ? "#108E8E93"
            : $"#15{CategorySettings.Instance.GetColor(Category ?? "")[1..]}";

    /// <summary>Brief label for urgency.</summary>
    public string UrgencyLabel =>
        DaysRemaining == "今天" ? "就是今天" :
        !IsExpired && RemainingDaysCount <= 3 ? "马上到了" :
        !IsExpired && RemainingDaysCount <= 14 ? "临近" :
        "";

    public void UpdateRemaining(DateTime now)
    {
        // Always use local date to avoid timezone offset issues
        var targetLocalDate = new DateTime(TargetDate.Year, TargetDate.Month, TargetDate.Day);

        if (IncludeTime)
        {
            var target = targetLocalDate.AddHours(TargetHour).AddMinutes(TargetMinute);
            var diff = target - now;

            if (diff.TotalSeconds <= 0)
            {
                IsExpired = true;
                RemainingDaysCount = 0;
                DaysRemaining = "已过";
                ShowDaysUnit = false;
                RemainingText = "";
            }
            else
            {
                IsExpired = false;
                var days = (int)diff.TotalDays;
                RemainingDaysCount = days;

                if (days > 0)
                {
                    DaysRemaining = days.ToString();
                    ShowDaysUnit = true;
                    RemainingText = $"{diff.Hours:D2} 时 {diff.Minutes:D2} 分 {diff.Seconds:D2} 秒";
                }
                else
                {
                    DaysRemaining = "今天";
                    ShowDaysUnit = false;
                    RemainingText = $"{diff.Hours:D2} 时 {diff.Minutes:D2} 分 {diff.Seconds:D2} 秒";
                }
            }
        }
        else
        {
            // Date-only: compare dates, no timezone issues
            var daysRemaining = (targetLocalDate.Date - now.Date).Days;

            if (daysRemaining < 0)
            {
                IsExpired = true;
                RemainingDaysCount = 0;
                DaysRemaining = "已过";
                ShowDaysUnit = false;
                RemainingText = "";
            }
            else if (daysRemaining == 0)
            {
                IsExpired = true;
                RemainingDaysCount = 0;
                DaysRemaining = "今天";
                ShowDaysUnit = false;
                RemainingText = "";
            }
            else
            {
                IsExpired = false;
                RemainingDaysCount = daysRemaining;
                DaysRemaining = daysRemaining.ToString();
                ShowDaysUnit = true;
                RemainingText = "";
            }
        }
    }
}

public partial class CountdownViewModel : ViewModelBase
{
    private static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zhishi");
    private static readonly string DataPath = Path.Combine(DataDir, "countdowns.json");

    private readonly IEventRepository _eventRepo;
    private string? _editingId;

    [ObservableProperty]
    private ObservableCollection<CountdownItem> _items = new();

    [ObservableProperty]
    private ObservableCollection<CountdownItem> _filteredItems = new();

    [ObservableProperty]
    private string? _filterCategory;

    [ObservableProperty]
    private List<string> _categories = CategorySettings.Instance.All;

    [ObservableProperty]
    private string _newCategoryName = string.Empty;

    [ObservableProperty]
    private bool _canAddCategory = true;

    partial void OnFilterCategoryChanged(string? value) => ApplyFilter();

    public bool HasItems => Items.Count > 0;
    public bool IsEditing => _editingId != null;
    public string FormTitle => IsEditing ? "编辑倒计时" : "新建倒计时";
    public string SubmitButtonText => IsEditing ? "保存修改" : "添加";

    // ---- Add/Edit form fields ----

    [ObservableProperty]
    private string _newName = string.Empty;

    [ObservableProperty]
    private int _newTargetYear = DateTime.Today.Year;

    [ObservableProperty]
    private int _newTargetMonth = DateTime.Today.Month;

    [ObservableProperty]
    private int _newTargetDay = DateTime.Today.Day;

    [ObservableProperty]
    private List<int> _newTargetDays = Enumerable.Range(1, DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month)).ToList();

    [ObservableProperty]
    private bool _newIncludeTime;

    [ObservableProperty]
    private int _newTargetHour = 9;

    [ObservableProperty]
    private int _newTargetMinute;

    [ObservableProperty]
    private string? _newCategory;

    public List<int> Years { get; } = Enumerable.Range(DateTime.Today.Year, 20).ToList();
    public List<int> Months { get; } = Enumerable.Range(1, 12).ToList();
    public List<int> Hours { get; } = Enumerable.Range(0, 24).ToList();
    public List<int> Minutes { get; } = new() { 0, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 55 };

    private readonly DispatcherTimer _timer;
    private readonly DispatcherTimer _syncTimer;

    partial void OnNewTargetMonthChanged(int value) => UpdateNewTargetDays();
    partial void OnNewTargetYearChanged(int value) => UpdateNewTargetDays();

    private void UpdateNewTargetDays()
    {
        var max = DateTime.DaysInMonth(NewTargetYear, NewTargetMonth);
        NewTargetDays = Enumerable.Range(1, max).ToList();
        if (NewTargetDay > max) NewTargetDay = max;
    }

    public CountdownViewModel(IEventRepository eventRepo)
    {
        _eventRepo = eventRepo;
        CategorySettings.Changed += () =>
        {
            Categories = CategorySettings.Instance.All;
            CanAddCategory = CategorySettings.Instance.CanAdd;
        };
        Items.CollectionChanged += (s, e) => { OnPropertyChanged(nameof(HasItems)); ApplyFilter(); };
        Load();

        // Timer to update remaining time display every second
        _timer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (s, e) =>
        {
            var now = DateTime.Now;
            var prevOrder = string.Join(",", FilteredItems.Select(i => i.Id));
            foreach (var item in Items)
                item.UpdateRemaining(now);
            var newOrder = string.Join(",", FilteredItems.Select(i => i.Id));
            if (prevOrder != newOrder)
                ApplyFilter();
        });
        _timer.Start();

        // Debounced sync: when countdown items change, sync to calendar after 1s
        _syncTimer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (s, e) =>
        {
            _syncTimer.Stop();
            foreach (var item in Items)
                _ = SyncCalendarEventAsync(item);
        });

        // Watch property changes on items to trigger sync
        foreach (var item in Items)
            HookItemChanges(item);

        Items.CollectionChanged += (s, e) =>
        {
            if (e.NewItems != null)
                foreach (CountdownItem item in e.NewItems)
                    HookItemChanges(item);
        };
    }

    private void HookItemChanges(CountdownItem item)
    {
        item.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName is nameof(CountdownItem.Name)
                or nameof(CountdownItem.TargetDate)
                or nameof(CountdownItem.IncludeTime)
                or nameof(CountdownItem.TargetHour)
                or nameof(CountdownItem.TargetMinute))
            {
                // Debounce: restart timer on each change
                _syncTimer.Stop();
                _syncTimer.Start();
                Save();
            }
            if (e.PropertyName == nameof(CountdownItem.Category))
            {
                ApplyFilter();
                Save();
            }
        };
    }

    private void ApplyFilter()
    {
        var filtered = FilterCategory == null
            ? Items.ToList()
            : Items.Where(i => i.Category == FilterCategory).ToList();

        // Sort: today first, then by days ascending, expired (past) last
        filtered.Sort((a, b) =>
        {
            int GetSortKey(CountdownItem x)
            {
                if (x.DaysRemaining == "今天") return 0;
                if (x.IsExpired) return 100000;
                return x.RemainingDaysCount;
            }
            return GetSortKey(a).CompareTo(GetSortKey(b));
        });

        FilteredItems = new ObservableCollection<CountdownItem>(filtered);
    }

    [RelayCommand]
    private void SetFilter(string? category)
    {
        FilterCategory = FilterCategory == category ? null : category;
    }

    [RelayCommand]
    private void SelectCategory(string category)
    {
        NewCategory = category;
    }

    [RelayCommand]
    private void AddCategory()
    {
        if (CategorySettings.Instance.Add(NewCategoryName))
        {
            Categories = new List<string>(CategorySettings.Instance.All);
            NewCategoryName = string.Empty;
            CanAddCategory = CategorySettings.Instance.CanAdd;
        }
    }

    [RelayCommand]
    private void RemoveCategory(string name)
    {
        if (CategorySettings.Instance.Remove(name))
        {
            Categories = new List<string>(CategorySettings.Instance.All);
            CanAddCategory = CategorySettings.Instance.CanAdd;
            if (NewCategory == name)
                NewCategory = null;
        }
    }

    [RelayCommand]
    private void Submit()
    {
        if (string.IsNullOrWhiteSpace(NewName)) return;

        var d = Math.Min(NewTargetDay, DateTime.DaysInMonth(NewTargetYear, NewTargetMonth));
        var date = new DateTimeOffset(NewTargetYear, NewTargetMonth, d, 0, 0, 0, TimeSpan.Zero);

        if (_editingId != null)
        {
            // Update existing item
            var item = Items.FirstOrDefault(i => i.Id == _editingId);
            if (item != null)
            {
                item.Name = NewName.Trim();
                item.TargetDate = date;
                item.IncludeTime = NewIncludeTime;
                item.TargetHour = NewTargetHour;
                item.TargetMinute = NewTargetMinute;
                item.Category = NewCategory;
                item.UpdateRemaining(DateTime.Now);
                _ = SyncCalendarEventAsync(item);
            }
            _editingId = null;
        }
        else
        {
            // Create new item
            var item = new CountdownItem
            {
                Name = NewName.Trim(),
                TargetDate = date,
                IncludeTime = NewIncludeTime,
                TargetHour = NewTargetHour,
                TargetMinute = NewTargetMinute,
                Category = NewCategory
            };
            item.UpdateRemaining(DateTime.Now);
            Items.Insert(0, item);
            _ = CreateCalendarEventAsync(item);
        }

        ResetForm();
        Save();
    }

    [RelayCommand]
    private void EditCountdown(string id)
    {
        var item = Items.FirstOrDefault(i => i.Id == id);
        if (item == null) return;

        _editingId = id;
        NewName = item.Name;
        NewTargetYear = item.TargetDate.Year;
        NewTargetMonth = item.TargetDate.Month;
        NewTargetDay = item.TargetDate.Day;
        NewIncludeTime = item.IncludeTime;
        NewTargetHour = item.TargetHour;
        NewTargetMinute = item.TargetMinute;
        NewCategory = item.Category;

        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(SubmitButtonText));
    }

    [RelayCommand]
    private void CancelEdit()
    {
        _editingId = null;
        ResetForm();

        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(SubmitButtonText));
    }

    [RelayCommand]
    private void ResetForm()
    {
        NewName = string.Empty;
        NewTargetYear = DateTime.Today.Year;
        NewTargetMonth = DateTime.Today.Month;
        NewTargetDay = DateTime.Today.Day;
        NewIncludeTime = false;
        NewTargetHour = 9;
        NewTargetMinute = 0;
        NewCategory = null;
    }

    [RelayCommand]
    private async System.Threading.Tasks.Task RemoveCountdown(string id)
    {
        var item = Items.FirstOrDefault(i => i.Id == id);
        if (item != null)
        {
            // Delete linked calendar event
            if (item.CalendarEventId > 0)
            {
                try { await _eventRepo.DeleteAsync(item.CalendarEventId); }
                catch { }
            }

            Items.Remove(item);
            Save();
        }
    }

    private async System.Threading.Tasks.Task CreateCalendarEventAsync(CountdownItem item)
    {
        var (start, end) = GetEventTimes(item);

        var evt = new CalendarEvent
        {
            Title = item.Name,
            StartTime = start,
            EndTime = end,
            IsAllDay = true,
            Color = item.AccentColor,
            IsCountdown = true
        };
        var created = await _eventRepo.AddAsync(evt);
        item.CalendarEventId = created.Id;
        Save();
    }

    private async System.Threading.Tasks.Task SyncCalendarEventAsync(CountdownItem item)
    {
        if (item.CalendarEventId <= 0) return;

        try
        {
            var evt = await _eventRepo.GetByIdAsync(item.CalendarEventId);
            if (evt == null) return;

            var (start, end) = GetEventTimes(item);
            evt.Title = item.Name;
            evt.StartTime = start;
            evt.EndTime = end;
            evt.IsAllDay = true;
            evt.Color = item.AccentColor;
            await _eventRepo.UpdateAsync(evt);
        }
        catch { }
    }

    /// <summary>
    /// Build event start/end times. Always constrained to a single day.
    /// </summary>
    private static (DateTime start, DateTime end) GetEventTimes(CountdownItem item)
    {
        // Always a single all-day event
        var day = item.TargetDate.Date;
        return (day, day.AddDays(1));
    }

    private void Load()
    {
        if (!File.Exists(DataPath)) return;

        try
        {
            var json = File.ReadAllText(DataPath);
            var saved = JsonSerializer.Deserialize<List<CountdownData>>(json);
            if (saved == null) return;

            var now = DateTime.Now;
            foreach (var d in saved)
            {
                var item = new CountdownItem
                {
                    Id = d.Id,
                    CalendarEventId = d.CalendarEventId,
                    Name = d.Name,
                    TargetDate = new DateTimeOffset(d.TargetYear, d.TargetMonth, d.TargetDay, 0, 0, 0, TimeSpan.Zero),
                    IncludeTime = d.IncludeTime,
                    TargetHour = d.TargetHour,
                    TargetMinute = d.TargetMinute,
                    Category = string.IsNullOrEmpty(d.Category) ? null : d.Category
                };
                item.UpdateRemaining(now);
                Items.Add(item);
            }
        }
        catch { }
    }

    private void Save()
    {
        if (!Directory.Exists(DataDir))
            Directory.CreateDirectory(DataDir);

        var data = Items.Select(i => new CountdownData
        {
            Id = i.Id,
            CalendarEventId = i.CalendarEventId,
            Name = i.Name,
            TargetYear = i.TargetDate.Year,
            TargetMonth = i.TargetDate.Month,
            TargetDay = i.TargetDate.Day,
            IncludeTime = i.IncludeTime,
            TargetHour = i.TargetHour,
            TargetMinute = i.TargetMinute,
            Category = i.Category ?? ""
        }).ToList();

        File.WriteAllText(DataPath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }

    private class CountdownData
    {
        public string Id { get; set; } = string.Empty;
        public int CalendarEventId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int TargetYear { get; set; }
        public int TargetMonth { get; set; }
        public int TargetDay { get; set; }
        public bool IncludeTime { get; set; }
        public int TargetHour { get; set; }
        public int TargetMinute { get; set; }
        public string Category { get; set; } = "生日";
    }
}
