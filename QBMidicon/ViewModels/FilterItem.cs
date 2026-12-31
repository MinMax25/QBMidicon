using CommunityToolkit.Mvvm.ComponentModel;
using QBMidicon.Services;

namespace QBMidicon.ViewModels;

public partial class FilterItem : ViewModelBase
{
    [ObservableProperty]
    private string _key;

    [ObservableProperty]
    private object _value;

    [ObservableProperty]
    private bool _isChecked;

    public string DisplayName => FilterLocalization.GetDisplayName(Key);

    public FilterItem(string key, object value, bool isChecked)
    {
        _key = key;
        _value = value;
        _isChecked = isChecked;
    }

    partial void OnKeyChanged(string value)
    {
        OnPropertyChanged(nameof(DisplayName));
    }

    public void RefreshDisplayName()
    {
        OnPropertyChanged(nameof(DisplayName));
    }
}
