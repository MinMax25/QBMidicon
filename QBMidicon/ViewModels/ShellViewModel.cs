using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libMidi.SMF;
using libMidi.SMF.enums;
using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.UndoRedo;
using libQBAvalonia.WindowServices;
using QBMidicon.Contracts.Services;
using QBMidicon.Contracts.Views;
using QBMidicon.Models;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIWindow<IShellWindow, ShellWindow>]
public partial class ShellViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialog;
    private readonly IWindowService _windowService;
    private readonly IUndoManager _undoManager;
    private readonly ISettingService _settingService;
    private readonly MidiData _midiData;

    private bool _isUpdatingSelection;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private bool _isPaneOpen;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveFileCommand))]
    private bool _canSave;

    [ObservableProperty]
    private NavMenuItem _selectedMenuItem;

    [ObservableProperty]
    private NavMenuItem _selectedOptionItem;

    public ObservableCollection<NavMenuItem> MenuItems { get; }

    public ObservableCollection<NavMenuItem> OptionMenuItems { get; }

    public ShellViewModel(
        INavigationService navigation,
        IDialogService dialog,
        IWindowService windowService,
        IUndoManager undoManager,
        ISettingService settingService,
        MidiData midiData)
    {
        _navigation = navigation;
        _dialog = dialog;
        _windowService = windowService;
        _undoManager = undoManager;
        _settingService = settingService;
        _midiData = midiData;

        _title = Resources.AppDisplayName;

        MenuItems =
        [
            new NavMenuItem
            {
                Label = Text("Title_SourceDataPage", "Source"),
                Icon = GetIcon("SourceDataPageIcon"),
                TargetPageType = typeof(SourceDataViewModel)
            },
            new NavMenuItem
            {
                Label = Text("Title_ConvertedDataPage", "Converted"),
                Icon = GetIcon("ConvertedDataPageIcon"),
                TargetPageType = typeof(ConvertedDataViewModel)
            },
            new NavMenuItem
            {
                Label = Text("Title_EventFilterPage", "Event Filter"),
                Icon = GetIcon("EventFilterPageIcon"),
                TargetPageType = typeof(EventFilterViewModel)
            },
            new NavMenuItem
            {
                Label = Text("Title_ConvertSettingPage", "Convert Settings"),
                Icon = GetIcon("ConvertSettingPageIcon"),
                TargetPageType = typeof(ConvertSettingPageViewModel)
            }
        ];

        OptionMenuItems =
        [
            new NavMenuItem
            {
                Label = Text("SettingPageTitle", "Settings"),
                Icon = GetIcon("SettingPageIcon"),
                TargetPageType = typeof(SettingViewModel)
            }
        ];

        _navigation.Navigated += OnNavigated;
        _settingService.PropertyChanged += OnSettingPropertyChanged;
    }

    partial void OnSelectedMenuItemChanged(NavMenuItem value)
    {
        if (_isUpdatingSelection || value?.TargetPageType == null)
        {
            return;
        }

        _isUpdatingSelection = true;
        try
        {
            SelectedOptionItem = null;
        }
        finally
        {
            _isUpdatingSelection = false;
        }

        _navigation.NavigateTo(value.TargetPageType.FullName);
    }

    partial void OnSelectedOptionItemChanged(NavMenuItem value)
    {
        if (_isUpdatingSelection || value?.TargetPageType == null)
        {
            return;
        }

        _isUpdatingSelection = true;
        try
        {
            SelectedMenuItem = null;
        }
        finally
        {
            _isUpdatingSelection = false;
        }

        _navigation.NavigateTo(value.TargetPageType.FullName);
    }

    [RelayCommand]
    private void TogglePane()
    {
        IsPaneOpen = !IsPaneOpen;
    }

    [RelayCommand]
    private async Task OpenFileAsync()
    {
        var path = await _dialog.ShowOpenFileDialog(Text("OpenFile", "Open File"), "SMF|*.mid", _settingService.LastOpenedFilePath);
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        await LoadFileAsync(path);
    }

    public async Task LoadFileAsync(string path)
    {
        try
        {
            var result = SMFLoader.Load(path);
            var convType = result.IsMultiTimber ? ConvertType.MultiTimber : ConvertType.Instrument;

            SMFConverter.Convert(convType, result, _midiData);

            // 読み込みに成功したファイルだけを「開いているファイル」として記録する
            _settingService.LastOpenedFilePath = path;
            _midiData.Converted?.Invoke(_midiData, EventArgs.Empty);
            CanSave = true;
        }
        catch (Exception ex)
        {
            CanSave = false;
            Trace.TraceError($"Failed to open SMF '{path}': {ex}");
            await _dialog.ShowErrorAsync(Text("Error_OpenFailed", "Failed to open the file."));
        }
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveFileAsync()
    {
        var firstTrack = _midiData.Origin?.Tracks.FirstOrDefault();
        var name = firstTrack?.ToString() ?? "Untitled";

        if (string.IsNullOrWhiteSpace(_settingService.LastSaveFolderPath) && !string.IsNullOrWhiteSpace(_settingService.LastOpenedFilePath))
        {
            _settingService.LastSaveFolderPath = Path.GetDirectoryName(_settingService.LastOpenedFilePath) ?? string.Empty;
        }

        var initialFolder = _settingService.LastSaveFolderPath ?? string.Empty;
        var parameter = new SaveParameter
        {
            FolderPath = initialFolder,
            FileName = name
        };

        SaveParameter confirmed = null;
        await _windowService.ShowWindowWithCallbackAsync<SavePage, SaveViewModel, object>(
            parameter: parameter,
            owner: GetActiveWindow(),
            resultCallback: result =>
            {
                if (result is SaveParameter saveParam)
                {
                    confirmed = saveParam;
                }
            });

        if (confirmed != null)
        {
            await SaveWithParameterAsync(confirmed);
        }
    }

    public async Task<bool> SaveWithParameterAsync(SaveParameter param)
    {
        if (param == null)
        {
            return false;
        }

        try
        {
            if (string.IsNullOrWhiteSpace(param.FolderPath))
            {
                throw new InvalidOperationException("Save folder path is empty.");
            }

            if (!Directory.Exists(param.FolderPath))
            {
                Directory.CreateDirectory(param.FolderPath);
            }

            SMFConverter.SaveSetMidiData(
                _midiData,
                param.FolderPath,
                param.FileName,
                mid: param.IsRawData,
                nopc: param.IsFilteredData,
                vocal: param.IsLyricTrackData,
                srttext: param.IsLyricSRTData,
                lyrictext: param.IsLyricTextData);

            _settingService.LastSaveFolderPath = param.FolderPath;
            return true;
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to save SMF to '{param.FolderPath}': {ex}");
            await _dialog.ShowErrorAsync(Text("Error_SaveFailed", "Failed to save the file."));
            return false;
        }
    }

    [RelayCommand]
    private async Task ShowAboutAsync()
    {
        await _windowService.ShowWindowAsync<About, AboutViewModel>(owner: GetActiveWindow());
    }

    [RelayCommand]
    private async Task ShowDocumentAsync()
    {
        var relativePath = _settingService.Language switch
        {
            "ja-JP" => Path.Combine("Resources", "Document", "Manual", "ja", "index.html"),
            "en-US" => Path.Combine("Resources", "Document", "Manual", "en", "index.html"),
            _ => Path.Combine("Languages", _settingService.Language, "Manual", "index.html")
        };

        var path = Path.Combine(AppContext.BaseDirectory, relativePath);
        if (!File.Exists(path))
        {
            path = Path.Combine(AppContext.BaseDirectory, "Resources", "Document", "Manual", "en", "index.html");
        }

        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to open manual '{path}': {ex}");
            await _dialog.ShowErrorAsync(Text("Error_OpenDocumentFailed", "Failed to open the documentation."));
        }
    }

    [RelayCommand]
    private void Close()
    {
        if (GetActiveWindow() is { } mainWindow)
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

    private void OnNavigated(object sender, string viewModelName)
    {
        _isUpdatingSelection = true;
        try
        {
            var menu = MenuItems.FirstOrDefault(i => i.TargetPageType?.FullName == viewModelName);
            if (menu != null)
            {
                SelectedMenuItem = menu;
                SelectedOptionItem = null;
                return;
            }

            var option = OptionMenuItems.FirstOrDefault(i => i.TargetPageType?.FullName == viewModelName);
            if (option != null)
            {
                SelectedOptionItem = option;
                SelectedMenuItem = null;
            }
        }
        finally
        {
            _isUpdatingSelection = false;
        }
    }

    private void OnSettingPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ISettingService.Language))
        {
            return;
        }

        Title = Resources.AppDisplayName;
        MenuItems[0].Label = Text("Title_SourceDataPage", "Source");
        MenuItems[1].Label = Text("Title_ConvertedDataPage", "Converted");
        MenuItems[2].Label = Text("Title_EventFilterPage", "Event Filter");
        MenuItems[3].Label = Text("Title_ConvertSettingPage", "Convert Settings");
        OptionMenuItems[0].Label = Text("SettingPageTitle", "Settings");
    }

    private static Window GetActiveWindow()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
        }

        return null;
    }

    private static Geometry GetIcon(string resourceKey)
    {
        if (Application.Current != null && Application.Current.TryGetResource(resourceKey, null, out var value) && value is Geometry geometry)
        {
            return geometry;
        }

        return null;
    }

    private static string Text(string key, string fallback)
    {
        return LocalizationManager.Instance[$"QBMidicon.Resources.{key}"] ?? fallback;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _navigation.Navigated -= OnNavigated;
            _settingService.PropertyChanged -= OnSettingPropertyChanged;
            _navigation.UnsubscribeNavigation();
        }

        base.Dispose(disposing);
    }
}
