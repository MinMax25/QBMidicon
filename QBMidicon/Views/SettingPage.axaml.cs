using Avalonia.Controls;
using QBMidicon.ViewModels;

namespace QBMidicon.Views;

public partial class SettingPage : UserControl
{
    public SettingPage()
    {
        InitializeComponent();
    }

    public SettingPage(SettingViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
