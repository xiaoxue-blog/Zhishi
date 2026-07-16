using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Zhishi.Services;

namespace Zhishi.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly NavigationService _navigation;

    [ObservableProperty]
    private ViewModelBase? _currentView;

    [ObservableProperty]
    private int _selectedNavIndex;

    public MainWindowViewModel(NavigationService navigation)
    {
        _navigation = navigation;
        _navigation.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(NavigationService.CurrentView))
            {
                CurrentView = _navigation.CurrentView;
                // Sync sidebar selection when navigating externally (e.g. from calendar)
                SelectedNavIndex = CurrentView switch
                {
                    CalendarViewModel => 0,
                    CountdownViewModel => 1,
                    AnniversaryViewModel => 2,
                    YearlyOverviewViewModel => 3,
                    SettingsViewModel => 4,
                    _ => SelectedNavIndex
                };
            }
        };

        NavigateToCalendar();
    }

    private CalendarViewModel? CalendarVm => CurrentView as CalendarViewModel;

    [RelayCommand]
    private void NavigateToCalendar()
    {
        var vm = App.Services.GetRequiredService<CalendarViewModel>();
        _navigation.NavigateTo(vm);
        SelectedNavIndex = 0;
    }

    [RelayCommand]
    private void NavigateToCountdown()
    {
        var vm = App.Services.GetRequiredService<CountdownViewModel>();
        _navigation.NavigateTo(vm);
        SelectedNavIndex = 1;
    }

    [RelayCommand]
    private void NavigateToAnniversary()
    {
        var vm = App.Services.GetRequiredService<AnniversaryViewModel>();
        _navigation.NavigateTo(vm);
        SelectedNavIndex = 2;
    }

    [RelayCommand]
    private void NavigateToYearlyOverview()
    {
        var vm = App.Services.GetRequiredService<YearlyOverviewViewModel>();
        _navigation.NavigateTo(vm);
        SelectedNavIndex = 3;
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        var vm = App.Services.GetRequiredService<SettingsViewModel>();
        _navigation.NavigateTo(vm);
        SelectedNavIndex = 4;
    }

    [RelayCommand]
    private void ShowAbout()
    {
        var lt = Avalonia.Application.Current?.ApplicationLifetime
            as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime;
        if (lt?.MainWindow == null) return;
        new Views.AboutWindow().ShowDialog(lt.MainWindow);
    }

    [RelayCommand]
    private void Quit()
    {
        App.ForceQuitApp();
    }

    [RelayCommand]
    private void CloseWindow()
    {
        App.HideMacApp();
    }

    private DateTime _lastQuitPress;

    [ObservableProperty]
    private bool _showQuitHint;

    [RelayCommand]
    private void ConfirmQuit()
    {
        var now = DateTime.Now;
        if ((now - _lastQuitPress).TotalSeconds < 3)
        {
            // Second press within 3 seconds → actually quit
            ShowQuitHint = false;
            App.ForceQuitApp();
        }
        else
        {
            // First press → show hint, auto-hide after 3 seconds
            _lastQuitPress = now;
            ShowQuitHint = true;
            _ = AutoHideHintAsync();
        }
    }

    private async System.Threading.Tasks.Task AutoHideHintAsync()
    {
        await System.Threading.Tasks.Task.Delay(3000);
        ShowQuitHint = false;
    }

    [RelayCommand]
    private void NewEvent()
    {
        CalendarVm?.CreateEventCommand.Execute(null);
    }

    [RelayCommand]
    private void GoToToday()
    {
        CalendarVm?.GoToTodayCommand.Execute(null);
    }

    [RelayCommand]
    private void PreviousPeriod()
    {
        CalendarVm?.PreviousPeriodCommand.Execute(null);
    }

    [RelayCommand]
    private void NextPeriod()
    {
        CalendarVm?.NextPeriodCommand.Execute(null);
    }

    [RelayCommand]
    private void SwitchToMonth()
    {
        CalendarVm?.SwitchToMonthCommand.Execute(null);
    }

    [RelayCommand]
    private void SwitchToWeek()
    {
        CalendarVm?.SwitchToWeekCommand.Execute(null);
    }

    [RelayCommand]
    private void SwitchToDay()
    {
        CalendarVm?.SwitchToDayCommand.Execute(null);
    }
}
