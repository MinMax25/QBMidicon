using Avalonia.Controls;
using Avalonia.Input;
using QBMidicon.Utilities;
using QBMidicon.ViewModels;

namespace QBMidicon.Views;

public partial class SavePage : Window
{
    private SaveViewModel _attachedViewModel;

    public SavePage()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        KeyDown += OnWindowKeyDown;
        Opened += OnWindowOpened;
    }

    private void OnWindowOpened(object sender, EventArgs e)
    {
        WindowBoundsHelper.ApplyToWindow(this);
        Activate();
    }

    private void OnDataContextChanged(object sender, EventArgs e)
    {
        if (_attachedViewModel != null)
        {
            _attachedViewModel.CloseRequested -= OnCloseRequested;
        }

        _attachedViewModel = DataContext as SaveViewModel;
        if (_attachedViewModel != null)
        {
            _attachedViewModel.CloseRequested += OnCloseRequested;
        }
    }

    private void OnCloseRequested(object sender, EventArgs e)
    {
        Close();
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_attachedViewModel != null)
        {
            _attachedViewModel.CloseRequested -= OnCloseRequested;
            _attachedViewModel = null;
        }

        base.OnClosed(e);
    }
}
