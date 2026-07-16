using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zhishi.Core.Interfaces;
using Zhishi.Core.Models;
using Zhishi.Services;

namespace Zhishi.ViewModels;

public partial class AnniversaryItem : ObservableObject
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];

    /// <summary>ID of the linked recurring CalendarEvent in the database.</summary>
    public int CalendarEventId { get; set; }

    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private DateTimeOffset _startDate = DateTime.Today.AddDays(-365);

    [ObservableProperty]
    private string _daysCount = "0";

    [ObservableProperty]
    private bool _includeToday = true;

    [ObservableProperty]
    private string? _customColor;

    partial void OnCustomColorChanged(string? value)
    {
        OnPropertyChanged(nameof(AccentColor));
    }

    partial void OnCategoryChanged(string? value)
    {
        OnPropertyChanged(nameof(AccentColor));
    }

    [ObservableProperty]
    private string _detailText = string.Empty;

    [ObservableProperty]
    private string? _category;

    [ObservableProperty]
    private string _nextDaysText = string.Empty;

    public string StartDateDisplay => StartDate.ToString("yyyy年 M月 d日");
    public string IncludeTodayDisplay => IncludeToday ? "含当天" : "不含当天";

    public string AccentColor => CustomColor
        ?? (Category != null ? CategorySettings.Instance.GetColor(Category) : null)
        ?? "#007AFF";

    public int DaysCountNum { get; set; }

    public void Update(DateTime now)
    {
        var start = StartDate.Date;
        var diff = (now.Date - start).Days;
        if (IncludeToday) diff += 1;
        DaysCountNum = Math.Max(0, diff);
        DaysCount = DaysCountNum.ToString("N0");
        OnPropertyChanged(nameof(AccentColor));
        OnPropertyChanged(nameof(StartDateDisplay));

        var years = DaysCountNum / 365;
        var remainingDays = DaysCountNum % 365;

        if (years > 0 && remainingDays > 0)
            DetailText = $"约 {years} 年 {remainingDays} 天";
        else if (years > 0)
            DetailText = $"约 {years} 年";
        else
            DetailText = "";

        // Calculate days until next anniversary
        var thisYear = new DateTime(now.Year, start.Month, start.Day);
        int nextDiff;
        if (thisYear >= now.Date)
            nextDiff = (thisYear - now.Date).Days;
        else
        {
            var nextYear = new DateTime(now.Year + 1, start.Month, start.Day);
            nextDiff = (nextYear - now.Date).Days;
        }
        NextDaysText = nextDiff == 0 ? "今天" : $"下个纪念日还有 {nextDiff} 天";
    }
}

public partial class AnniversaryViewModel : ViewModelBase
{
    private static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zhishi");
    private static readonly string DataPath = Path.Combine(DataDir, "anniversaries.json");

    private readonly IEventRepository _eventRepo;
    private string? _editingId;

    [ObservableProperty]
    private ObservableCollection<AnniversaryItem> _items = new();

    [ObservableProperty]
    private ObservableCollection<AnniversaryItem> _filteredItems = new();

    [ObservableProperty]
    private string? _filterCategory;

    public List<string> Categories { get; set; } = new(CategorySettings.Instance.All);

    [ObservableProperty]
    private string _newCategoryName = string.Empty;

    [ObservableProperty]
    private bool _canAddCategory = true;

    partial void OnFilterCategoryChanged(string? value) => ApplyFilter();

    public bool HasItems => Items.Count > 0;

    public bool IsEditing => _editingId != null;
    public string FormTitle => IsEditing ? "编辑纪念日" : "添加纪念日";
    public string SubmitButtonText => IsEditing ? "保存修改" : "添加";

    // ---- Form fields ----
    [ObservableProperty]
    private string _newName = string.Empty;

    [ObservableProperty]
    private int _newStartYear = DateTime.Today.Year - 1;

    [ObservableProperty]
    private int _newStartMonth = DateTime.Today.Month;

