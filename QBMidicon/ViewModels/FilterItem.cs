using CommunityToolkit.Mvvm.ComponentModel;

namespace QBMidicon.ViewModels;

public partial class FilterItem : ViewModelBase
{
    [ObservableProperty]
    private string _key;

    [ObservableProperty]
    private object _value;

    [ObservableProperty]
    private bool _isChecked;

    public FilterItem(string key, object value, bool isChecked)
    {
        _key = key;
        _value = value;
        _isChecked = isChecked;
    }
}
