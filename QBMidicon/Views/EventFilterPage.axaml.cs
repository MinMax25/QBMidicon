using Avalonia.Controls;
using QBMidicon.ViewModels;

namespace QBMidicon.Views;

public partial class EventFilterPage : UserControl
{
    public EventFilterPage()
    {
        InitializeComponent();
    }

    public EventFilterPage(EventFilterViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
