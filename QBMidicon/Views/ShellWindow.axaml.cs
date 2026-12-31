using Avalonia.Controls;
using QBMidicon.Contracts.Views;
using QBMidicon.Utilities;
using QBMidicon.ViewModels;

namespace QBMidicon.Views;

public partial class ShellWindow : Window, IShellWindow
{
    public ShellWindow()
    {
        InitializeComponent();
        Opened += OnWindowOpened;
    }

    private void OnWindowOpened(object sender, EventArgs e)
    {
        WindowBoundsHelper.ApplyToWindow(this);
    }

    public ShellWindow(ShellViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }

    public Panel GetEnabledPageHost() => EnabledPageHost;

    public ContentControl GetDisabledPageHost() => DisabledPageHost;

    public void ShowWindow() => Show();

    public void ActivateWindow()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    public void CloseWindow() => Close();
}
