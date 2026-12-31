using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using libMidi.SMF;
using libQBAvalonia.Localization;
using QBMidicon.Services;
using QBMidicon.ViewModels;
using QBMidicon.Views;

namespace QBMidicon.Tests;

public sealed class Phase4UiAndLocalizationTests
{
    [Fact]
    public async Task R01_R02_R03_R06_DataGridAboutAndTrackDetailExpanderLayoutsAreConsistent()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
            LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));
            SettingService.ApplyLanguage("en-US");

            var app = Application.Current;
            Assert.NotNull(app);

            // R01: Light / Dark 双方で DataGridColumnHeaderBackgroundBrush が非黒色で定義されていること
            Assert.True(app.TryGetResource("DataGridColumnHeaderBackgroundBrush", ThemeVariant.Dark, out var darkBrushObj));
            var darkBrush = Assert.IsType<SolidColorBrush>(darkBrushObj);
            Assert.NotEqual(Colors.Black, darkBrush.Color);

            Assert.True(app.TryGetResource("DataGridColumnHeaderBackgroundBrush", ThemeVariant.Light, out var lightBrushObj));
            var lightBrush = Assert.IsType<SolidColorBrush>(lightBrushObj);
            Assert.NotEqual(Colors.Black, lightBrush.Color);

            // R02: DataGridSortIconMinWidth が 0 であること
            Assert.True(app.TryGetResource("DataGridSortIconMinWidth", null, out var sortWidthObj));
            Assert.Equal(0d, Assert.IsType<double>(sortWidthObj));

            // R03: About 画面の QBDrumMap 準拠構成
            var aboutVm = new AboutViewModel();
            var about = new About { DataContext = aboutVm };
            about.Show();
            Assert.Equal(680, about.Width);
            Assert.Equal(540, about.Height);
            Assert.False(about.ShowInTaskbar);
            Assert.False(about.CanMinimize);
            Assert.False(about.CanMaximize);
            Assert.Equal("About QBMidicon", aboutVm.Title);
            Assert.Contains("3.0.0", aboutVm.Version);
            Assert.Contains("2025-2026 Min Max", aboutVm.Copyright);
            Assert.Contains("MIT License", aboutVm.License);
            Assert.Contains("ThirdPartyNotices.txt", aboutVm.License);
            about.Close();

            // R06: TrackDetailWindow の4 Expander 幅統一
            var detailVm = new TrackDetailViewModel();
            var detail = new TrackDetailWindow { DataContext = detailVm };
            detail.Show();

            var expanders = detail.GetVisualDescendants().OfType<Expander>().ToList();
            Assert.Equal(4, expanders.Count);
            foreach (var expander in expanders)
            {
                Assert.Equal(HorizontalAlignment.Stretch, expander.HorizontalAlignment);
                Assert.Equal(HorizontalAlignment.Stretch, expander.HorizontalContentAlignment);
            }

            var detailGrid = detail.GetVisualDescendants().OfType<DataGrid>().Single();
            Assert.Contains("Standard", detailGrid.Classes);
            Assert.All(detailGrid.Columns, c => Assert.True(c.MinWidth >= 48));

            detail.Close();
            detailVm.Dispose();
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task R07_AllAddedLocalizationKeysResolveInEnglishAndJapanese()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(async () =>
        {
            LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
            LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));

            string[] requiredKeys =
            [
                "Save_Title",
                "Save_SelectFolder",
                "About_Version",
                "Source_ReloadConfirm",
                "Error_OpenFailed",
                "Error_SaveFailed",
                "Error_ReloadFailed",
                "Error_OpenDocumentFailed",
                "Setting_Notice_FileInvalid",
                "Setting_Notice_LanguageInvalid",
                "Language_Notice_LanguageUnavailable",
                "Language_Notice_LanguagePackDisabled",
                "Language_Notice_PackErrors",
                "Language_Notice_PackErrorItem",
                "Startup_Error_Failed",
                "Setting_Error_BackupFailed",
                "Setting_Error_ReadFailed",
                "Setting_Error_SaveFailed",
            ];

            SettingService.ApplyLanguage("en-US");
            var enValues = requiredKeys.ToDictionary(k => k, k => LocalizationManager.Instance[$"QBMidicon.Resources.{k}"]);
            Assert.All(enValues, kv => Assert.False(string.IsNullOrWhiteSpace(kv.Value), $"Missing EN key: {kv.Key}"));

            var fakeDialogEn = new FakeDialogService();
            var saveVmEn = new SaveViewModel(fakeDialogEn);
            Assert.Equal("Save SMF File", saveVmEn.Title);

            SettingService.ApplyLanguage("ja-JP");
            var jaValues = requiredKeys.ToDictionary(k => k, k => LocalizationManager.Instance[$"QBMidicon.Resources.{k}"]);
            Assert.All(jaValues, kv => Assert.False(string.IsNullOrWhiteSpace(kv.Value), $"Missing JA key: {kv.Key}"));
            Assert.NotEqual(enValues["Save_Title"], jaValues["Save_Title"]);
            Assert.NotEqual(enValues["Source_ReloadConfirm"], jaValues["Source_ReloadConfirm"]);

            var fakeDialogJa = new FakeDialogService();
            var saveVmJa = new SaveViewModel(fakeDialogJa);
            Assert.Equal("SMFファイルを保存", saveVmJa.Title);

            var aboutVmJa = new AboutViewModel();
            Assert.Equal("QBMidiconについて", aboutVmJa.Title);
            Assert.StartsWith("バージョン ", aboutVmJa.Version);

            // 既定言語へ戻す
            SettingService.ApplyLanguage("en-US");
            await Task.CompletedTask;
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task R07_FilterDisplayNamesLocalizeLiveAndPreserveInternalKeysAndExternalPacks()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(async () =>
        {
            var defaultLanguagesDir = Path.Combine(AppContext.BaseDirectory, "Languages");
            LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
            LocalizationManager.Instance.Initialize(defaultLanguagesDir);
            SettingService.ApplyLanguage("en-US");

            // 1. 全フィルタ定義のカバレッジ検証
            foreach (var key in SMFConverter.Def.InitMeta.Keys
                .Concat(SMFConverter.Def.InitChannelVoice.Keys)
                .Concat(SMFConverter.Def.InitSysEx.Keys))
            {
                Assert.True(FilterLocalization.TryGetResourceKey(key, out _), $"Missing mapping for key: {key}");
            }

            foreach (var ccKey in SMFConverter.Def.InitControlChange.Keys)
            {
                if (Regex.IsMatch(ccKey, @"^CC\d+$"))
                {
                    Assert.False(FilterLocalization.TryGetResourceKey(ccKey, out _));
                    Assert.Equal(ccKey, FilterLocalization.GetDisplayName(ccKey));
                }
                else
                {
                    Assert.True(FilterLocalization.TryGetResourceKey(ccKey, out _), $"Missing mapping for CC key: {ccKey}");
                }
            }

            // 2. EventFilterPage と TrackDetailWindow での英語表示・日本語即時切替・内部キー維持
            var originalGlobalFilter = new Dictionary<string, object>(SMFConverter.Def.Filter);
            var eventVm = new EventFilterViewModel();
            var eventPage = new EventFilterPage { DataContext = eventVm };
            var hostWindow = new Window { Width = 1000, Height = 600, Content = eventPage };

            var detailVm = new TrackDetailViewModel();
            var detailWindow = new TrackDetailWindow { DataContext = detailVm };

            try
            {
                hostWindow.Show();
                detailWindow.Show();

                // 英語表示: 内部キー(日本語)がそのまま露出しないこと
                var enEventTempo = eventVm.FilterMeta.Single(x => x.Key == "テンポ");
                var enEventNoteOn = eventVm.FilterChannelVoice.Single(x => x.Key == "ノート・オン");
                var enEventGsRhythm = eventVm.FilterSysEx.Single(x => x.Key == "GS リスムパート指定");
                var enEventBankMsb = eventVm.FilterControlChange.Single(x => x.Key == "BankMSB");
                var enEventCc3 = eventVm.FilterControlChange.Single(x => x.Key == "CC3");

                Assert.Equal("Tempo", enEventTempo.DisplayName);
                Assert.Equal("Note On", enEventNoteOn.DisplayName);
                Assert.Equal("GS Rhythm Part", enEventGsRhythm.DisplayName);
                Assert.Equal("Bank Select MSB", enEventBankMsb.DisplayName);
                Assert.Equal("CC3", enEventCc3.DisplayName);

                var detailTempo = detailVm.FilterMeta.Single(x => x.Key == "テンポ");
                Assert.Equal("Tempo", detailTempo.DisplayName);

                // EventFilterPage 上の全 CheckBox の英語表示に日本語文字が残っていないこと
                var japaneseRegex = new Regex(@"[\u3040-\u30FF\u4E00-\u9FFF]");
                var eventCheckBoxes = eventPage.GetVisualDescendants().OfType<CheckBox>().ToList();
                Assert.NotEmpty(eventCheckBoxes);
                Assert.All(eventCheckBoxes, cb =>
                {
                    var text = Assert.IsType<string>(cb.Content);
                    Assert.False(japaneseRegex.IsMatch(text), $"Japanese leaked in EN UI: {text}");
                });

                // 日本語へ即時切替（View/VM 再生成なし）
                SettingService.ApplyLanguage("ja-JP");
                Assert.Equal("テンポ", enEventTempo.DisplayName);
                Assert.Equal("ノート・オン", enEventNoteOn.DisplayName);
                Assert.Equal("GS リズムパート指定", enEventGsRhythm.DisplayName);
                Assert.Equal("バンクセレクト MSB", enEventBankMsb.DisplayName);
                Assert.Equal("CC3", enEventCc3.DisplayName);
                Assert.Equal("テンポ", detailTempo.DisplayName);

                // 内部辞書キー互換性: チェック操作で SMFConverter.Def.Filter へ内部キーが保存されること
                var initialChecked = enEventTempo.IsChecked;
                enEventTempo.IsChecked = !initialChecked;
                Assert.Equal(!initialChecked, SMFConverter.Def.Filter.ContainsKey("テンポ"));
                Assert.False(SMFConverter.Def.Filter.ContainsKey("Tempo"));
                enEventTempo.IsChecked = initialChecked;
                Assert.Equal(initialChecked, SMFConverter.Def.Filter.ContainsKey("テンポ"));

                // 3. 外部言語パック互換（上書きキー適用＋未定義キー英語フォールバック）
                var tempLanguagesDir = Path.Combine(Path.GetTempPath(), $"QBMidicon_LangPackTest_{Guid.NewGuid():N}");
                var deDir = Path.Combine(tempLanguagesDir, "de-DE");
                Directory.CreateDirectory(deDir);
                try
                {
                    var resxPath = Path.Combine(deDir, "QBMidicon.Resources.resx");
                    File.WriteAllText(resxPath, """
                        <?xml version="1.0" encoding="utf-8"?>
                        <root>
                          <data name="Filter_Meta_Tempo" xml:space="preserve"><value>Tempo (DE)</value></data>
                        </root>
                        """);

                    LocalizationManager.Instance.Initialize(tempLanguagesDir);
                    SettingService.ApplyLanguage("de-DE");

                    Assert.Equal("Tempo (DE)", enEventTempo.DisplayName);
                    Assert.Equal("Note On", enEventNoteOn.DisplayName);
                    Assert.Equal("CC3", enEventCc3.DisplayName);
                }
                finally
                {
                    LocalizationManager.Instance.Initialize(defaultLanguagesDir);
                    SettingService.ApplyLanguage("en-US");
                    if (Directory.Exists(tempLanguagesDir))
                    {
                        Directory.Delete(tempLanguagesDir, recursive: true);
                    }
                }
            }
            finally
            {
                SMFConverter.Def.Filter.Clear();
                foreach (var kv in originalGlobalFilter)
                {
                    SMFConverter.Def.Filter[kv.Key] = kv.Value;
                }

                detailWindow.Close();
                detailVm.Dispose();
                hostWindow.Close();
                eventVm.Dispose();
                SettingService.ApplyLanguage("en-US");
            }

            await Task.CompletedTask;
        }, TestContext.Current.CancellationToken);
    }
}
