using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using libMidi.SMF;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIPage<EventFilterPage>(CacheMode = PageCacheMode.Enabled)]
public partial class EventFilterViewModel : ViewModelBase
{
    [ObservableProperty]
    private ObservableCollection<FilterItem> _filterMeta = new();

    [ObservableProperty]
    private ObservableCollection<FilterItem> _filterChannelVoice = new();

    [ObservableProperty]
    private ObservableCollection<FilterItem> _filterSysEx = new();

    [ObservableProperty]
    private ObservableCollection<FilterItem> _filterControlChange = new();

    public EventFilterViewModel()
    {
        PopulateFilters(SMFConverter.Def.InitMeta, FilterMeta);
        PopulateFilters(SMFConverter.Def.InitChannelVoice, FilterChannelVoice);
        PopulateFilters(SMFConverter.Def.InitSysEx, FilterSysEx);
        PopulateFilters(SMFConverter.Def.InitControlChange, FilterControlChange);
        LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
    }

    private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
    {
        foreach (var item in AllFilters())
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

    private void OnFilterPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(FilterItem.IsChecked))
        {
            return;
        }

        SMFConverter.Def.Filter.Clear();

        foreach (var item in AllFilters())
        {
            if (item.IsChecked)
            {
                SMFConverter.Def.Filter[item.Key] = item.Value;
            }
        }
    }

    private IEnumerable<FilterItem> AllFilters()
    {
        return FilterMeta
            .Concat(FilterChannelVoice)
            .Concat(FilterSysEx)
            .Concat(FilterControlChange);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            LocalizationManager.Instance.PropertyChanged -= OnLocalizationChanged;
            foreach (var item in AllFilters())
            {
                item.PropertyChanged -= OnFilterPropertyChanged;
            }
        }

        base.Dispose(disposing);
    }
}
