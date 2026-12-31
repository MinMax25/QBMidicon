using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libMidi.SMF;
using libMidi.SMF.interfaces;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using libQBAvalonia.WindowServices;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIWindow<TrackDetailWindow>]
public partial class TrackDetailViewModel : ViewModelBase, IParameterReceiver
{
    private TrackItemViewModel _trackVM;
    private bool _isInitializing;

    [ObservableProperty]
    private ObservableCollection<MidiEvent> _events = new();

    [ObservableProperty]
    private bool _filterOn;

    [ObservableProperty]
    private bool _filterOff;

    [ObservableProperty]
    private bool _lyricMatched;

    [ObservableProperty]
    private ObservableCollection<FilterItem> _filterMeta = new();

    [ObservableProperty]
    private ObservableCollection<FilterItem> _filterChannelVoice = new();

    [ObservableProperty]
    private ObservableCollection<FilterItem> _filterSysEx = new();

    [ObservableProperty]
    private ObservableCollection<FilterItem> _filterControlChange = new();

    [ObservableProperty]
    private bool _isNotSourceTrack = true;

    private ITrack Track => _trackVM?.Track;

    private IEnumerable<FilterItem> AllFilters =>
        FilterMeta
            .Concat(FilterChannelVoice)
            .Concat(FilterSysEx)
            .Concat(FilterControlChange);

    public TrackDetailViewModel()
    {
        PopulateFilters(SMFConverter.Def.InitMeta, _filterMeta);
        PopulateFilters(SMFConverter.Def.InitChannelVoice, _filterChannelVoice);
        PopulateFilters(SMFConverter.Def.InitSysEx, _filterSysEx);
        PopulateFilters(SMFConverter.Def.InitControlChange, _filterControlChange);
        LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
    }

    private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
    {
        foreach (var item in AllFilters)
        {
            item.RefreshDisplayName();
        }
    }

    private void PopulateFilters<T>(Dictionary<string, T> source, ObservableCollection<FilterItem> target)
    {
        foreach (var item in source)
        {
            var filter = new FilterItem(item.Key, item.Value, SMFConverter.Def.Filter.ContainsKey(item.Key));
            filter.PropertyChanged += OnFilterPropertyChanged;
            target.Add(filter);
        }
    }

    partial void OnFilterOnChanged(bool value)
    {
        if (!value || Track == null)
        {
            return;
        }

        Track.FilterEnabled = true;
        Track.LyricMatched = false;
        ShowEvents();
        UpdateTrackVMFlags();
    }

    partial void OnFilterOffChanged(bool value)
    {
        if (!value || Track == null)
        {
            return;
        }

        Track.FilterEnabled = false;
        Track.LyricMatched = false;
        ShowEvents();
        UpdateTrackVMFlags();
    }

    partial void OnLyricMatchedChanged(bool value)
    {
        if (!value || Track == null)
        {
            return;
        }

        Track.FilterEnabled = true;
        Track.LyricMatched = true;
        ShowEvents();
        UpdateTrackVMFlags();
    }

    private void OnFilterPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (_isInitializing || Track == null || e.PropertyName != nameof(FilterItem.IsChecked))
        {
            return;
        }

        if (sender is not FilterItem filterItem)
        {
            return;
        }

        if (filterItem.IsChecked)
        {
            Track.Filter[filterItem.Key] = filterItem.Value;
        }
        else
        {
            Track.Filter.Remove(filterItem.Key);
        }

        if (FilterOn)
        {
            ShowEvents();
        }
    }

    [RelayCommand]
    private void UncheckAllFilters()
    {
        foreach (var item in AllFilters)
        {
            item.IsChecked = false;
        }

        if (FilterOn)
        {
            ShowEvents();
        }
    }

    [RelayCommand]
    private void ResetDefaultFilters()
    {
        foreach (var item in AllFilters)
        {
            item.IsChecked = SMFConverter.Def.Filter.ContainsKey(item.Key);
        }

        if (FilterOn)
        {
            ShowEvents();
        }
    }

    public void ReceiveParameter(object parameter)
    {
        switch (parameter)
        {
            case TrackItemViewModel vm:
                _trackVM = vm;
                IsNotSourceTrack = true;
                break;

            case ITrack track:
                _trackVM = new TrackItemViewModel(track);
                IsNotSourceTrack = false;
                break;
        }

        if (_trackVM == null)
        {
            return;
        }

        // トラック個別のフィルタ状態をUI側チェックボックスへ同期する
        _isInitializing = true;
        try
        {
            foreach (var item in AllFilters)
            {
                item.IsChecked = Track.Filter.ContainsKey(item.Key);
            }
        }
        finally
        {
            _isInitializing = false;
        }

        // 既存の FilterEnabled 状態を上書きせず、現在のトラック状態に合わせてラジオボタンを初期化する
        if (Track.LyricMatched)
        {
            LyricMatched = true;
        }
        else if (Track.FilterEnabled)
        {
            FilterOn = true;
        }
        else
        {
            FilterOff = true;
        }

        ShowEvents();
    }

    private void ShowEvents()
    {
        if (Track == null)
        {
            return;
        }

        Events.Clear();

        if (Track.FilterEnabled)
        {
            Track.DoFilter();
        }

        foreach (var ev in Track.FilterEnabled ? Track.FilteredEvents : Track.Events)
        {
            Events.Add(ev);
        }
    }

    private void UpdateTrackVMFlags()
    {
        if (_trackVM == null)
        {
            return;
        }

        _trackVM.FilterEnabled = Track.FilterEnabled;
        _trackVM.LyricMatched = Track.LyricMatched;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            LocalizationManager.Instance.PropertyChanged -= OnLocalizationChanged;
            foreach (var item in AllFilters)
            {
                item.PropertyChanged -= OnFilterPropertyChanged;
            }
        }

        base.Dispose(disposing);
    }
}
