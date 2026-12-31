using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using QBMidicon.ViewModels;

namespace QBMidicon.Views;

public partial class ConvertSettingPage : UserControl
{
    public ConvertSettingPage()
    {
        InitializeComponent();
    }

    public ConvertSettingPage(ConvertSettingPageViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }

    private void OnSrtOffsetLostFocus(object sender, RoutedEventArgs e)
    {
        if (DataContext is ConvertSettingPageViewModel vm)
        {
            vm.CommitSRTOffset();
        }
    }

    private void OnSrtOffsetKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not ConvertSettingPageViewModel vm)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            vm.CommitSRTOffset();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            vm.CancelSRTOffsetEdit();
            e.Handled = true;
        }
    }
}
