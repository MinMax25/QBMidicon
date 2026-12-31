using System.Buffers.Binary;
using System.Text;
using libMidi.SMF;
using libMidi.SMF.enums;
using libQBAvalonia.Enums;
using libQBAvalonia.Settings;
using libQBAvalonia.UndoRedo;
using libQBAvalonia.WindowServices;
using Microsoft.Extensions.DependencyInjection;
using QBMidicon.Class.Enums;
using QBMidicon.Contracts.Services;
using QBMidicon.Models;
using QBMidicon.Services;
using QBMidicon.ViewModels;

namespace QBMidicon.Tests;

public sealed class Phase2BugRegressionTests
{
    [Fact]
    public void Bug1_TrackItemViewModel_PreservesOctaveTransposeAcrossReconstruction()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string tempDir = CreateTempDir();
        string originalRoot = ConverterSetting.Root;
        try
        {
            MidiEnvironmentInitializer.Initialize(tempDir);
            var midi = LoadConvertedSample(tempDir);
            var track = midi.Tracks.First(t => !t.IsDrum && t.Events.Any(e => e.Message is libMidi.Messages.NoteOn));

            var vm1 = new TrackItemViewModel(track);
            vm1.Transpose = OctaveTranspose.Plus1;
            Assert.Equal(1, track.Transpose);

            // 再遷移時の ViewModel 再生成でも +1 oct が維持されること（旧バグ: 1 / 12 == 0 で Zero に戻っていた）
            var vm2 = new TrackItemViewModel(track);
            Assert.Equal(OctaveTranspose.Plus1, vm2.Transpose);

            vm2.Transpose = OctaveTranspose.Minus1;
            var vm3 = new TrackItemViewModel(track);
            Assert.Equal(OctaveTranspose.Minus1, vm3.Transpose);
        }
        finally
        {
            ConverterSetting.Root = originalRoot;
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public void Bug2_TrackDetailViewModel_PreservesExistingFilterEnabledState()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string tempDir = CreateTempDir();
        string originalRoot = ConverterSetting.Root;
        try
        {
            MidiEnvironmentInitializer.Initialize(tempDir);
            var midi = LoadConvertedSample(tempDir);
            var track = midi.Tracks.ElementAt(1);
            track.FilterEnabled = true;
            track.LyricMatched = false;

            var trackVm = new TrackItemViewModel(track);
            using var detailVm = new TrackDetailViewModel();
            detailVm.ReceiveParameter(trackVm);

            // 旧バグ: LyricMatched == false のとき無条件で FilterEnabled = false に上書きしていた
            Assert.True(track.FilterEnabled);
            Assert.True(detailVm.FilterOn);
            Assert.False(detailVm.FilterOff);
        }
        finally
        {
            ConverterSetting.Root = originalRoot;
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public async Task Bug3_ReloadAndSave_CatchIoExceptionsAndReportErrorDialog()
    {
        string tempDir = CreateTempDir();
        try
        {
            var fakeDialog = new FakeDialogService { NextConfirmResult = true };
            var settingService = new SettingService(
                new TomlSettingStore<AppSettings>(Path.Combine(tempDir, "Setting.toml")),
                new NoOpThemeSelector());
            settingService.Load();

            var midiData = new MidiData();
            string missingFile = Path.Combine(tempDir, "does-not-exist.mid");
            settingService.LastOpenedFilePath = missingFile;

            using var provider = new ServiceCollection().BuildServiceProvider();
            var windowService = new WindowService(provider);

            // Reload 例外捕捉
            using var sourceVm = new SourceDataViewModel(midiData, settingService, fakeDialog, windowService);
            sourceVm.CanReload = true;
            await sourceVm.ReloadAsync();
            Assert.Single(fakeDialog.ErrorMessages);

            // Save 例外捕捉（空フォルダパス）
            var pageService = new PageService(provider.GetRequiredService<IServiceScopeFactory>(), []);
            var nav = new NavigationService(pageService);
            using var shellVm = new ShellViewModel(nav, fakeDialog, windowService, new UndoManager(), settingService, midiData);

            bool saved = await shellVm.SaveWithParameterAsync(new SaveParameter { FolderPath = string.Empty, FileName = "out" });
            Assert.False(saved);
            Assert.Equal(2, fakeDialog.ErrorMessages.Count);
        }
        finally
        {
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public async Task V201Regression_SaveDoesNotOverwriteSourceFilePath()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string tempDir = CreateTempDir();
        string originalRoot = ConverterSetting.Root;
        try
        {
            MidiEnvironmentInitializer.Initialize(tempDir);
            string inputSmf = WriteSampleSmf(tempDir, "original_input.mid");
            string saveDir = Path.Combine(tempDir, "exported");

            var fakeDialog = new FakeDialogService();
            var settingService = new SettingService(
                new TomlSettingStore<AppSettings>(Path.Combine(tempDir, "Setting.toml")),
                new NoOpThemeSelector());
            settingService.Load();

            var midiData = new MidiData();
            using var provider = new ServiceCollection().BuildServiceProvider();
            var windowService = new WindowService(provider);
            var pageService = new PageService(provider.GetRequiredService<IServiceScopeFactory>(), []);
            var nav = new NavigationService(pageService);
            using var shellVm = new ShellViewModel(nav, fakeDialog, windowService, new UndoManager(), settingService, midiData);
            using var sourceVm = new SourceDataViewModel(midiData, settingService, fakeDialog, windowService);

            await shellVm.LoadFileAsync(inputSmf);
            Assert.Equal(inputSmf, sourceVm.FilePath);

            bool saved = await shellVm.SaveWithParameterAsync(new SaveParameter
            {
                FolderPath = saveDir,
                FileName = "different_output_name",
                IsRawData = true,
                IsFilteredData = true,
                IsLyricTrackData = false,
                IsLyricTextData = false,
                IsLyricSRTData = false
            });

            Assert.True(saved);
            Assert.True(File.Exists(Path.Combine(saveDir, "different_output_name.mid")));
            Assert.Equal(inputSmf, sourceVm.FilePath);
            Assert.Equal(saveDir, settingService.LastSaveFolderPath);
        }
        finally
        {
            ConverterSetting.Root = originalRoot;
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public void MidiEnvironmentInitializer_RejectsEmptyUserDataDirectory()
    {
        Assert.Throws<ArgumentException>(() => MidiEnvironmentInitializer.Initialize(string.Empty));
        Assert.Throws<ArgumentException>(() => MidiEnvironmentInitializer.Initialize("   "));
    }

    private static MidiData LoadConvertedSample(string root)
    {
        string path = WriteSampleSmf(root, "bug_sample.mid");
        var loaded = SMFLoader.Load(path);
        var midi = new MidiData();
        SMFConverter.Convert(ConvertType.Instrument, loaded, midi);
        return midi;
    }

    private static string WriteSampleSmf(string root, string fileName)
    {
        const string conductor = "00 FF 51 03 07 A1 20 00 FF 58 04 04 02 18 08 00 FF 2F 00";
        const string melody = "00 FF 03 05 50 69 61 6E 6F 00 C0 00 00 90 3C 64 83 60 80 3C 40 00 FF 2F 00";
        string path = Path.Combine(root, fileName);
        using var stream = File.Create(path);
        stream.Write("MThd"u8);
        stream.Write([0, 0, 0, 6, 0, 1, 0, 2, 1, 0xE0]);
        Span<byte> length = stackalloc byte[4];
        foreach (var hex in new[] { conductor, melody })
        {
            byte[] data = Convert.FromHexString(string.Concat(hex.Where(c => !char.IsWhiteSpace(c))));
            stream.Write("MTrk"u8);
            BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
            stream.Write(length);
            stream.Write(data);
        }

        return path;
    }

    private static string CreateTempDir()
    {
        string path = Path.Combine(Path.GetTempPath(), $"qbmidicon-bugreg-{Guid.NewGuid():N}");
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
