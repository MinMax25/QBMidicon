using Avalonia.Controls;
using QBMidicon.ViewModels;

namespace QBMidicon.Views;

public partial class SourceDataPage : UserControl
{
    public SourceDataPage()
    {
        InitializeComponent();
    }

    public SourceDataPage(SourceDataViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
