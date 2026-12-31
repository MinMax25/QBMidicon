using Avalonia.Controls;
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
}
