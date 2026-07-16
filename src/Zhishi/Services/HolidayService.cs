using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Zhishi.Core.Interfaces;
using Zhishi.Core.Models;

namespace Zhishi.Services;

public class HolidayService : IHolidayService
{
    private static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zhishi");
    private static readonly string CachePath = Path.Combine(DataDir, "holidays.json");

    private readonly HttpClient _httpClient = new();
    private readonly Dictionary<int, Dictionary<string, HolidayInfo>> _cache = new();
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private bool _loaded;

    public async Task<Dictionary<string, HolidayInfo>> GetHolidaysAsync(int year)
    {
        EnsureLoaded();

        if (_cache.TryGetValue(year, out var data))
            return data;

        // Fetch from API
        try
        {
            var json = await _httpClient.GetStringAsync(
                $"https://api.jiejiariapi.com/v1/holidays/{year}");
            var holidays = JsonSerializer.Deserialize<Dictionary<string, HolidayInfo>>(json, JsonOptions);
            if (holidays != null)
            {
                _cache[year] = holidays;
                SaveCache();
                return holidays;
            }
        }
        catch { /* Network or parse error — return empty */ }

        _cache[year] = new Dictionary<string, HolidayInfo>();
        return _cache[year];
    }

    public HolidayInfo? GetHoliday(DateTime date)
    {
        EnsureLoaded();

        var key = date.ToString("yyyy-MM-dd");
        if (_cache.TryGetValue(date.Year, out var yearData) &&
            yearData.TryGetValue(key, out var info))
            return info;

        return null;
    }

    private void EnsureLoaded()
    {
        if (_loaded) return;
        _loaded = true;

        try
        {
            if (File.Exists(CachePath))
            {
                var json = File.ReadAllText(CachePath);
                var all = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, HolidayInfo>>>(json, JsonOptions);
                if (all != null)
                {
                    foreach (var (yearStr, data) in all)
                    {
                        if (int.TryParse(yearStr, out var year))
                            _cache[year] = data;
                    }
                }
            }
        }
        catch { /* Corrupted cache — start fresh */ }
    }

    private void SaveCache()
    {
        try
        {
            if (!Directory.Exists(DataDir))
                Directory.CreateDirectory(DataDir);

            var serializable = new Dictionary<string, Dictionary<string, HolidayInfo>>();
            foreach (var (year, data) in _cache)
                serializable[year.ToString()] = data;

            var json = JsonSerializer.Serialize(serializable, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(CachePath, json);
        }
        catch { /* Silently fail */ }
    }
}
