using CommunityToolkit.Mvvm.ComponentModel;
using QBMidicon.Contracts.ViewModels;

namespace QBMidicon.ViewModels;

public abstract partial class ViewModelBase
    : ObservableObject
    , INavigationAware
    , IDisposable
{
    private bool _disposedValue;

    public virtual void OnNavigatedFrom()
    {
    }

    public virtual void OnNavigatedTo(object parameter)
    {
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposedValue)
        {
            _disposedValue = true;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
