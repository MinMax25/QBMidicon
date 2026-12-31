using Avalonia.Controls;
using QBMidicon.ViewModels;

namespace QBMidicon.Views;

public partial class ConvertedDataPage : UserControl
{
    public ConvertedDataPage()
    {
        InitializeComponent();
    }

    public ConvertedDataPage(ConvertedDataViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
