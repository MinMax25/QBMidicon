using System.ComponentModel;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using libQBAvalonia.UndoRedo;
using libQBAvalonia.WindowServices;
using QBMidicon.Contracts.Services;
using QBMidicon.Contracts.Views;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIWindow<IShellWindow, ShellWindow>]
public partial class ShellViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IWindowService _windowService;
    private readonly IUndoManager _undoManager;
    private readonly ISettingService _settingService;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private bool _isPaneOpen;

    public ShellViewModel(
        INavigationService navigation,
        IWindowService windowService,
        IUndoManager undoManager,
        ISettingService settingService)
    {
        _navigation = navigation;
        _windowService = windowService;
        _undoManager = undoManager;
        _settingService = settingService;
        _title = Resources.AppDisplayName;
        _settingService.PropertyChanged += OnSettingPropertyChanged;
    }

    [RelayCommand]
    private void TogglePane()
    {
        IsPaneOpen = !IsPaneOpen;
    }

    [RelayCommand]
    private void Close()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: { } mainWindow })
        {
            _windowService.CloseWindow(mainWindow);
        }
    }

    [RelayCommand]
    private void Undo()
    {
        _undoManager.Undo();
    }

    [RelayCommand]
    private void Redo()
    {
        _undoManager.Redo();
    }

    public Task<bool> ConfirmCloseAsync()
    {
        return Task.FromResult(true);
    }

    private void OnSettingPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ISettingService.Language))
        {
            return;
        }

        Title = Resources.AppDisplayName;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _settingService.PropertyChanged -= OnSettingPropertyChanged;
            _navigation.UnsubscribeNavigation();
        }

        base.Dispose(disposing);
    }
}
