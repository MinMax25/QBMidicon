using System.Globalization;
using System.Text;
using libMidi.Messages;
using libMidi.Messages.enums;
using libMidi.SMF;
using libQBAvalonia.Enums;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using libQBAvalonia.UndoRedo;
using libQBAvalonia.WindowServices;
using Microsoft.Extensions.DependencyInjection;
using QBMidicon.Class.Enums;
using QBMidicon.Class.ValueConverters;
using QBMidicon.Contracts.Services;
using QBMidicon.Models;
using QBMidicon.Services;
using QBMidicon.ViewModels;

namespace QBMidicon.Tests;

public sealed class Phase3SettingsAndErrorRegressionTests
{
    [Fact]
    public void WpfV201TomlManualMigration_LoadsAllFieldsCleanlyWithoutDataLoss()
    {
        string tempDir = CreateTempDir();
        try
        {
            InitializeLocalization();
            string settingPath = Path.Combine(tempDir, "Setting.toml");

            // WPF v2.0.1 が出力する TOML 形式を手動移行した想定
            string wpfV201Toml = """
                BaseTheme = "Light"
                ThemeColor = "Emerald"
                Language = "ja-JP"
                LastOpenedFilePath = "D:\\MIDI\\test_song.mid"
                LastSaveFolderPath = "D:\\MIDI\\output"
                """;
            File.WriteAllText(settingPath, wpfV201Toml, new UTF8Encoding(false));

            var service = new SettingService(new TomlSettingStore<AppSettings>(settingPath), new NoOpThemeSelector());
            var report = service.Load();

            Assert.False(report.IsFileInvalid);
            Assert.Null(report.InvalidLanguage);
            Assert.Null(report.UnavailableLanguage);
            Assert.Equal(BaseTheme.Light, service.BaseTheme);
            Assert.Equal("Emerald", service.ThemeColor);
            Assert.Equal("ja-JP", service.Language);
            Assert.Equal(@"D:\MIDI\test_song.mid", service.LastOpenedFilePath);
            Assert.Equal(@"D:\MIDI\output", service.LastSaveFolderPath);

            // 再保存 → 再起動相当の別インスタンスで復元
            service.Save();
            var restarted = new SettingService(new TomlSettingStore<AppSettings>(settingPath), new NoOpThemeSelector());
            var restartedReport = restarted.Load();
            Assert.False(restartedReport.IsFileInvalid);
            Assert.Equal(BaseTheme.Light, restarted.BaseTheme);
            Assert.Equal("Emerald", restarted.ThemeColor);
            Assert.Equal("ja-JP", restarted.Language);
            Assert.Equal(@"D:\MIDI\test_song.mid", restarted.LastOpenedFilePath);
            Assert.Equal(@"D:\MIDI\output", restarted.LastSaveFolderPath);
        }
        finally
        {
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public void SettingService_InvalidLanguageAndUnknownAccent_FallsBackAndReportsNotice()
    {
        string tempDir = CreateTempDir();
        try
        {
            InitializeLocalization();
            string settingPath = Path.Combine(tempDir, "Setting.toml");

            string toml = """
                BaseTheme = "Dark"
                ThemeColor = "NonExistentAccent"
                Language = "xx-INVALID"
                LastOpenedFilePath = ""
                LastSaveFolderPath = ""
                """;
            File.WriteAllText(settingPath, toml, new UTF8Encoding(false));

            var service = new SettingService(new TomlSettingStore<AppSettings>(settingPath), new NoOpThemeSelector());
            var report = service.Load();

            Assert.False(report.IsFileInvalid);
            Assert.True(report.IsLanguageInvalid);
            Assert.Equal("xx-INVALID", report.InvalidLanguage);
            Assert.Equal("en-US", service.Language);
            Assert.Equal("Steel", service.ThemeColor);

            var notice = StartupNotice.FromReport(settingPath, report);
            Assert.False(string.IsNullOrWhiteSpace(notice));
            Assert.Contains("xx-INVALID", notice);
        }
        finally
        {
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public async Task CorruptedAndMissingSmf_HandledSafelyWithoutUnhandledExceptions()
    {
        string tempDir = CreateTempDir();
        try
        {
            InitializeLocalization();
            var fakeDialog = new FakeDialogService();
            var settingService = new SettingService(
                new TomlSettingStore<AppSettings>(Path.Combine(tempDir, "Setting.toml")),
                new NoOpThemeSelector());
            settingService.Load();

            var midiData = new MidiData();
            using var provider = new ServiceCollection().BuildServiceProvider();
            var pageService = new PageService(provider.GetRequiredService<IServiceScopeFactory>(), []);
            var nav = new NavigationService(pageService);
            using var shellVm = new ShellViewModel(nav, fakeDialog, new WindowService(provider), new UndoManager(), settingService, midiData);

            // 1. 存在しないファイル
            await shellVm.LoadFileAsync(Path.Combine(tempDir, "missing.mid"));
            Assert.False(shellVm.CanSave);
            Assert.Single(fakeDialog.ErrorMessages);

            // 2. 空ファイル
            string emptyMid = Path.Combine(tempDir, "empty.mid");
            File.WriteAllBytes(emptyMid, []);
            await shellVm.LoadFileAsync(emptyMid);
            Assert.False(shellVm.CanSave);
            Assert.Equal(2, fakeDialog.ErrorMessages.Count);

            // 3. ヘッダ不正な破損ファイル
            string corruptMid = Path.Combine(tempDir, "corrupt.mid");
            File.WriteAllBytes(corruptMid, [0x00, 0x01, 0x02, 0x03, 0xFF, 0xFE]);
            await shellVm.LoadFileAsync(corruptMid);
            Assert.False(shellVm.CanSave);
            Assert.Equal(3, fakeDialog.ErrorMessages.Count);

            // 読み込み失敗ファイルは LastOpenedFilePath を上書きしないこと
            Assert.Equal(string.Empty, settingService.LastOpenedFilePath);
        }
        finally
        {
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public void ValueConverters_HandleBoundaryAndNullValuesCleanly()
    {
        var culture = CultureInfo.InvariantCulture;

        var octConv = new OctaveTransposeDisplayConverter();
        Assert.Equal("-1 oct", octConv.Convert(OctaveTranspose.Minus1, typeof(string), null, culture));
        Assert.Equal("0 oct", octConv.Convert(OctaveTranspose.Zero, typeof(string), null, culture));
        Assert.Equal("+1 oct", octConv.Convert(OctaveTranspose.Plus1, typeof(string), null, culture));
        Assert.Equal(string.Empty, octConv.Convert("not-enum", typeof(string), null, culture));

        var parentMidi = new MidiData();
        var track = new Track(parentMidi);
        track.EventAdd(0, new ControlChange(1, CtrlType.Volume, 100));
        track.EventAdd(0, new ControlChange(1, CtrlType.Pan, 64));
        track.EventAdd(0, new NoteOn(1, 60, 100));
        track.EventAdd(480, new NoteOn(1, 72, 100));
        var vm = new TrackItemViewModel(track);

        var volConv = new VolumeConverter();
        Assert.Equal("100", volConv.Convert(vm, typeof(string), null, culture));
        Assert.Equal(string.Empty, volConv.Convert(null, typeof(string), null, culture));

        var panConv = new PanConverter();
        Assert.Equal("C", panConv.Convert(vm, typeof(string), null, culture));

        var leftTrack = new Track(parentMidi);
        leftTrack.EventAdd(0, new ControlChange(1, CtrlType.Pan, 84));
        Assert.Equal("L20", panConv.Convert(new TrackItemViewModel(leftTrack), typeof(string), null, culture));

        var rightTrack = new Track(parentMidi);
        rightTrack.EventAdd(0, new ControlChange(1, CtrlType.Pan, 44));
        Assert.Equal("R20", panConv.Convert(new TrackItemViewModel(rightTrack), typeof(string), null, culture));

        var rangeConv = new PitchRangeConverter();
        Assert.Contains("–", (string)rangeConv.Convert(vm, typeof(string), null, culture));

        var emptyTrackVm = new TrackItemViewModel(new Track(parentMidi));
        Assert.Equal(string.Empty, rangeConv.Convert(emptyTrackVm, typeof(string), null, culture));
        Assert.False(emptyTrackVm.CanTranspose);

        var chConv = new ChannelConverter();
        Assert.Equal(string.Empty, chConv.Convert(null, typeof(string), null, culture));
    }

    private static void InitializeLocalization()
    {
        LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
        LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));
    }

    private static string CreateTempDir()
    {
        string path = Path.Combine(Path.GetTempPath(), $"qbmidicon-p3set-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDir(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private sealed class NoOpThemeSelector : IThemeSelectorService
    {
        public void SetTheme(BaseTheme theme, string colorName)
        {
        }
    }
}
