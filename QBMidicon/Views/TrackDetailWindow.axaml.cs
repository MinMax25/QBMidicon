using Avalonia.Controls;
using Avalonia.Input;

namespace QBMidicon.Views;

public partial class TrackDetailWindow : Window
{
    public TrackDetailWindow()
    {
        InitializeComponent();
        KeyDown += OnWindowKeyDown;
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
