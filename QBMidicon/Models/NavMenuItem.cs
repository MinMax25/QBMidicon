using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace QBMidicon.Models;

public partial class NavMenuItem : ObservableObject
{
    [ObservableProperty]
    private string _label;

    public Geometry Icon { get; init; }

    public Type TargetPageType { get; init; }
}
