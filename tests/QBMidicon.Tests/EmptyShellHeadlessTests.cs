using System.Diagnostics;
using Avalonia.Controls;
using libMidi.SMF;
using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Enums;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using libQBAvalonia.UndoRedo;
using libQBAvalonia.WindowServices;
using Microsoft.Extensions.DependencyInjection;
using QBMidicon.Contracts.Services;
using QBMidicon.Models;
using QBMidicon.Services;
using QBMidicon.ViewModels;
using QBMidicon.Views;

namespace QBMidicon.Tests;

public sealed class EmptyShellHeadlessTests
{
    [Fact]
    public async Task EmptyShell_OpensNavigatesTogglesPaneAndClosesWithoutBindingErrors()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"qbmidicon-shell-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            await HeadlessTestSession.Instance.Value.Dispatch(async () =>
            {
                var bindingErrors = new List<string>();
                using var listener = new BindingErrorListener(bindingErrors);
                Trace.Listeners.Add(listener);

                try
                {
                    LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
                    LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));

                    var services = new ServiceCollection();
                    services.AddSingleton<ISettingStore<AppSettings>>(
                        new TomlSettingStore<AppSettings>(Path.Combine(tempDir, "Setting.toml")));
                    services.AddSingleton<IThemeSelectorService, ThemeSelectorService>();
                    services.AddSingleton<ISettingService, SettingService>();
                    services.AddSingleton<IPageService, PageService>();
                    services.AddSingleton<INavigationService, NavigationService>();
                    services.AddSingleton<IDialogService, FakeDialogService>();
                    services.AddSingleton<IWindowService, WindowService>();
                    services.AddSingleton<IUndoManager, UndoManager>();
                    services.AddSingleton<MidiData>();
                    services.AddTransient<ShellViewModel>();
                    services.AddTransient<DummyCachedViewModel>();
                    services.AddTransient<DummyCachedPage>();
                    services.AddSingleton(new PageRegistration(typeof(DummyCachedViewModel), typeof(DummyCachedPage), PageCacheMode.Enabled));

                    using var provider = services.BuildServiceProvider();
                    var settingService = provider.GetRequiredService<ISettingService>();
                    settingService.Load();

                    var navigation = provider.GetRequiredService<INavigationService>();
                    var vm = provider.GetRequiredService<ShellViewModel>();
                    var window = new ShellWindow(vm);

                    navigation.Initialize(window.GetEnabledPageHost(), window.GetDisabledPageHost());
                    window.Show();

                    Assert.Equal("QBMidicon", window.Title);
                    Assert.False(vm.IsPaneOpen);
                    vm.TogglePaneCommand.Execute(null);
                    Assert.True(vm.IsPaneOpen);

                    // ダミーページへのナビゲーション骨格を検証
                    Assert.True(navigation.NavigateTo(typeof(DummyCachedViewModel).FullName));
                    Assert.Single(window.GetEnabledPageHost().Children);
                    Assert.True(window.GetEnabledPageHost().Children[0].IsVisible);

                    // テーマ・言語切替が例外なく反映されること
                    settingService.BaseTheme = BaseTheme.Light;
                    settingService.ThemeColor = "Blue";
                    settingService.Language = "ja-JP";

                    Assert.True(await vm.ConfirmCloseAsync());

                    window.Close();
                    vm.Dispose();
                    Assert.Empty(bindingErrors);
                }
                finally
                {
                    Trace.Listeners.Remove(listener);
                }
            }, TestContext.Current.CancellationToken);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private sealed class DummyCachedViewModel : ViewModelBase
    {
    }

    private sealed class DummyCachedPage : UserControl
    {
        public DummyCachedPage(DummyCachedViewModel viewModel)
        {
            DataContext = viewModel;
            Content = new TextBlock { Text = "Dummy" };
        }
    }

    private sealed class BindingErrorListener : TraceListener
    {
        private readonly List<string> _errors;

        public BindingErrorListener(List<string> errors)
        {
            _errors = errors;
        }

        public override void Write(string? message)
        {
            Capture(message);
        }

        public override void WriteLine(string? message)
        {
            Capture(message);
        }

        private void Capture(string? message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            if (message.Contains("[Binding]", StringComparison.OrdinalIgnoreCase)
                || message.Contains("BindingExpression", StringComparison.OrdinalIgnoreCase))
            {
                _errors.Add(message);
            }
        }
    }
}
