using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Zhishi.Services;

public class CustomHolidayItem
{
    public int Month { get; set; }
    public int Day { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#5AC8FA";
}

public class CustomHolidaySettings
{
    public const int MaxCustom = 20;
    public const int MaxNameLength = 10;

    private static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zhishi");
    private static readonly string DataPath = Path.Combine(DataDir, "custom_holidays.json");

    public static CustomHolidaySettings Instance { get; } = new();

    public static event Action? Changed;

    public List<CustomHolidayItem> AllItems { get; private set; } = new();
    public bool CanAdd => AllItems.Count < MaxCustom;

    private CustomHolidaySettings()
    {
        Load();
    }

    public bool Add(int month, int day, string name, string? color = null)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        if (name.Length > MaxNameLength) return false;
        if (month < 1 || month > 12) return false;
        if (day < 1 || day > 31) return false;
        if (AllItems.Any(h => h.Name == name.Trim() && h.Month == month && h.Day == day)) return false;
        if (!CanAdd) return false;

        var palette = CategorySettings.CustomPalette;
        var actualColor = color ?? palette[AllItems.Count % palette.Length];

        AllItems.Add(new CustomHolidayItem
        {
            Month = month,
            Day = day,
            Name = name.Trim(),
            Color = actualColor
        });

        Save();
        Changed?.Invoke();
        return true;
    }

    public bool Remove(string name)
    {
        var item = AllItems.FirstOrDefault(h => h.Name == name);
        if (item == null) return false;

        AllItems.Remove(item);
        Save();
        Changed?.Invoke();
        return true;
    }

    /// <summary>Returns the custom holiday for a given month/day, or null.</summary>
    public CustomHolidayItem? GetHoliday(int month, int day)
    {
        return AllItems.FirstOrDefault(h => h.Month == month && h.Day == day);
    }

    /// <summary>Returns all custom holidays for a given month/day.</summary>
    public List<CustomHolidayItem> GetHolidays(int month, int day)
    {
        return AllItems.Where(h => h.Month == month && h.Day == day).ToList();
    }

    private void Load()
    {
        try
        {
            if (File.Exists(DataPath))
            {
                var json = File.ReadAllText(DataPath);
                var items = JsonSerializer.Deserialize<List<CustomHolidayItem>>(json);
                if (items != null)
                    AllItems = items;
            }
        }
        catch { /* Silently fail */ }
    }

    private void Save()
    {
        try
        {
            if (!Directory.Exists(DataDir))
                Directory.CreateDirectory(DataDir);

            var json = JsonSerializer.Serialize(AllItems, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(DataPath, json);
        }
        catch { /* Silently fail */ }
    }
}
