using Avalonia;
using Avalonia.Headless;

namespace QBMidicon.Tests;

internal static class HeadlessTestSession
{
    public static readonly Lazy<HeadlessUnitTestSession> Instance =
        new(() => HeadlessUnitTestSession.StartNew(typeof(HeadlessTestSession)));

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions
            {
                UseHeadlessDrawing = false,
                ShouldRenderOnUIThread = true
            });
    }
}
