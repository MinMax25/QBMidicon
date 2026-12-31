using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Microsoft.Extensions.Hosting;
using QBMidicon.Contracts.Activation;
using QBMidicon.Contracts.Services;
using QBMidicon.Contracts.Views;
using QBMidicon.ViewModels;

namespace QBMidicon.Services;

public class ApplicationHostService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly INavigationService _navigationService;
    private readonly IEnumerable<IActivationHandler> _activationHandlers;
    private IShellWindow _shellWindow;

    public ApplicationHostService(
        IServiceProvider serviceProvider,
        IEnumerable<IActivationHandler> activationHandlers,
        INavigationService navigationService)
    {
        _serviceProvider = serviceProvider;
        _activationHandlers = activationHandlers;
        _navigationService = navigationService;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await HandleActivationAsync();
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private async Task HandleActivationAsync()
    {
        var activationHandler = _activationHandlers.FirstOrDefault(h => h.CanHandle());

        if (activationHandler != null)
        {
            await activationHandler.HandleAsync();
        }

        if (_shellWindow != null)
        {
            return;
        }

        _shellWindow = _serviceProvider.GetService(typeof(IShellWindow)) as IShellWindow;
        if (_shellWindow == null)
        {
            throw new InvalidOperationException("IShellWindow is not registered in DI.");
        }

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = (Window)_shellWindow;
        }

        _navigationService.Initialize(_shellWindow.GetEnabledPageHost(), _shellWindow.GetDisabledPageHost());
        _shellWindow.ShowWindow();
        _navigationService.NavigateTo(typeof(SourceDataViewModel).FullName);
    }
}
