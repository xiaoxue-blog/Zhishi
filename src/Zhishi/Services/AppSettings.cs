using System;
using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Zhishi.Services;

public enum EventDisplayStyle
{
    DotAndTitle,
    ColorBlock
}

public enum WeekStartDay
{
    Monday,
    Sunday
}

public partial class AppSettings : ObservableObject
{
    private static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zhishi");
    private static readonly string DataPath = Path.Combine(DataDir, "settings.json");

    public static AppSettings Instance { get; } = Load();

    [ObservableProperty]
    private EventDisplayStyle _eventDisplayStyle = EventDisplayStyle.DotAndTitle;

    [ObservableProperty]
    private WeekStartDay _weekStartDay = WeekStartDay.Monday;

    [ObservableProperty]
    private bool _showLunarCalendar = true;

    [ObservableProperty]
    private int _appIconIndex;

    partial void OnEventDisplayStyleChanged(EventDisplayStyle value) => Save();
    partial void OnWeekStartDayChanged(WeekStartDay value) => Save();
    partial void OnShowLunarCalendarChanged(bool value) => Save();
    partial void OnAppIconIndexChanged(int value) => Save();

    private static AppSettings Load()
    {
        try
        {
            if (File.Exists(DataPath))
            {
                var json = File.ReadAllText(DataPath);
                var data = JsonSerializer.Deserialize<SettingsData>(json);
                if (data != null)
                {
                    return new AppSettings
                    {
                        EventDisplayStyle = data.EventDisplayStyle,
                        WeekStartDay = data.WeekStartDay,
                        ShowLunarCalendar = data.ShowLunarCalendar,
                        AppIconIndex = data.AppIconIndex
                    };
                }
            }
        }
        catch { }
        return new AppSettings();
    }

    private void Save()
    {
        try
        {
            if (!Directory.Exists(DataDir))
                Directory.CreateDirectory(DataDir);

            var data = new SettingsData
            {
                EventDisplayStyle = EventDisplayStyle,
                WeekStartDay = WeekStartDay,
                ShowLunarCalendar = ShowLunarCalendar,
                AppIconIndex = AppIconIndex
            };
            File.WriteAllText(DataPath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }
    }

    private class SettingsData
    {
        public EventDisplayStyle EventDisplayStyle { get; set; }
        public WeekStartDay WeekStartDay { get; set; }
        public bool ShowLunarCalendar { get; set; } = true;
        public int AppIconIndex { get; set; }
    }
}
