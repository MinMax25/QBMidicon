using System.Reflection;
using Avalonia;
using Avalonia.Threading;
using QBMidicon.Utilities;

namespace QBMidicon;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var appName = Assembly.GetExecutingAssembly().GetName().Name + ".Avalonia";

        using var guard = SingleInstanceGuard.TryAcquire(appName);
        if (guard == null)
        {
            SingleInstanceGuard.RequestActivation(appName);
            return;
        }

        BuildAvaloniaApp()
            .AfterSetup(_ => guard.StartServer(() => Dispatcher.UIThread.Post(App.ActivateMainWindow)))
            .StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
    }
}