    [ObservableProperty]
    private int _newStartDay = DateTime.Today.Day;

    [ObservableProperty]
    private bool _newIncludeToday = true;

    [ObservableProperty]
    private string? _newCustomColor;

    [ObservableProperty]
    private string? _newCategory;

    [ObservableProperty]
    private List<int> _newStartDays = Enumerable.Range(1, DateTime.DaysInMonth(DateTime.Today.Year - 1, DateTime.Today.Month)).ToList();

    public List<int> Years { get; } = Enumerable.Range(DateTime.Today.Year - 30, 31).Reverse().ToList();
    public List<int> Months { get; } = Enumerable.Range(1, 12).ToList();

    public List<string> PresetColors { get; } = new()
    {
        "#007AFF", "#34C759", "#FF9500", "#FF3B30",
        "#AF52DE", "#FF6B6B", "#5AC8FA", "#FFCC00",
        "#8E8E93", "#4A90D9", "#7ED321", "#D0021B",
        "#F5A623", "#50E3C2", "#B8E986"
    };

    partial void OnNewStartMonthChanged(int value) => UpdateNewStartDays();
    partial void OnNewStartYearChanged(int value) => UpdateNewStartDays();

    private void UpdateNewStartDays()
    {
        var max = DateTime.DaysInMonth(NewStartYear, NewStartMonth);
        NewStartDays = Enumerable.Range(1, max).ToList();
        if (NewStartDay > max) NewStartDay = max;
    }

    public AnniversaryViewModel(IEventRepository eventRepo)
    {
        _eventRepo = eventRepo;
        CategorySettings.Changed += () =>
        {
            Categories = CategorySettings.Instance.All;
            OnPropertyChanged(nameof(Categories));
            CanAddCategory = CategorySettings.Instance.CanAdd;
        };
        Items.CollectionChanged += (s, e) => { OnPropertyChanged(nameof(HasItems)); ApplyFilter(); };
        Load();
    }

