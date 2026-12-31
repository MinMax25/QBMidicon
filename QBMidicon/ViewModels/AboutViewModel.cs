using System.Diagnostics;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIWindow<About>]
public partial class AboutViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _license = string.Empty;

    [ObservableProperty]
    private string _applicationName = string.Empty;

    [ObservableProperty]
    private string _version = string.Empty;

    [ObservableProperty]
    private string _copyright = "© 2025-2026 Min Max";

    public AboutViewModel()
    {
        InitializeData();
    }

    [RelayCommand]
    private void OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to open URL '{url}': {ex}");
        }
    }

    private void InitializeData()
    {
        var assembly = typeof(App).Assembly;
        ApplicationName = assembly.GetName().Name ?? "QBMidicon";

        var infoVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(infoVersion))
        {
            Version = $"Version {infoVersion}";
        }
        else
        {
            var asmVersion = assembly.GetName().Version;
            Version = asmVersion != null ? $"Version {asmVersion}" : "Version 3.0.0";
        }

        var path = Path.Combine(AppContext.BaseDirectory, "Resources", "LICENSE.txt");
        if (File.Exists(path))
        {
            License = File.ReadAllText(path);
        }
    }
}
