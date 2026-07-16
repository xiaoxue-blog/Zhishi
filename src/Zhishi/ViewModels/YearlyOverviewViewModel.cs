using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zhishi.Core.Interfaces;
using Zhishi.Services;

namespace Zhishi.ViewModels;

public partial class YearlyEventItem : ObservableObject
{
    public int EventId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string DateDisplay => Date.ToString("M月d日 ddd");
    public string? TimeDisplay { get; set; }
    public string Color { get; set; } = "#4A90D9";
    public string? CategoryName { get; set; }
    public string? Description { get; set; }
    public string? Location { get; set; }
    public bool IsCountdown { get; set; }
    public bool IsAnniversary { get; set; }
    public DateTime? OriginalStartDate { get; set; }
    public bool AnniversaryIncludeToday { get; set; }

    public string TypeLabel
    {
        get
        {
            var type = IsCountdown ? "倒计时" : IsAnniversary ? "纪念日" : null;
            if (!string.IsNullOrEmpty(CategoryName))
                return type != null ? $"{type} · {CategoryName}" : CategoryName;
            return type ?? "";
        }
    }

    public bool HasTypeLabel => !string.IsNullOrEmpty(TypeLabel);
    public bool HasDescription => !string.IsNullOrEmpty(Description);
    public bool HasLocation => !string.IsNullOrEmpty(Location);
    public bool HasTimeDisplay => !string.IsNullOrEmpty(TimeDisplay);

    public string TypeBadgeBg => IsCountdown ? "#20FF9500" :
        IsAnniversary ? "#20FF2D55" : "#20007AFF";

    public string TypeBadgeFg => IsCountdown ? "#FF9500" :
        IsAnniversary ? "#FF2D55" : "#8E8E93";

    public string? DaysText
    {
        get
        {
            if (IsCountdown)
            {
                var diff = (Date.Date - DateTime.Today).Days;
                return diff < 0 ? "已过期" : diff == 0 ? "今天" : $"剩余 {diff} 天";
            }
            if (IsAnniversary && OriginalStartDate != null)
            {
                var diff = (DateTime.Today - OriginalStartDate.Value.Date).Days;
                if (AnniversaryIncludeToday) diff += 1;
                var days = Math.Max(0, diff);
                return $"已 {days:N0} 天";
            }
            return null;
        }
    }

    public string? NextDaysText
    {
        get
        {
            if (!IsAnniversary) return null;
            var diff = (Date.Date - DateTime.Today).Days;
            if (diff < 0)
            {
                var nextYear = new DateTime(Date.Year + 1, Date.Month, Date.Day);
                diff = (nextYear - DateTime.Today).Days;
            }
            return diff == 0 ? "今天" : $"下个纪念日还有 {diff} 天";
        }
    }

    public bool HasNextDaysText => NextDaysText != null;

    public bool HasDaysText => DaysText != null;
}

public partial class MonthGroup : ObservableObject
{
    public string MonthLabel { get; set; } = string.Empty;
    public ObservableCollection<YearlyEventItem> Events { get; } = new();
}

public partial class YearlyOverviewViewModel : ViewModelBase
{
    private readonly IEventRepository _eventRepo;
    private readonly IRecurrenceService _recurrenceService;
    private readonly AnniversaryViewModel _anniversaryVm;
    private readonly CountdownViewModel _countdownVm;

    private List<YearlyEventItem> _allYearEvents = new();

    [ObservableProperty]
    private ObservableCollection<MonthGroup> _monthGroups = new();

    [ObservableProperty]
    private bool _showUpcomingOnly = true;

    [ObservableProperty]
    private string _subtitle = string.Empty;

    [ObservableProperty]
    private bool _hasEvents;

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private string? _filterCategory;

    [ObservableProperty]
    private List<string> _filterCategories = new();

    [ObservableProperty]
    private bool _hasFilterCategories;

    partial void OnFilterCategoryChanged(string? value) => ApplyFilter();
    partial void OnFilterCategoriesChanged(List<string> value) => HasFilterCategories = value.Count > 0;

    public string ModeLabel => ShowUpcomingOnly ? "即将到来" : "全年";