    private void ApplyFilter()
    {
        var filtered = FilterCategory == null
            ? Items.ToList()
            : Items.Where(i => i.Category == FilterCategory).ToList();

        FilteredItems = new ObservableCollection<AnniversaryItem>(filtered);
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
            OnPropertyChanged(nameof(Categories));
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
            OnPropertyChanged(nameof(Categories));
            CanAddCategory = CategorySettings.Instance.CanAdd;
            if (NewCategory == name)
                NewCategory = null;
        }
    }

    [RelayCommand]
    private void SelectColor(string color)
    {
        NewCustomColor = NewCustomColor == color ? null : color;
    }

    [RelayCommand]
    private void EditAnniversary(string id)
    {
        var item = Items.FirstOrDefault(i => i.Id == id);
        if (item == null) return;

        _editingId = id;
        NewName = item.Name;
        NewStartYear = item.StartDate.Year;
        NewStartMonth = item.StartDate.Month;
        NewStartDay = item.StartDate.Day;
        NewIncludeToday = item.IncludeToday;
        NewCustomColor = item.CustomColor;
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
    private void Submit()
    {
        if (string.IsNullOrWhiteSpace(NewName)) return;

        var d = Math.Min(NewStartDay, DateTime.DaysInMonth(NewStartYear, NewStartMonth));
        var date = new DateTimeOffset(NewStartYear, NewStartMonth, d, 0, 0, 0, TimeSpan.Zero);

        if (_editingId != null)
        {
            var item = Items.FirstOrDefault(i => i.Id == _editingId);
            if (item != null)
            {
                item.Name = NewName.Trim();
                item.StartDate = date;
                item.IncludeToday = NewIncludeToday;
                item.CustomColor = NewCustomColor;
                item.Category = NewCategory;
                item.Update(DateTime.Now);
                _ = SyncCalendarEventAsync(item);
            }
            _editingId = null;
        }
        else
        {
            var item = new AnniversaryItem
            {
                Name = NewName.Trim(),
                StartDate = date,
                IncludeToday = NewIncludeToday,
                CustomColor = NewCustomColor,
                Category = NewCategory
            };
            item.Update(DateTime.Now);
            Items.Insert(0, item);
            _ = CreateCalendarEventAsync(item);
        }

        ResetForm();

        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(FormTitle));
        OnPropertyChanged(nameof(SubmitButtonText));

        Save();
    }

    [RelayCommand]
    private async System.Threading.Tasks.Task RemoveAnniversary(string id)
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

    private async System.Threading.Tasks.Task CreateCalendarEventAsync(AnniversaryItem item)
    {
        var day = item.StartDate.Date;
        var evt = new CalendarEvent
        {
            Title = item.Name,
            StartTime = day,
            EndTime = day.AddDays(1),
            IsAllDay = true,
            Color = item.AccentColor,
            IsAnniversary = true,
            RecurrenceRule = $"FREQ=YEARLY;BYMONTH={day.Month};BYMONTHDAY={day.Day}"
        };
        var created = await _eventRepo.AddAsync(evt);
        item.CalendarEventId = created.Id;
        Save();
    }

    private async System.Threading.Tasks.Task SyncCalendarEventAsync(AnniversaryItem item)
    {
        if (item.CalendarEventId <= 0) return;

        try
        {
            var evt = await _eventRepo.GetByIdAsync(item.CalendarEventId);
            if (evt == null) return;

            var day = item.StartDate.Date;
            evt.Title = item.Name;
            evt.StartTime = day;
            evt.EndTime = day.AddDays(1);
            evt.Color = item.AccentColor;
            evt.RecurrenceRule = $"FREQ=YEARLY;BYMONTH={day.Month};BYMONTHDAY={day.Day}";
            await _eventRepo.UpdateAsync(evt);
        }
        catch { }
    }

    [RelayCommand]
    private void ResetForm()
    {
        NewName = string.Empty;
        NewStartYear = DateTime.Today.Year - 1;
        NewStartMonth = DateTime.Today.Month;
        NewStartDay = DateTime.Today.Day;
        NewIncludeToday = true;
        NewCustomColor = null;
        NewCategory = null;
    }

    private void Load()
    {
        if (!File.Exists(DataPath)) return;

        try
        {
            var json = File.ReadAllText(DataPath);
            var saved = JsonSerializer.Deserialize<List<AnniversaryData>>(json);
            if (saved == null) return;

            var now = DateTime.Now;
            foreach (var d in saved)
            {
                var item = new AnniversaryItem
                {
                    Id = d.Id,
                    CalendarEventId = d.CalendarEventId,
                    Name = d.Name,
                    StartDate = new DateTimeOffset(d.StartYear, d.StartMonth, d.StartDay, 0, 0, 0, TimeSpan.Zero),
                    IncludeToday = d.IncludeToday,
                    CustomColor = d.CustomColor,
                    Category = string.IsNullOrEmpty(d.Category) ? null : d.Category
                };
                item.Update(now);
                Items.Add(item);
            }
        }
        catch { }
    }

    private void Save()
    {
        if (!Directory.Exists(DataDir))
            Directory.CreateDirectory(DataDir);

        var data = Items.Select(i => new AnniversaryData
        {
            Id = i.Id,
            CalendarEventId = i.CalendarEventId,
            Name = i.Name,
            StartYear = i.StartDate.Year,
            StartMonth = i.StartDate.Month,
            StartDay = i.StartDate.Day,
            IncludeToday = i.IncludeToday,
            CustomColor = i.CustomColor,
            Category = i.Category ?? ""
        }).ToList();

        File.WriteAllText(DataPath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }

    private class AnniversaryData
    {
        public string Id { get; set; } = string.Empty;
        public int CalendarEventId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int StartYear { get; set; }
        public int StartMonth { get; set; }
        public int StartDay { get; set; }
        public bool IncludeToday { get; set; } = true;
        public string? CustomColor { get; set; }
        public string Category { get; set; } = "生日";
    }
}
