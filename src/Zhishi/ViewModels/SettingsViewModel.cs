using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Zhishi.Services;

namespace Zhishi.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    [ObservableProperty]
    private int _selectedThemeIndex;

    [ObservableProperty]
    private bool _enableNotifications = true;

    [ObservableProperty]
    private int _defaultReminderIndex;

    [ObservableProperty]
    private int _eventDisplayStyleIndex;

    [ObservableProperty]
    private int _weekStartDayIndex;

    [ObservableProperty]
    private bool _showLunarCalendar;

    [ObservableProperty]
    private int _appIconIndex;

    [ObservableProperty]
    private string _newCategoryName = string.Empty;

    [ObservableProperty]
    private string? _newCategoryColor;

    [ObservableProperty]
    private List<string> _categories = CategorySettings.Instance.All;

    [ObservableProperty]
    private bool _canAddCategory = CategorySettings.Instance.CanAdd;

    // Custom holidays
    [ObservableProperty]
    private DateTime? _newHolidayDate = DateTime.Today;

    [ObservableProperty]
    private string _newHolidayName = string.Empty;

    [ObservableProperty]
    private string? _newHolidayColor;

    [ObservableProperty]
    private List<CustomHolidayItem> _customHolidays = CustomHolidaySettings.Instance.AllItems;

    [ObservableProperty]
    private bool _canAddHoliday = CustomHolidaySettings.Instance.CanAdd;

    public SettingsViewModel()
    {
        var current = Application.Current?.RequestedThemeVariant;
        if (current == ThemeVariant.Light) SelectedThemeIndex = 1;
        else if (current == ThemeVariant.Dark) SelectedThemeIndex = 2;
        else SelectedThemeIndex = 0;

        EventDisplayStyleIndex = (int)AppSettings.Instance.EventDisplayStyle;
        WeekStartDayIndex = (int)AppSettings.Instance.WeekStartDay;
        ShowLunarCalendar = AppSettings.Instance.ShowLunarCalendar;
        AppIconIndex = AppSettings.Instance.AppIconIndex;
    }

    partial void OnSelectedThemeIndexChanged(int value)
    {
        if (Application.Current == null) return;

        Application.Current.RequestedThemeVariant = value switch
        {
            1 => ThemeVariant.Light,
            2 => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }

    partial void OnEventDisplayStyleIndexChanged(int value)
    {
        AppSettings.Instance.EventDisplayStyle = (EventDisplayStyle)value;
    }

    partial void OnWeekStartDayIndexChanged(int value)
    {
        AppSettings.Instance.WeekStartDay = (WeekStartDay)value;
    }

    partial void OnShowLunarCalendarChanged(bool value)
    {
        AppSettings.Instance.ShowLunarCalendar = value;
    }

    partial void OnAppIconIndexChanged(int value)
    {
        AppSettings.Instance.AppIconIndex = value;
        ApplyDockIcon(value);
    }

    private static readonly string[] IconAssetNames = { "ZhishiLogo.png", "logo01.png" };
    private const int MaxCustomIcons = 3;
    private static readonly string DataDir = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zhishi");

    private static string CustomIconPath(int slot) => System.IO.Path.Combine(DataDir, $"custom_icon_{slot}.png");

    public int CustomIconCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < MaxCustomIcons; i++)
                if (System.IO.File.Exists(CustomIconPath(i))) count++;
            return count;
        }
    }

    public bool CanAddCustomIcon => CustomIconCount < MaxCustomIcons;

    public Avalonia.Media.Imaging.Bitmap? GetCustomIconPreview(int slot)
    {
        var path = CustomIconPath(slot);
        if (!System.IO.File.Exists(path)) return null;
        try { return new Avalonia.Media.Imaging.Bitmap(path); }
        catch { return null; }
    }

    [RelayCommand]
    private async System.Threading.Tasks.Task PickCustomIconAsync()
    {
        if (!CanAddCustomIcon) return;

        var window = Avalonia.Application.Current?.ApplicationLifetime
            is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop
            ? desktop.MainWindow : null;
        if (window == null) return;

        var result = await window.StorageProvider.OpenFilePickerAsync(
            new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = "选择图标文件",
                FileTypeFilter = new[]
                {
                    new Avalonia.Platform.Storage.FilePickerFileType("图片")
                    {
                        Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.icns" }
                    }
                },
                AllowMultiple = false
            });

        if (result == null || result.Count == 0) return;

        try
        {
            // Find next empty slot
            int slot = -1;
            for (int i = 0; i < MaxCustomIcons; i++)
                if (!System.IO.File.Exists(CustomIconPath(i))) { slot = i; break; }
            if (slot < 0) return;

            if (!System.IO.Directory.Exists(DataDir))
                System.IO.Directory.CreateDirectory(DataDir);
            System.IO.File.Copy(result[0].Path.LocalPath, CustomIconPath(slot), overwrite: true);
            RefreshCustomIcons();
            AppIconIndex = IconAssetNames.Length + slot; // index 2, 3, or 4
        }
        catch { }
    }

    [RelayCommand]
    private void DeleteCustomIcon(int slot)
    {
        if (slot < 0 || slot >= MaxCustomIcons) return;
        try { System.IO.File.Delete(CustomIconPath(slot)); } catch { }

        // Shift remaining icons down to fill the gap
        for (int i = slot; i < MaxCustomIcons - 1; i++)
        {
            var next = CustomIconPath(i + 1);
            if (System.IO.File.Exists(next))
                System.IO.File.Move(next, CustomIconPath(i), overwrite: true);
            else
                break;
        }

        // If current selection was deleted or shifted, fall back to default
        if (AppIconIndex >= IconAssetNames.Length)
            AppIconIndex = 0;

        RefreshCustomIcons();
    }

    private void RefreshCustomIcons()
    {
        OnPropertyChanged(nameof(CustomIconCount));
        OnPropertyChanged(nameof(CanAddCustomIcon));
        for (int i = 0; i < MaxCustomIcons; i++)
            OnPropertyChanged($"CustomPreview{i}");
        // Notify code-behind to rebuild icon row
        OnPropertyChanged("CustomIconsChanged");
    }

    public static void ApplyDockIcon(int index)
    {
        if (index < 0) return;
        try
        {
            if (!System.IO.Directory.Exists(DataDir))
                System.IO.Directory.CreateDirectory(DataDir);

            string iconPath;
            if (index >= IconAssetNames.Length)
            {
                // Custom icon: index 2,3,4 → slot 0,1,2
                int slot = index - IconAssetNames.Length;
                if (slot < 0 || slot >= MaxCustomIcons) return;
                iconPath = CustomIconPath(slot);
                if (!System.IO.File.Exists(iconPath)) return;
            }
            else
            {
                iconPath = System.IO.Path.Combine(DataDir, $"app_icon_{index}.png");
                var uri = new System.Uri($"avares://Zhishi/Assets/{IconAssetNames[index]}");
                using (var stream = Avalonia.Platform.AssetLoader.Open(uri))
                using (var fs = System.IO.File.Create(iconPath))
                {
                    stream.CopyTo(fs);
                }
            }

            if (!System.IO.File.Exists(iconPath)) return;

            // Create NSString from path, then [[NSImage alloc] initWithContentsOfFile: nsStringPath]
            var nsApp = App.GetNSApp();
            var nsImageClass = App.ObjCGetClass("NSImage");
            var nsStringClass = App.ObjCGetClass("NSString");
            var nsImage = App.ObjCMsgSend(nsImageClass, App.ObjCSelRegister("alloc"));

            // NSString path = [NSString stringWithUTF8String: iconPath]
            var pathPtr = System.Runtime.InteropServices.Marshal.StringToHGlobalAuto(iconPath);
            IntPtr nsPath;
            try
            {
                nsPath = App.ObjCMsgSendPtr(nsStringClass, App.ObjCSelRegister("stringWithUTF8String:"), pathPtr);
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.FreeHGlobal(pathPtr);
            }

            // [nsImage initWithContentsOfFile: nsPath]
            nsImage = App.ObjCMsgSendPtr(nsImage, App.ObjCSelRegister("initWithContentsOfFile:"), nsPath);
            if (nsImage != IntPtr.Zero)
                App.ObjCMsgSendPtr(nsApp, App.ObjCSelRegister("setApplicationIconImage:"), nsImage);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DEBUG] ApplyDockIcon error: {ex.Message}");
        }
    }

    [RelayCommand]
    private void AddCategory()
    {
        if (CategorySettings.Instance.Add(NewCategoryName, NewCategoryColor))
        {
            Categories = CategorySettings.Instance.All;
            NewCategoryName = string.Empty;
            NewCategoryColor = null;
            CanAddCategory = CategorySettings.Instance.CanAdd;
        }
    }

    [RelayCommand]
    private void SelectCategoryColor(string? color)
    {
        NewCategoryColor = NewCategoryColor == color ? null : color;
    }

    [RelayCommand]
    private void RemoveCategory(string name)
    {
        if (CategorySettings.Instance.Remove(name))
        {
            Categories = CategorySettings.Instance.All;
            CanAddCategory = CategorySettings.Instance.CanAdd;
        }
    }

    [RelayCommand]
    private void AddHoliday()
    {
        if (NewHolidayDate == null) return;
        if (CustomHolidaySettings.Instance.Add(NewHolidayDate.Value.Month, NewHolidayDate.Value.Day, NewHolidayName, NewHolidayColor))
        {
            CustomHolidays = new List<CustomHolidayItem>(CustomHolidaySettings.Instance.AllItems);
            OnPropertyChanged(nameof(CustomHolidays));
            NewHolidayName = string.Empty;
            NewHolidayColor = null;
            CanAddHoliday = CustomHolidaySettings.Instance.CanAdd;
        }
    }

    [RelayCommand]
    private void SelectHolidayColor(string? color)
    {
        NewHolidayColor = NewHolidayColor == color ? null : color;
    }

    [RelayCommand]
    private void RemoveHoliday(string name)
    {
        if (CustomHolidaySettings.Instance.Remove(name))
        {
            CustomHolidays = new List<CustomHolidayItem>(CustomHolidaySettings.Instance.AllItems);
            OnPropertyChanged(nameof(CustomHolidays));
            CanAddHoliday = CustomHolidaySettings.Instance.CanAdd;
        }
    }

    [RelayCommand]
    private void ShowAbout()
    {
        var lifetime = Avalonia.Application.Current?.ApplicationLifetime
            as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime;
        if (lifetime?.MainWindow == null) return;
        var about = new Views.AboutWindow();
        about.ShowDialog(lifetime.MainWindow);
    }

    [RelayCommand]
    private void ResetAllSettings()
    {
        SelectedThemeIndex = 0;
        EnableNotifications = true;
        DefaultReminderIndex = 0;
        EventDisplayStyleIndex = 0;
        WeekStartDayIndex = 0;
        ShowLunarCalendar = true;
    }
}
