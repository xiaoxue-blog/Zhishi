using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using Zhishi.ViewModels;

namespace Zhishi.Services;

public partial class NavigationService : ObservableObject
{
    [ObservableProperty]
    private ViewModelBase? _currentView;

    public event Action<ViewModelBase>? Navigated;

    public void NavigateTo(ViewModelBase viewModel)
    {
        CurrentView = viewModel;
        Navigated?.Invoke(viewModel);
    }
}
