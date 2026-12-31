using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIWindow<About>]
public partial class AboutViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _license = string.Empty;

    [ObservableProperty]
    private string _applicationName = string.Empty;

    [ObservableProperty]
    private string _version = string.Empty;

    [ObservableProperty]
    private string _copyright = "Copyright (c) 2025-2026 Min Max";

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

        Title = LocalizationManager.Instance["QBMidicon.Resources.MenuHelpAbout"] ?? $"About {ApplicationName}";

        var versionString = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "3.0.0";
        var versionTemplate = LocalizationManager.Instance["QBMidicon.Resources.About_Version"] ?? "Version {0}";
        Version = string.Format(CultureInfo.CurrentCulture, versionTemplate, versionString);

        var path = Path.Combine(AppContext.BaseDirectory, "Resources", "LICENSE.txt");
        if (File.Exists(path))
        {
            License = File.ReadAllText(path);
        }
    }
}
