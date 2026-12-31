using System.Text;
using libMidi.SMF;
using libMidi.SMF.enums;
using libQBAvalonia.Enums;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QBMidicon.Contracts.Services;
using QBMidicon.Contracts.Views;
using QBMidicon.Models;
using QBMidicon.Services;
using QBMidicon.Utilities;
using QBMidicon.ViewModels;

namespace QBMidicon.Tests;

public sealed class CoreInfrastructureTests
{
    [Fact]
    public void DIAttributeRegistrar_RegistersShellAndCoreServices()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder().Build();
        var context = new HostBuilderContext(new Dictionary<object, object>()) { Configuration = config };

        App.ConfigureServices(context, services);

        using var provider = services.BuildServiceProvider();
        Assert.NotNull(provider.GetService<IPageService>());
        Assert.NotNull(provider.GetService<INavigationService>());
        Assert.NotNull(provider.GetService<ISettingService>());
        Assert.NotNull(provider.GetService<IThemeSelectorService>());
        Assert.NotNull(provider.GetService<MidiData>());
        Assert.NotNull(provider.GetService<ShellViewModel>());
    }

    [Fact]
    public void SettingService_RoundTripsSettingsAndNormalizesInvalidValues()
    {
        string tempDir = CreateTempDirectory();
        try
        {
            InitializeLocalization();
            string settingPath = Path.Combine(tempDir, "Setting.toml");
            var store = new TomlSettingStore<AppSettings>(settingPath);
            var themeSelector = new FakeThemeSelectorService();
            var service = new SettingService(store, themeSelector);

            var initialReport = service.Load();
            Assert.False(initialReport.IsFileInvalid);
            Assert.Equal(BaseTheme.Dark, service.BaseTheme);
            Assert.Equal("Steel", service.ThemeColor);
            Assert.Equal("en-US", service.Language);

            service.BaseTheme = BaseTheme.Light;
            service.ThemeColor = "Cobalt";
            service.Language = "ja-JP";
            service.LastOpenedFilePath = @"C:\Music\sample.mid";
            service.LastSaveFolderPath = @"C:\Music\out";
            service.Save();

            var reloaded = new SettingService(new TomlSettingStore<AppSettings>(settingPath), themeSelector);
            var reloadReport = reloaded.Load();

            Assert.False(reloadReport.IsFileInvalid);
            Assert.Null(reloadReport.InvalidLanguage);
            Assert.Equal(BaseTheme.Light, reloaded.BaseTheme);
            Assert.Equal("Cobalt", reloaded.ThemeColor);
            Assert.Equal("ja-JP", reloaded.Language);
            Assert.Equal(@"C:\Music\sample.mid", reloaded.LastOpenedFilePath);
            Assert.Equal(@"C:\Music\out", reloaded.LastSaveFolderPath);
        }
        finally
        {
            DeleteTempDirectory(tempDir);
        }
    }

    [Fact]
    public void SettingService_BacksUpInvalidTomlAndReportsNotice()
    {
        string tempDir = CreateTempDirectory();
        try
        {
            InitializeLocalization();
            string settingPath = Path.Combine(tempDir, "Setting.toml");
            File.WriteAllText(settingPath, "BaseTheme = [invalid toml", new UTF8Encoding(false));

            var service = new SettingService(new TomlSettingStore<AppSettings>(settingPath), new FakeThemeSelectorService());
            var report = service.Load();

            Assert.True(report.IsFileInvalid);
            Assert.NotNull(report.BackupPath);
            Assert.True(File.Exists(report.BackupPath));

            var notice = StartupNotice.FromReport(settingPath, report);
            Assert.False(string.IsNullOrWhiteSpace(notice));
            Assert.Contains(report.BackupPath, notice);
        }
        finally
        {
            DeleteTempDirectory(tempDir);
        }
    }

    [Fact]
    public void ThemeSelectorService_Has23ColorsAndNormalizesUnknown()
    {
        Assert.Equal(23, ThemeSelectorService.AccentColors.Count);
        Assert.Equal("Steel", ThemeSelectorService.NormalizeAccentColor(null));
        Assert.Equal("Steel", ThemeSelectorService.NormalizeAccentColor("UnknownColor"));
        Assert.Equal("Cobalt", ThemeSelectorService.NormalizeAccentColor("Cobalt"));
    }

    [Fact]
    public async Task ShutdownCoordinator_RunsSaveStopDisposeAndShutdownOnce()
    {
        var sequence = new List<string>();
        var coordinator = new ShutdownCoordinator(
            saveSettings: () => sequence.Add("save"),
            stopHostAsync: () =>
            {
                sequence.Add("stop");
                return Task.CompletedTask;
            },
            disposeHost: () => sequence.Add("dispose"),
            reportSaveFailure: _ => sequence.Add("report"),
            requestShutdown: () =>
            {
                sequence.Add("shutdown");
                return true;
            });

        Assert.True(coordinator.TryBeginShutdown());
        Assert.False(coordinator.TryBeginShutdown());
        await coordinator.ShutdownTask;

        Assert.Equal(ShutdownCoordinator.ShutdownState.Stopped, coordinator.State);
        Assert.Equal(["save", "stop", "dispose", "shutdown"], sequence);
    }

    [Fact]
    public void MidiEnvironmentInitializer_SeparatesUserConfigRootFromBundledInstrumentMaps()
    {
        string tempUserDir = CreateTempDirectory();
        string originalRoot = ConverterSetting.Root;
        try
        {
            MidiEnvironmentInitializer.Initialize(tempUserDir);

            // アプリ配置先の GM/GS/XG.json が読み込まれていること
            Assert.True(InstMap.Map.ContainsKey(MidiStd.GM));
            Assert.True(InstMap.Map.ContainsKey(MidiStd.GS));
            Assert.True(InstMap.Map.ContainsKey(MidiStd.XG));

            // ユーザー書込み先が隔離ディレクトリへ切り替わっていること
            Assert.Equal(tempUserDir, ConverterSetting.Root);

            MidiEnvironmentInitializer.SaveConfig();

            string savedConfig = Path.Combine(tempUserDir, "Config", "Config.json");
            Assert.True(File.Exists(savedConfig));
            Assert.False(File.Exists(Path.Combine(tempUserDir, "Config", "Instrument", "GM.json")));
        }
        finally
        {
            ConverterSetting.Root = originalRoot;
            DeleteTempDirectory(tempUserDir);
        }
    }

    [Fact]
    public void SingleInstanceGuard_PreventsSecondInstanceUntilDisposed()
    {
        string uniqueName = $"QBMidicon.Test.{Guid.NewGuid():N}";
        using (var first = SingleInstanceGuard.TryAcquire(uniqueName))
        {
            Assert.NotNull(first);
            using var second = SingleInstanceGuard.TryAcquire(uniqueName);
            Assert.Null(second);
        }

        using var afterDispose = SingleInstanceGuard.TryAcquire(uniqueName);
        Assert.NotNull(afterDispose);
    }

    private static void InitializeLocalization()
    {
        LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
        LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));
    }

    private static string CreateTempDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), $"qbmidicon-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTempDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private sealed class FakeThemeSelectorService : IThemeSelectorService
    {
        public void SetTheme(BaseTheme theme, string colorName)
        {
        }
    }
}
