using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libMidi.SMF;
using libQBAvalonia.Attributes;
using libQBAvalonia.WindowServices;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIPage<ConvertedDataPage>(CacheMode = PageCacheMode.Enabled)]
public partial class ConvertedDataViewModel : ViewModelBase
{
    private readonly MidiData _midiData;
    private readonly IWindowService _windowService;

    [ObservableProperty]
    private ObservableCollection<TrackItemViewModel> _tracks = new();

    [ObservableProperty]
    private TrackItemViewModel _selectedTrack;

    public ConvertedDataViewModel(MidiData midiData, IWindowService windowService)
    {
        _midiData = midiData;
        _windowService = windowService;

        SetDetail();
        _midiData.Converted += OnMidiDataConverted;
    }

    private void OnMidiDataConverted(object sender, EventArgs e)
    {
        SetDetail();
    }

    [RelayCommand]
    public async Task ShowTrackDetailAsync()
    {
        if (SelectedTrack == null)
        {
            return;
        }

        await _windowService.ShowWindowAsync<TrackDetailWindow, TrackDetailViewModel>(
            parameter: SelectedTrack,
            owner: GetActiveWindow());
    }

    private void SetDetail()
    {
        SelectedTrack = null;
        Tracks.Clear();
        foreach (var track in _midiData.Tracks)
        {
            Tracks.Add(new TrackItemViewModel(track));
        }
    }

    private static Window GetActiveWindow()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
        }

        return null;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _midiData.Converted -= OnMidiDataConverted;
        }

        base.Dispose(disposing);
    }
}
