using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Zhishi.ViewModels;

namespace Zhishi.Views;

public partial class MainWindow : Window
{
    private bool _hiddenByClose;
    internal static bool ForceQuit;

    public MainWindow()
    {
        InitializeComponent();

        ShowActivated = false;

        // Close button hides the entire app (standard macOS Cmd+H behavior)
        Closing += (_, e) =>
        {
            Console.WriteLine($"[DEBUG] Closing event fired. ForceQuit={ForceQuit}");
            if (ForceQuit) return;
            e.Cancel = true;
            _hiddenByClose = true;
            App.HideMacApp(); // hides all windows + deactivates app
            Console.WriteLine("[DEBUG] Window hidden (not closed)");
        };

        // When app is reactivated (dock icon click), show the window
        Activated += (_, _) =>
        {
            if (_hiddenByClose)
            {
                _hiddenByClose = false;
                Show();
            }
        };
        // Apply initial theme based on system preference
        ApplyThemeResources(ActualThemeVariant == ThemeVariant.Dark);
        ActualThemeVariantChanged += (_, _) =>
        {
            ApplyThemeResources(ActualThemeVariant == ThemeVariant.Dark);
            // Force view re-render so converters re-evaluate with new theme colors
            RefreshCurrentView();
        };

        // Custom title bar drag region
        if (DragRegion != null)
        {
            DragRegion.PointerPressed += (_, e) =>
            {
                if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                    BeginMoveDrag(e);
            };
            DragRegion.DoubleTapped += (_, e) =>
            {
                WindowState = WindowState == WindowState.Maximized
                    ? WindowState.Normal : WindowState.Maximized;
            };
        }
    }

    private void RefreshCurrentView()
    {
        if (DataContext is MainWindowViewModel vm)
        {
            var current = vm.CurrentView;
            if (current != null)
            {
                vm.CurrentView = null;
                // Use dispatcher to ensure the null is processed before restoring
                Avalonia.Threading.Dispatcher.UIThread.Post(() => vm.CurrentView = current);
            }
        }
    }

    private void NavListBox_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is MainWindowViewModel vm && sender is ListBox lb)
        {
            switch (lb.SelectedIndex)
            {
                case 0:
                    vm.NavigateToCalendarCommand.Execute(null);
                    break;
                case 1:
                    vm.NavigateToCountdownCommand.Execute(null);
                    break;
                case 2:
                    vm.NavigateToAnniversaryCommand.Execute(null);
                    break;
                case 3:
                    vm.NavigateToYearlyOverviewCommand.Execute(null);
                    break;
                case 4:
                    vm.NavigateToSettingsCommand.Execute(null);
                    break;
            }
        }
    }

    /// <summary>
    /// Updates all theme-aware resource brushes in the Application resource dictionary.
    /// </summary>
    private static void ApplyThemeResources(bool isDark)
    {
        var res = Avalonia.Application.Current?.Resources;
        if (res == null) return;

        if (isDark)
        {
            SetBrush(res, "GlassBrush", "#1C1C1E");
            SetBrush(res, "GlassBackgroundBrush", "#000000");
            SetBrush(res, "GlassCardBrush", "#000000");
            SetBrush(res, "GlassSidebarBrush", "#000000");
            SetBrush(res, "DividerBrush", "#1FFFFFFF");
            SetBrush(res, "AppBackgroundBrush", "#000000");
            SetBrush(res, "ContentBackgroundBrush", "#1C1C1E");
            SetBrush(res, "CardBorderBrush", "#1FFFFFFF");
            SetBrush(res, "SidebarSelectedBrush", "#1C1C1E");
            SetBrush(res, "SidebarSelectedTextBrush", "#0A84FF");
            SetBrush(res, "PrimaryLightBrush", "#25007AFF");
            SetBrush(res, "PrimaryMediumBrush", "#30007AFF");
            SetBrush(res, "ListHoverBrush", "#1C1C1E");
            SetBrush(res, "ListHoverTextBrush", "#0A84FF");
            SetBrush(res, "SubtleOverlayBrush", "#18FFFFFF");
            SetBrush(res, "FaintOverlayBrush", "#08FFFFFF");
            SetBrush(res, "MediumOverlayBrush", "#40FFFFFF");
        }
        else
        {
            SetBrush(res, "GlassBrush", "#30787880");
            SetBrush(res, "GlassBackgroundBrush", "#E8FFFFFF");
            SetBrush(res, "GlassCardBrush", "#D9FFFFFF");
            SetBrush(res, "GlassSidebarBrush", "#E0FFFFFF");
            SetBrush(res, "DividerBrush", "#20000000");
            SetBrush(res, "AppBackgroundBrush", "#F5F5F7");
            SetBrush(res, "ContentBackgroundBrush", "#FFFFFF");
            SetBrush(res, "CardBorderBrush", "Transparent");
            SetBrush(res, "SidebarSelectedBrush", "#ECF0FF");
            SetBrush(res, "SidebarSelectedTextBrush", "#2D6BFF");
            SetBrush(res, "PrimaryLightBrush", "#18007AFF");
            SetBrush(res, "PrimaryMediumBrush", "#20007AFF");
            SetBrush(res, "ListHoverBrush", "#ECF0FF");
            SetBrush(res, "ListHoverTextBrush", "#2D6BFF");
            SetBrush(res, "SubtleOverlayBrush", "#18000000");
            SetBrush(res, "FaintOverlayBrush", "#06000000");
            SetBrush(res, "MediumOverlayBrush", "#40000000");
        }
    }

    private static void SetBrush(Avalonia.Controls.IResourceDictionary res, string key, string color)
    {
        res[key] = color == "Transparent"
            ? new SolidColorBrush(Colors.Transparent)
            : new SolidColorBrush(Color.Parse(color));
    }

}
