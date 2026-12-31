using Avalonia.Controls;
using Avalonia.Input;

namespace QBMidicon.Views;

public partial class About : Window
{
    public About()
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
