using Avalonia.Controls;
using Avalonia.Input;
using QBMidicon.Utilities;

namespace QBMidicon.Views;

public partial class TrackDetailWindow : Window
{
    public TrackDetailWindow()
    {
        InitializeComponent();
        KeyDown += OnWindowKeyDown;
        Opened += OnWindowOpened;
    }

    private void OnWindowOpened(object sender, EventArgs e)
    {
        WindowBoundsHelper.ApplyToWindow(this);
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
}