    [RelayCommand]
    private void ToggleUpcoming() => ShowUpcomingOnly = true;

    [RelayCommand]
    private void ToggleAll() => ShowUpcomingOnly = false;

    [RelayCommand]
    private void SetFilter(string? category)
    {
        FilterCategory = FilterCategory == category ? null : category;
    }

    [RelayCommand]
    private async System.Threading.Tasks.Task DeleteEvent(int eventId)
    {
        if (eventId <= 0) return;
        try { await _eventRepo.DeleteAsync(eventId); }
        catch { }

        _allYearEvents.RemoveAll(e => e.EventId == eventId);
        ApplyFilter();
    }

    partial void OnShowUpcomingOnlyChanged(bool value)
    {
        OnPropertyChanged(nameof(ModeLabel));
        UpdateSubtitle();
        ApplyFilter();
    }

    public YearlyOverviewViewModel(
        IEventRepository eventRepo,
        IRecurrenceService recurrenceService,
        AnniversaryViewModel anniversaryVm,
        CountdownViewModel countdownVm)
    {
        _eventRepo = eventRepo;
        _recurrenceService = recurrenceService;
        _anniversaryVm = anniversaryVm;
        _countdownVm = countdownVm;
        CategorySettings.Changed += () =>
        {
            BuildFilterCategories();
            ApplyFilter();
        };
        UpdateSubtitle();
        _ = LoadEventsAsync();
    }

    private void UpdateSubtitle()
    {
        Subtitle = $"{DateTime.Today.Year} · {ModeLabel}";
    }

    private async System.Threading.Tasks.Task LoadEventsAsync()
    {
        IsLoading = true;
        var year = DateTime.Today.Year;
        var yearStart = new DateTime(year, 1, 1);
        var yearEnd = new DateTime(year, 12, 31, 23, 59, 59);

        var events = await _eventRepo.GetByDateRangeAsync(yearStart, yearEnd);

        // Build lookups from anniversary and countdown ViewModels (already loaded)
        var annLookup = _anniversaryVm.Items.ToDictionary(i => i.Name, i => i);
        var cdLookup = _countdownVm.Items.ToDictionary(i => i.Name, i => i);

        var items = new List<YearlyEventItem>();

        foreach (var evt in events)
        {
            var color = evt.Color ?? (evt.EventCategoryName != null ? Services.CategorySettings.Instance.GetColor(evt.EventCategoryName) : null) ?? evt.Category?.Color ?? "#4A90D9";

            annLookup.TryGetValue(evt.Title, out var annItem);
            cdLookup.TryGetValue(evt.Title, out var cdItem);

            // Resolve category: EventCategoryName > DB Category > anniversary item > countdown item
            var categoryName = evt.EventCategoryName
                ?? evt.Category?.Name
                ?? annItem?.Category
                ?? cdItem?.Category;

            if (!string.IsNullOrEmpty(evt.RecurrenceRule))
            {
                var occurrences = _recurrenceService.ExpandOccurrences(evt, yearStart, yearEnd);
                foreach (var date in occurrences)
                {
                    items.Add(new YearlyEventItem
                    {
                        EventId = evt.Id,
                        Title = evt.Title,
                        Date = date,
                        TimeDisplay = evt.IsAllDay ? null : evt.StartTime.ToString("HH:mm"),
                        Color = color,
                        CategoryName = categoryName,
                        Description = evt.Description,
                        Location = evt.Location,
                        IsCountdown = evt.IsCountdown,
                        IsAnniversary = evt.IsAnniversary,
                        OriginalStartDate = annItem != null ? annItem.StartDate.Date : null,
                        AnniversaryIncludeToday = annItem?.IncludeToday ?? true
                    });
                }
            }
            else
            {
                items.Add(new YearlyEventItem
                {
                    EventId = evt.Id,
                    Title = evt.Title,
                    Date = evt.StartTime.Date,
                    TimeDisplay = evt.IsAllDay ? null : evt.StartTime.ToString("HH:mm"),
                    Color = color,
                    CategoryName = categoryName,
                    Description = evt.Description,
                    Location = evt.Location,
                    IsCountdown = evt.IsCountdown,
                    IsAnniversary = evt.IsAnniversary,
                    OriginalStartDate = annItem != null ? annItem.StartDate.Date : null,
                    AnniversaryIncludeToday = annItem?.IncludeToday ?? true
                });
            }
        }

        _allYearEvents = items.OrderBy(i => i.Date).ThenBy(i => i.TimeDisplay ?? "").ToList();
        BuildFilterCategories();
        ApplyFilter();
        IsLoading = false;
    }

