using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zhishi.Core.Models;
using Zhishi.Data;

namespace Zhishi.Services;

public class CategoryInfo
{
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#007AFF";
    public bool IsDefault { get; set; }
}

public class CategorySettings
{
    public const int MaxCustom = 7;
    public const int MaxNameLength = 7;

    /// <summary>Color palette for user-added custom categories.</summary>
    public static readonly string[] CustomPalette =
    {
        "#5AC8FA", "#FF6B6B", "#FFD60A", "#30D158",
        "#BF5AF2", "#FF9F0A", "#FF2D55"
    };

    private static IServiceProvider? _services;

    public static CategorySettings Instance { get; } = new();

    /// <summary>Fires when categories are added or removed.</summary>
    public static event Action? Changed;

    /// <summary>All categories as CategoryInfo (with color).</summary>
    public List<CategoryInfo> AllItems { get; private set; } = new();

    /// <summary>All category names (defaults first, then custom).</summary>
    public List<string> All => AllItems.Select(i => i.Name).ToList();

    public bool CanAdd => AllItems.Count(i => !i.IsDefault) < MaxCustom;

    /// <summary>Get the color for a category name.</summary>
    public string GetColor(string name) =>
        AllItems.FirstOrDefault(i => i.Name == name)?.Color ?? "#007AFF";

    /// <summary>Initialize from database. Call once at app startup.</summary>
    public void Initialize(IServiceProvider services)
    {
        _services = services;
        LoadFromDb();
    }

    public bool Add(string name, string? color = null)
    {
        name = name.Trim();
        if (string.IsNullOrEmpty(name)) return false;
        if (name.Length > MaxNameLength) name = name[..MaxNameLength];
        if (!CanAdd) return false;
        if (All.Contains(name)) return false;

        if (_services == null) return false;

        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ZhishiDbContext>();

        var nextSortOrder = AllItems.Count;
        // Use provided color, or pick from palette
        color ??= CustomPalette[AllItems.Count(i => !i.IsDefault) % CustomPalette.Length];

        var entity = new EventCategory
        {
            Name = name,
            Color = color,
            IsDefault = false,
            SortOrder = nextSortOrder
        };

        db.EventCategories.Add(entity);
        db.SaveChanges();

        AllItems.Add(new CategoryInfo { Name = name, Color = color, IsDefault = false });
        Changed?.Invoke();
        return true;
    }

    public bool Remove(string name)
    {
        var item = AllItems.FirstOrDefault(i => i.Name == name && !i.IsDefault);
        if (item == null || _services == null) return false;

        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ZhishiDbContext>();

        var entity = db.EventCategories.FirstOrDefault(e => e.Name == name);
        if (entity != null)
        {
            db.EventCategories.Remove(entity);
            db.SaveChanges();
        }

        AllItems.Remove(item);
        Changed?.Invoke();
        return true;
    }

    private void LoadFromDb()
    {
        if (_services == null) return;

        try
        {
            using var scope = _services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ZhishiDbContext>();
            var entities = db.EventCategories.OrderBy(e => e.SortOrder).ThenBy(e => e.Id).ToList();

            AllItems = entities.Select(e => new CategoryInfo
            {
                Name = e.Name,
                Color = e.Color,
                IsDefault = e.IsDefault
            }).ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[CategorySettings] LoadFromDb error: {ex.Message}");
            AllItems = new();
        }
    }
}
