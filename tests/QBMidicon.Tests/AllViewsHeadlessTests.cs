using System.Buffers.Binary;
using System.Diagnostics;
using System.Text;
using Avalonia.Input;
using Avalonia.Headless;
using libMidi.SMF;
using libMidi.SMF.enums;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Enums;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using libQBAvalonia.UndoRedo;
using libQBAvalonia.WindowServices;
using Microsoft.Extensions.DependencyInjection;
using QBMidicon.Class.Enums;
using QBMidicon.Contracts.Services;
using QBMidicon.Models;
using QBMidicon.Services;
using QBMidicon.ViewModels;
using QBMidicon.Views;

namespace QBMidicon.Tests;

public sealed class AllViewsHeadlessTests
{
    [Fact]
    public async Task AllFivePagesAndShell_NavigateOperateAndSwitchLanguageWithoutBindingErrors()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string tempDir = Path.Combine(Path.GetTempPath(), $"qbmidicon-views-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        string originalRoot = ConverterSetting.Root;

        try
        {
            MidiEnvironmentInitializer.Initialize(tempDir);
            string sampleSmf = CreateSampleSmf(tempDir);

            await HeadlessTestSession.Instance.Value.Dispatch(async () =>
            {
                var bindingErrors = new List<string>();
                using var listener = new TraceBindingErrorListener(bindingErrors);
                Trace.Listeners.Add(listener);

                try
                {
                    LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
                    LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));

                    var fakeDialog = new FakeDialogService();
                    var services = new ServiceCollection();
                    services.AddSingleton<ISettingStore<AppSettings>>(
                        new TomlSettingStore<AppSettings>(Path.Combine(tempDir, "Setting.toml")));
                    services.AddSingleton<IPageService, PageService>();
                    services.AddSingleton<INavigationService, NavigationService>();
                    services.AddSingleton<IDialogService>(fakeDialog);
                    services.AddSingleton<IWindowService, WindowService>();
                    services.AddSingleton<IUndoManager, UndoManager>();
                    services.AddSingleton<MidiData>();
                    DIAttributeRegistrar.Register(services, typeof(App).Assembly);

                    using var provider = services.BuildServiceProvider();
                    var settingService = provider.GetRequiredService<ISettingService>();
                    settingService.Load();

                    var navigation = provider.GetRequiredService<INavigationService>();
                    var shellVm = provider.GetRequiredService<ShellViewModel>();
                    var shellWindow = new ShellWindow(shellVm);
                    navigation.Initialize(shellWindow.GetEnabledPageHost(), shellWindow.GetDisabledPageHost());
                    shellWindow.Show();

                    // 1. SourceDataPage
                    Assert.True(navigation.NavigateTo(typeof(SourceDataViewModel).FullName));
                    await shellVm.LoadFileAsync(sampleSmf);
                    Assert.True(shellVm.CanSave);

                    var sourcePage = Assert.IsType<SourceDataPage>(shellWindow.GetDisabledPageHost().Content);
                    var sourceVm = Assert.IsType<SourceDataViewModel>(sourcePage.DataContext);
                    Assert.Equal(sampleSmf, sourceVm.FilePath);
                    Assert.Equal("Format1", sourceVm.Format);
                    Assert.True(sourceVm.CanReload);
                    Assert.NotEmpty(sourceVm.Tracks);

                    // 2. ConvertedDataPage
                    Assert.True(navigation.NavigateTo(typeof(ConvertedDataViewModel).FullName));
                    var convertedPage = Assert.IsType<ConvertedDataPage>(shellWindow.GetDisabledPageHost().Content);
                    var convertedVm = Assert.IsType<ConvertedDataViewModel>(convertedPage.DataContext);
                    var melodicTrack = convertedVm.Tracks.First(t => t.CanTranspose);
                    melodicTrack.Transpose = OctaveTranspose.Plus1;
                    Assert.Equal(1, melodicTrack.Track.Transpose);

                    // 3. EventFilterPage
                    Assert.True(navigation.NavigateTo(typeof(EventFilterViewModel).FullName));
                    var filterPage = Assert.IsType<EventFilterPage>(shellWindow.GetDisabledPageHost().Content);
                    var filterVm = Assert.IsType<EventFilterViewModel>(filterPage.DataContext);
                    Assert.NotEmpty(filterVm.FilterMeta);
                    var firstFilter = filterVm.FilterMeta[0];
                    bool before = firstFilter.IsChecked;
                    firstFilter.IsChecked = !before;
                    Assert.Equal(!before, SMFConverter.Def.Filter.ContainsKey(firstFilter.Key));
                    firstFilter.IsChecked = before;

                    // 4. ConvertSettingPage
                    Assert.True(navigation.NavigateTo(typeof(ConvertSettingPageViewModel).FullName));
                    var convertSettingPage = Assert.IsType<ConvertSettingPage>(shellWindow.GetDisabledPageHost().Content);
                    var convertSettingVm = Assert.IsType<ConvertSettingPageViewModel>(convertSettingPage.DataContext);
                    convertSettingVm.SRTOffset = 350;
                    convertSettingVm.Encode = SMFEncode.UTF8;
                    Assert.Equal(350, SMFConverter.Def.Setting.SRTOffset);
                    Assert.Equal(SMFEncode.UTF8, SMFConverter.Def.Setting.Encode);

                    // 5. SettingPage (null guard & language switch)
                    Assert.True(navigation.NavigateTo(typeof(SettingViewModel).FullName));
                    var settingPage = Assert.IsType<SettingPage>(shellWindow.GetDisabledPageHost().Content);
                    var settingVm = Assert.IsType<SettingViewModel>(settingPage.DataContext);
                    Assert.Equal(23, settingVm.AccentColors.Count);
                    Assert.NotEmpty(settingVm.AvailableLanguages);

                    settingVm.SelectedAccentColor = "Cobalt";
                    settingVm.SelectedAccentColor = null;
                    Assert.Equal("Cobalt", settingService.ThemeColor);

                    settingVm.SelectedLanguageCode = "ja-JP";
                    settingVm.SelectedLanguageCode = null;
                    Assert.Equal("ja-JP", settingService.Language);
                    Assert.Equal(QBMidicon.Resources.SettingPageTitle, shellVm.OptionMenuItems[0].Label);

                    // 6. ConvertedDataPage 再遷移時に Transpose 値が保持されること
                    Assert.True(navigation.NavigateTo(typeof(ConvertedDataViewModel).FullName));
                    var revisitedPage = Assert.IsType<ConvertedDataPage>(shellWindow.GetDisabledPageHost().Content);
                    var revisitedVm = Assert.IsType<ConvertedDataViewModel>(revisitedPage.DataContext);
                    var revisitedMelodic = revisitedVm.Tracks.First(t => t.TrackNumber == melodicTrack.TrackNumber);
                    Assert.Equal(OctaveTranspose.Plus1, revisitedMelodic.Transpose);

                    shellWindow.Close();
                    shellVm.Dispose();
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
            ConverterSetting.Root = originalRoot;
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task AllThreeIndependentWindows_OpenOperateAndCloseWithoutBindingErrors()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string tempDir = Path.Combine(Path.GetTempPath(), $"qbmidicon-wins-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        string originalRoot = ConverterSetting.Root;

        try
        {
            MidiEnvironmentInitializer.Initialize(tempDir);
            string sampleSmf = CreateSampleSmf(tempDir);
            var loaded = SMFLoader.Load(sampleSmf);
            var midiData = new MidiData();
            SMFConverter.Convert(ConvertType.Instrument, loaded, midiData);

            await HeadlessTestSession.Instance.Value.Dispatch(() =>
            {
                var bindingErrors = new List<string>();
                using var listener = new TraceBindingErrorListener(bindingErrors);
                Trace.Listeners.Add(listener);

                try
                {
                    LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
                    LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));

                    // 1. SavePage (Save + Esc)
                    var fakeDialog = new FakeDialogService { NextSelectFolderPath = Path.Combine(tempDir, "picked") };
                    var saveVm = new SaveViewModel(fakeDialog);
                    saveVm.ReceiveParameter(new SaveParameter(Path.Combine(tempDir, "*.*"), "MySong"));
                    var saveWindow = new SavePage { DataContext = saveVm };
                    saveWindow.Show();
                    saveVm.SaveCommand.Execute(null);
                    var saveResult = Assert.IsType<SaveParameter>(saveVm.GetResult());
                    Assert.Equal("MySong", saveResult.FileName);
                    Assert.False(saveWindow.IsVisible);

                    var saveEscWindow = new SavePage { DataContext = new SaveViewModel(fakeDialog) };
                    saveEscWindow.Show();
                    saveEscWindow.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                    Assert.False(saveEscWindow.IsVisible);

                    // 2. TrackDetailWindow (Converted TrackItemViewModel + Source ITrack)
                    var trackItem = new TrackItemViewModel(midiData.Tracks.ElementAt(1));
                    var detailVm = new TrackDetailViewModel();
                    detailVm.ReceiveParameter(trackItem);
                    var detailWindow = new TrackDetailWindow { DataContext = detailVm };
                    detailWindow.Show();
                    Assert.True(detailVm.IsNotSourceTrack);
                    Assert.NotEmpty(detailVm.Events);
                    detailVm.UncheckAllFiltersCommand.Execute(null);
                    Assert.All(detailVm.FilterMeta, f => Assert.False(f.IsChecked));
                    detailVm.ResetDefaultFiltersCommand.Execute(null);
                    detailWindow.Close();
                    detailVm.Dispose();

                    var sourceDetailVm = new TrackDetailViewModel();
                    sourceDetailVm.ReceiveParameter(midiData.Origin!.Tracks.First());
                    Assert.False(sourceDetailVm.IsNotSourceTrack);
                    sourceDetailVm.Dispose();

                    // 3. About
                    var aboutVm = new AboutViewModel();
                    var aboutWindow = new About { DataContext = aboutVm };
                    aboutWindow.Show();
                    Assert.Equal("QBMidicon", aboutVm.ApplicationName);
                    Assert.Contains("3.0.0", aboutVm.Version);
                    Assert.False(string.IsNullOrWhiteSpace(aboutVm.License));
                    aboutWindow.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                    Assert.False(aboutWindow.IsVisible);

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
            ConverterSetting.Root = originalRoot;
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static string CreateSampleSmf(string root)
    {
        const string conductor = "00 FF 51 03 07 A1 20 00 FF 58 04 04 02 18 08 00 FF 59 02 00 00 00 FF 2F 00";
        const string melody = "00 FF 03 05 50 69 61 6E 6F 00 C0 00 00 90 3C 64 83 60 80 3C 40 00 FF 2F 00";
        const string drum = "00 FF 03 05 44 72 75 6D 73 00 C9 00 00 99 24 64 83 60 89 24 40 00 FF 2F 00";

        string path = Path.Combine(root, "sample.mid");
        using var stream = File.Create(path);
        stream.Write("MThd"u8);
        stream.Write([0, 0, 0, 6, 0, 1, 0, 3, 1, 0xE0]);
        Span<byte> length = stackalloc byte[4];
        foreach (var hex in new[] { conductor, melody, drum })
        {
            byte[] data = Convert.FromHexString(string.Concat(hex.Where(c => !char.IsWhiteSpace(c))));
            stream.Write("MTrk"u8);
            BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
            stream.Write(length);
            stream.Write(data);
        }

        return path;
    }

    private sealed class TraceBindingErrorListener : TraceListener
    {
        private readonly List<string> _errors;

        public TraceBindingErrorListener(List<string> errors)
        {
            _errors = errors;
        }

        public override void Write(string? message) => Capture(message);

        public override void WriteLine(string? message) => Capture(message);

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