    private void BuildFilterCategories()
    {
        var cats = new List<string>();
        if (_allYearEvents.Any(e => e.IsCountdown)) cats.Add("倒计时");
        if (_allYearEvents.Any(e => e.IsAnniversary)) cats.Add("纪念日");
        cats.AddRange(CategorySettings.Instance.All);
        FilterCategories = cats;
    }

    private static Dictionary<string, AnniversaryInfo> LoadAnniversaryLookup()
    {
        var result = new Dictionary<string, AnniversaryInfo>();
        try
        {
            var dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zhishi");
            var dataPath = Path.Combine(dataDir, "anniversaries.json");
            if (!File.Exists(dataPath)) return result;

            var json = File.ReadAllText(dataPath);
            using var doc = JsonDocument.Parse(json);
            foreach (var elem in doc.RootElement.EnumerateArray())
            {
                var name = elem.GetProperty("Name").GetString() ?? "";
                if (string.IsNullOrEmpty(name)) continue;
                var cat = elem.TryGetProperty("Category", out var cp) ? cp.GetString() ?? "" : "";
                var incToday = elem.TryGetProperty("IncludeToday", out var ip) ? ip.GetBoolean() : true;
                result[name] = new AnniversaryInfo
                {
                    Name = name,
                    StartYear = elem.GetProperty("StartYear").GetInt32(),
                    StartMonth = elem.GetProperty("StartMonth").GetInt32(),
                    StartDay = elem.GetProperty("StartDay").GetInt32(),
                    IncludeToday = incToday,
                    Category = cat
                };
            }
        }
        catch { }
        return result;
    }

    private static Dictionary<string, CountdownInfo> LoadCountdownLookup()
    {
        var result = new Dictionary<string, CountdownInfo>();
        try
        {
            var dataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zhishi");
            var dataPath = Path.Combine(dataDir, "countdowns.json");
            if (!File.Exists(dataPath)) return result;

            var json = File.ReadAllText(dataPath);
            using var doc = JsonDocument.Parse(json);
            foreach (var elem in doc.RootElement.EnumerateArray())
            {
                var name = elem.GetProperty("Name").GetString() ?? "";
                if (string.IsNullOrEmpty(name)) continue;
                var cat = elem.TryGetProperty("Category", out var cp) ? cp.GetString() ?? "" : "";
                result[name] = new CountdownInfo { Name = name, Category = cat };
            }
        }
        catch { }
        return result;
    }

    private class AnniversaryInfo
    {
        public string Name { get; set; } = string.Empty;
        public int StartYear { get; set; }
        public int StartMonth { get; set; }
        public int StartDay { get; set; }
        public bool IncludeToday { get; set; } = true;
        public string Category { get; set; } = string.Empty;

        public DateTime StartDate => new DateTime(StartYear, StartMonth, StartDay);
    }

    private class CountdownInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
    }

    private void ApplyFilter()
    {
        IEnumerable<YearlyEventItem> query = _allYearEvents;

        if (ShowUpcomingOnly)
            query = query.Where(e => e.Date >= DateTime.Today.Date);

        if (FilterCategory != null)
        {
            query = FilterCategory switch
            {
                "倒计时" => query.Where(e => e.IsCountdown),
                "纪念日" => query.Where(e => e.IsAnniversary),
                _ => query.Where(e => e.CategoryName == FilterCategory)
            };
        }

        var filtered = query.ToList();

        var groups = filtered
            .GroupBy(e => e.Date.Month)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var group = new MonthGroup { MonthLabel = $"{g.Key}月" };
                foreach (var item in g)
                    group.Events.Add(item);
                return group;
            })
            .ToList();

        MonthGroups = new ObservableCollection<MonthGroup>(groups);
        HasEvents = filtered.Count > 0;
    }
}
