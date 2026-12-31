using System.Diagnostics;
using System.Reflection;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using libMidi.SMF;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using libQBAvalonia.UndoRedo;
using libQBAvalonia.WindowServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QBMidicon.Contracts.Services;
using QBMidicon.Contracts.Views;
using QBMidicon.Models;
using QBMidicon.Services;
using QBMidicon.ViewModels;

namespace QBMidicon;

public partial class App : Application
{
    private static ShutdownCoordinator _shutdownCoordinator;

    public static string UserDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Assembly.GetExecutingAssembly().GetName().Name);

    public static string SettingFilePath => Path.Combine(UserDataDirectory, "Setting.toml");

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            desktop.ShutdownRequested += OnShutdownRequested;
            desktop.Exit += OnExit;
            OnStartup(desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void OnStartup(IClassicDesktopStyleApplicationLifetime desktop)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var appLocation = AppContext.BaseDirectory;
        var appName = Assembly.GetExecutingAssembly().GetName().Name;

        LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
        LocalizationManager.Instance.Initialize(Path.Combine(appLocation, "Languages"));

        SettingService.ApplyLanguage(SettingService.DefaultLanguage);
        RegisterDialogTexts();

        try
        {
            MidiEnvironmentInitializer.Initialize(UserDataDirectory);
        }
        catch (Exception ex)
        {
            ShowStartupFailure(desktop, appName, StartupNotice.HostFailure(ex));
            return;
        }

        IHost host;
        try
        {
            host = Host.CreateDefaultBuilder(desktop.Args)
                .ConfigureAppConfiguration(c =>
                {
                    c.SetBasePath(appLocation);
                })
                .ConfigureServices(ConfigureServices)
                .Build();
        }
        catch (Exception ex)
        {
            ShowStartupFailure(desktop, appName, StartupNotice.HostFailure(ex));
            return;
        }

        SettingLoadReport settingReport;
        try
        {
            settingReport = host.Services.GetRequiredService<ISettingService>().Load();
        }
        catch (Exception ex)
        {
            AbortStartup(desktop, appName, host, StartupNotice.StartupFailure(ex, SettingFilePath));
            return;
        }

        try
        {
            host.StartAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            AbortStartupAfterHostStart(desktop, appName, host, ex);
            return;
        }

        _shutdownCoordinator = CreateShutdownCoordinator(desktop, appName, host);
        if (desktop.MainWindow is Window mainWindow)
        {
            mainWindow.Closing += OnMainWindowClosing;
        }

        NotifySettingReport(desktop, appName, settingReport);
    }

    private static void AbortStartup(IClassicDesktopStyleApplicationLifetime desktop, string appName, IHost host, string message)
    {
        host.Dispose();
        ShowStartupFailure(desktop, appName, message);
    }

    private static void AbortStartupAfterHostStart(IClassicDesktopStyleApplicationLifetime desktop, string appName, IHost host, Exception exception)
    {
        Trace.TraceError($"Host startup failed: {exception}");

        var previousMainWindow = desktop.MainWindow;
        ShowStartupFailure(desktop, appName, StartupNotice.HostFailure(exception));
        previousMainWindow?.Close();
        host.Dispose();
    }

    private static void ShowStartupFailure(IClassicDesktopStyleApplicationLifetime desktop, string appName, string message)
    {
        var dialog = StartupNotice.CreateDialog(appName, message, DialogType.Error);
        desktop.MainWindow = dialog;
        dialog.Show();
    }

    private static void NotifySettingReport(IClassicDesktopStyleApplicationLifetime desktop, string appName, SettingLoadReport report)
    {
        var message = StartupNotice.FromReport(SettingFilePath, report);
        if (message == null)
        {
            return;
        }

        var dialog = StartupNotice.CreateDialog(appName, message, DialogType.Alert);
        dialog.Show(desktop.MainWindow);
    }

    private static ShutdownCoordinator CreateShutdownCoordinator(IClassicDesktopStyleApplicationLifetime desktop, string appName, IHost host)
    {
        return new ShutdownCoordinator(
            saveSettings: () =>
            {
                host.Services.GetService<ISettingService>()?.Save();
                MidiEnvironmentInitializer.SaveConfig();
            },
            stopHostAsync: () => host.StopAsync(),
            disposeHost: () => host.Dispose(),
            reportSaveFailure: exception =>
            {
                if (exception is SettingSaveException saveException)
                {
                    StartupNotice.TryShowAndWait(
                        StartupNotice.CreateDialog(appName, StartupNotice.SaveFailure(saveException), DialogType.Error));
                }
            },
            requestShutdown: () => desktop.TryShutdown());
    }

    private static async void OnMainWindowClosing(object sender, WindowClosingEventArgs e)
    {
        var coordinator = _shutdownCoordinator;
        if (coordinator == null)
        {
            return;
        }

        if (e.CloseReason == WindowCloseReason.OSShutdown)
        {
            coordinator.RunSynchronousShutdown("OSShutdown");
            return;
        }

        if (coordinator.State == ShutdownCoordinator.ShutdownState.Stopped)
        {
            return;
        }

        e.Cancel = true;
        if (coordinator.State == ShutdownCoordinator.ShutdownState.Stopping)
        {
            return;
        }

        try
        {
            if (sender is Window { DataContext: ShellViewModel viewModel } && !await viewModel.ConfirmCloseAsync())
            {
                return;
            }

            coordinator.TryBeginShutdown();
        }
        catch (Exception exception)
        {
            Trace.TraceError($"Close confirmation failed: {exception}");
        }
    }

    private static void OnShutdownRequested(object sender, ShutdownRequestedEventArgs e)
    {
        var coordinator = _shutdownCoordinator;
        if (coordinator == null)
        {
            return;
        }

        switch (coordinator.State)
        {
            case ShutdownCoordinator.ShutdownState.Running:
                coordinator.RunSynchronousShutdown("ShutdownRequested");
                break;
            case ShutdownCoordinator.ShutdownState.Stopping:
                e.Cancel = true;
                break;
        }
    }

    private static void OnExit(object sender, ControlledApplicationLifetimeExitEventArgs e)
    {
        _shutdownCoordinator?.RunSynchronousShutdown("Exit");
    }

    public static void ActivateMainWindow()
    {
        if (Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: Window window })
        {
            return;
        }

        if (window is IShellWindow shellWindow)
        {
            shellWindow.ActivateWindow();
        }
        else
        {
            window.Activate();
        }
    }

    private static void RegisterDialogTexts()
    {
        var localization = LocalizationManager.Instance;

        DialogTextProvider.OkButtonText = () => localization["QBMidicon.Resources.Button_OK"] ?? "OK";
        DialogTextProvider.CancelButtonText = () => localization["QBMidicon.Resources.Button_Cancel"] ?? "Cancel";
        DialogTextProvider.YesButtonText = () => localization["QBMidicon.Resources.Button_Yes"] ?? "Yes";
        DialogTextProvider.NoButtonText = () => localization["QBMidicon.Resources.Button_No"] ?? "No";
        DialogTextProvider.InformationTitle = () => localization["QBMidicon.Resources.Title_Dialog_Information"] ?? "Information";
        DialogTextProvider.WarningTitle = () => localization["QBMidicon.Resources.Title_Dialog_Warning"] ?? "Warning";
        DialogTextProvider.ErrorTitle = () => localization["QBMidicon.Resources.Title_Dialog_Error"] ?? "Error";
        DialogTextProvider.ConfirmTitle = () => localization["QBMidicon.Resources.Title_Dialog_Confirm"] ?? "Confirm";
        DialogTextProvider.ClearButtonTooltip = () => localization["QBMidicon.Resources.Title_Command_Clear"] ?? "Clear";
    }

    public static void ConfigureServices(HostBuilderContext context, IServiceCollection services)
    {
        services.AddHostedService<ApplicationHostService>();

        services.AddSingleton<IPageService, PageService>();
        services.AddSingleton<INavigationService, NavigationService>();

        services.AddSingleton<ISettingStore<AppSettings>>(
            new TomlSettingStore<AppSettings>(SettingFilePath));

        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IUndoManager, UndoManager>();
        services.AddSingleton<IWindowService, WindowService>();
        services.AddSingleton<MidiData>();

        DIAttributeRegistrar.Register(services, Assembly.GetExecutingAssembly());

        services.Configure<AppConfig>(context.Configuration.GetSection(nameof(AppConfig)));
    }
}
