using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using libMidi.SMF;
using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using libQBAvalonia.UndoRedo;
using libQBAvalonia.WindowServices;
using Microsoft.Extensions.DependencyInjection;
using QBMidicon.Contracts.Services;
using QBMidicon.Models;
using QBMidicon.Services;
using QBMidicon.Utilities;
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

    [Fact]
    public async Task R09_R10_TabControlFontSizeAndTrackDetailMeasureColumnWidthAreAdjusted()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
            LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));
            SettingService.ApplyLanguage("en-US");

            var app = Application.Current;
            Assert.NotNull(app);

            // R09: TabItem 見出しサイズがページタイトル(24)より控えめ(15)に設定されていること
            Assert.True(app.TryGetResource("LargeFontSize", null, out var pageTitleSizeObj));
            Assert.True(app.TryGetResource("TabItemHeaderFontSize", null, out var tabSizeObj));
            var pageTitleSize = Assert.IsType<double>(pageTitleSizeObj);
            var tabHeaderSize = Assert.IsType<double>(tabSizeObj);
            Assert.True(tabHeaderSize < pageTitleSize, $"TabItemHeaderFontSize ({tabHeaderSize}) should be smaller than LargeFontSize ({pageTitleSize}).");
            Assert.Equal(15d, tabHeaderSize);

            var midiData = new MidiData();
            var tempSettingPath = Path.Combine(Path.GetTempPath(), $"QBMidicon_R09_{Guid.NewGuid():N}.toml");
            var settingService = new SettingService(new TomlSettingStore<AppSettings>(tempSettingPath), new ThemeSelectorService());
            var sourceVm = new SourceDataViewModel(midiData, settingService, new FakeDialogService(), new WindowService(new ServiceCollection().BuildServiceProvider()));
            var sourcePage = new SourceDataPage { DataContext = sourceVm };
            var host = new Window { Width = 1000, Height = 640, Content = sourcePage };

            try
            {
                host.Show();
                host.UpdateLayout();

                var tabItems = sourcePage.GetVisualDescendants().OfType<TabItem>().ToList();
                Assert.Equal(5, tabItems.Count);
                Assert.All(tabItems, ti => Assert.Equal(15d, ti.FontSize));
            }
            finally
            {
                host.Close();
                sourceVm.Dispose();
                if (File.Exists(tempSettingPath))
                {
                    File.Delete(tempSettingPath);
                }
            }

            // R10: TrackDetailWindow の小節列が 00001:01:000 を省略せず表示できる初期幅であること
            var detailVm = new TrackDetailViewModel();
            var detail = new TrackDetailWindow { DataContext = detailVm };
            try
            {
                detail.Show();
                detail.UpdateLayout();

                var grid = detail.GetVisualDescendants().OfType<DataGrid>().Single();
                var measureCol = grid.Columns[1];
                Assert.True(measureCol.Width.Value >= 156, $"Measure column Width ({measureCol.Width.Value}) is too narrow.");
                Assert.True(measureCol.MinWidth >= 136, $"Measure column MinWidth ({measureCol.MinWidth}) is too narrow.");
            }
            finally
            {
                detail.Close();
                detailVm.Dispose();
            }
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task R11_MainFivePagesAreCachedReusedUpdatedAndDisposedProperly()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
            LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));
            SettingService.ApplyLanguage("en-US");

            // メイン5ページがすべて PageCacheMode.Enabled で登録されていること
            Type[] mainPageVmTypes =
            [
                typeof(SourceDataViewModel),
                typeof(ConvertedDataViewModel),
                typeof(EventFilterViewModel),
                typeof(ConvertSettingPageViewModel),
                typeof(SettingViewModel),
            ];

            foreach (var vmType in mainPageVmTypes)
            {
                var attr = vmType.GetCustomAttribute<DIPageAttribute>();
                Assert.NotNull(attr);
                Assert.Equal(PageCacheMode.Enabled, attr.CacheMode);
            }

            var tempSettingPath = Path.Combine(Path.GetTempPath(), $"QBMidicon_R11_{Guid.NewGuid():N}.toml");
            var services = new ServiceCollection();
            services.AddSingleton<IPageService, PageService>();
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<ISettingStore<AppSettings>>(new TomlSettingStore<AppSettings>(tempSettingPath));
            services.AddSingleton<IDialogService, FakeDialogService>();
            services.AddSingleton<IUndoManager, UndoManager>();
            services.AddSingleton<IWindowService, WindowService>();
            services.AddSingleton<MidiData>();
            DIAttributeRegistrar.Register(services, typeof(App).Assembly);

            var provider = services.BuildServiceProvider();
            var enabledHost = new Panel();
            var disabledHost = new ContentControl();
            var hostWindow = new Window
            {
                Width = 1000,
                Height = 640,
                Content = new Grid { Children = { enabledHost, disabledHost } }
            };

            try
            {
                hostWindow.Show();
                var nav = provider.GetRequiredService<INavigationService>();
                var pageService = provider.GetRequiredService<IPageService>();
                var midiData = provider.GetRequiredService<MidiData>();
                nav.Initialize(enabledHost, disabledHost);

                // 初回生成のインスタンスを記録
                var firstViews = new Dictionary<Type, Control>();
                var firstVms = new Dictionary<Type, object?>();
                foreach (var vmType in mainPageVmTypes)
                {
                    Assert.True(nav.NavigateTo(vmType.FullName!));
                    var visible = Assert.Single(enabledHost.Children, c => c.IsVisible);
                    firstViews[vmType] = visible;
                    firstVms[vmType] = visible.DataContext;
                }

                // Source ページのタブ選択状態を変更してから他ページへ往復
                Assert.True(nav.NavigateTo(typeof(SourceDataViewModel).FullName!));
                hostWindow.UpdateLayout();
                var sourcePage = Assert.IsType<SourceDataPage>(firstViews[typeof(SourceDataViewModel)]);
                var sourceTab = sourcePage.GetVisualDescendants().OfType<TabControl>().Single();
                sourceTab.SelectedIndex = 2;

                // 2周目遷移：同一の View / ViewModel が再利用されること
                foreach (var vmType in mainPageVmTypes.Skip(1).Concat([typeof(SourceDataViewModel)]))
                {
                    Assert.True(nav.NavigateTo(vmType.FullName!));
                    var visible = Assert.Single(enabledHost.Children, c => c.IsVisible);
                    Assert.Same(firstViews[vmType], visible);
                    Assert.Same(firstVms[vmType], visible.DataContext);
                }

                // タブ状態が維持されていること
                Assert.Equal(2, sourceTab.SelectedIndex);

                // データ更新時に無効な選択がクリアされ、イベント購読が重複しないこと
                var sourceVm = Assert.IsType<SourceDataViewModel>(firstVms[typeof(SourceDataViewModel)]);
                var convertedVm = Assert.IsType<ConvertedDataViewModel>(firstVms[typeof(ConvertedDataViewModel)]);
                var dummyTrack = new TrackItemViewModel(new libMidi.SMF.Track(midiData));
                convertedVm.SelectedTrack = dummyTrack;
                int tracksNotifyCount = 0;
                sourceVm.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(SourceDataViewModel.Tracks))
                    {
                        tracksNotifyCount++;
                    }
                };

                midiData.Converted?.Invoke(midiData, EventArgs.Empty);
                Assert.Null(convertedVm.SelectedTrack);
                Assert.Equal(1, tracksNotifyCount);

                // 終了時解放：PageService.Dispose() でキャッシュ済み ViewModel の購読が解除されること
                nav.UnsubscribeNavigation();
                ((IDisposable)pageService).Dispose();

                midiData.Converted?.Invoke(midiData, EventArgs.Empty);
                Assert.Equal(1, tracksNotifyCount);
            }
            finally
            {
                hostWindow.Close();
                provider.Dispose();
                if (File.Exists(tempSettingPath))
                {
                    File.Delete(tempSettingPath);
                }
            }
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task R12_SaveDialogFitsAllControlsAndButtonsInFixedSizeAndExecutesCommands()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
            LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));

            var app = Application.Current;
            Assert.NotNull(app);
            var originalTheme = app.RequestedThemeVariant;

            try
            {
                foreach (var lang in new[] { "en-US", "ja-JP" })
                {
                    foreach (var theme in new[] { ThemeVariant.Dark, ThemeVariant.Light })
                    {
                        SettingService.ApplyLanguage(lang);
                        app.RequestedThemeVariant = theme;

                        var vm = new SaveViewModel(new FakeDialogService());
                        vm.ReceiveParameter(new SaveParameter
                        {
                            FolderPath = @"C:\Temp\Out",
                            FileName = "sample_song",
                            IsRawData = true,
                            IsFilteredData = true,
                            IsLyricTrackData = true,
                            IsLyricTextData = false,
                            IsLyricSRTData = true,
                        });

                        var window = new SavePage { DataContext = vm };
                        try
                        {
                            window.Show();
                            window.UpdateLayout();

                            Assert.False(window.CanResize);
                            Assert.False(window.ShowInTaskbar);
                            Assert.False(window.CanMinimize);
                            Assert.False(window.CanMaximize);

                            var checkBoxes = window.GetVisualDescendants().OfType<CheckBox>().ToList();
                            Assert.Equal(5, checkBoxes.Count);

                            var saveButton = window.FindControl<Button>("SaveButton");
                            var cancelButton = window.FindControl<Button>("CancelButton");
                            Assert.NotNull(saveButton);
                            Assert.NotNull(cancelButton);
                            Assert.True(saveButton.IsVisible);
                            Assert.True(cancelButton.IsVisible);
                            Assert.True(saveButton.Bounds.Width >= 100 && saveButton.Bounds.Height >= 30);
                            Assert.True(cancelButton.Bounds.Width >= 100 && cancelButton.Bounds.Height >= 30);

                            // 固定ウィンドウのクライアント領域内に全5チェックボックスと保存/キャンセルボタンが収まること
                            var clientBounds = new Rect(0, 0, window.Bounds.Width, window.Bounds.Height);
                            foreach (var ctrl in checkBoxes.Cast<Control>().Concat([saveButton, cancelButton]))
                            {
                                var topLeft = ctrl.TranslatePoint(new Point(0, 0), window);
                                var bottomRight = ctrl.TranslatePoint(new Point(ctrl.Bounds.Width, ctrl.Bounds.Height), window);
                                Assert.NotNull(topLeft);
                                Assert.NotNull(bottomRight);
                                Assert.True(topLeft.Value.Y >= 0 && bottomRight.Value.Y <= clientBounds.Height + 0.5,
                                    $"Control '{ctrl.Name ?? ctrl.GetType().Name}' clipped vertically in {lang}/{theme}: [{topLeft.Value.Y}..{bottomRight.Value.Y}] vs {clientBounds.Height}");
                                Assert.True(topLeft.Value.X >= 0 && bottomRight.Value.X <= clientBounds.Width + 0.5,
                                    $"Control '{ctrl.Name ?? ctrl.GetType().Name}' clipped horizontally in {lang}/{theme}: [{topLeft.Value.X}..{bottomRight.Value.X}] vs {clientBounds.Width}");
                            }
                        }
                        finally
                        {
                            window.Close();
                        }
                    }
                }

                // コマンド動作検証：Save / Cancel
                SettingService.ApplyLanguage("en-US");
                var saveVm = new SaveViewModel(new FakeDialogService());
                saveVm.ReceiveParameter(new SaveParameter { FolderPath = @"C:\Out", FileName = "test" });
                bool saveClosed = false;
                saveVm.CloseRequested += (_, _) => saveClosed = true;
                saveVm.SaveCommand.Execute(null);
                Assert.True(saveClosed);
                var savedResult = Assert.IsType<SaveParameter>(saveVm.GetResult());
                Assert.Equal(@"C:\Out", savedResult.FolderPath);
                Assert.Equal("test", savedResult.FileName);

                var cancelVm = new SaveViewModel(new FakeDialogService());
                bool cancelClosed = false;
                cancelVm.CloseRequested += (_, _) => cancelClosed = true;
                cancelVm.CancelCommand.Execute(null);
                Assert.True(cancelClosed);
                Assert.Null(cancelVm.GetResult());
            }
            finally
            {
                app.RequestedThemeVariant = originalTheme;
                SettingService.ApplyLanguage("en-US");
            }
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task R13_SrtOffsetNumericValidationHandlesIntermediateInvalidOutOfRangeAndCommitCancel()
    {
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
            LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));
            SettingService.ApplyLanguage("en-US");

            var originalOffset = SMFConverter.Def.Setting.SRTOffset;
            SMFConverter.Def.Setting.SRTOffset = 100;

            var vm = new ConvertSettingPageViewModel();
            var page = new ConvertSettingPage(vm);
            var host = new Window { Width = 1000, Height = 700, Content = page };

            try
            {
                host.Show();
                host.UpdateLayout();

                var textBox = page.FindControl<TextBox>("SrtOffsetTextBox");
                var errorText = page.FindControl<TextBlock>("SrtOffsetErrorText");
                Assert.NotNull(textBox);
                Assert.NotNull(errorText);
                Assert.Equal("100", vm.SRTOffsetText);
                Assert.False(vm.HasSRTOffsetError);
                Assert.False(DataValidationErrors.GetHasErrors(textBox));

                // 編集途中の空欄・負号のみは許容し、直前の妥当値を破壊しない
                vm.SRTOffsetText = string.Empty;
                Assert.Equal(100, vm.SRTOffset);
                Assert.Equal(100, SMFConverter.Def.Setting.SRTOffset);
                Assert.False(vm.HasSRTOffsetError);
                Assert.False(DataValidationErrors.GetHasErrors(textBox));

                vm.SRTOffsetText = "-";
                Assert.Equal(100, vm.SRTOffset);
                Assert.Equal(100, SMFConverter.Def.Setting.SRTOffset);
                Assert.False(vm.HasSRTOffsetError);

                // 負値の妥当な整数は即時反映
                vm.SRTOffsetText = "-250";
                Assert.Equal(-250, vm.SRTOffset);
                Assert.Equal(-250, SMFConverter.Def.Setting.SRTOffset);
                Assert.False(vm.HasSRTOffsetError);

                // 不正文字：設定を破壊せず、生の例外ではなくローカライズ済み短文エラーを表示
                vm.SRTOffsetText = "abc";
                Assert.Equal(-250, vm.SRTOffset);
                Assert.Equal(-250, SMFConverter.Def.Setting.SRTOffset);
                Assert.True(vm.HasSRTOffsetError);
                Assert.Equal("Enter a valid integer.", vm.SRTOffsetError);
                Assert.DoesNotContain("Exception", vm.SRTOffsetError, StringComparison.OrdinalIgnoreCase);

                // 日本語切替時にエラー文言も即時更新
                SettingService.ApplyLanguage("ja-JP");
                Assert.Equal("整数を入力してください。", vm.SRTOffsetError);

                // 範囲外値：設定を破壊せず範囲外エラーを表示
                vm.SRTOffsetText = "9999999999999";
                Assert.Equal(-250, vm.SRTOffset);
                Assert.Equal(-250, SMFConverter.Def.Setting.SRTOffset);
                Assert.True(vm.HasSRTOffsetError);
                Assert.Equal("入力値が範囲外です。", vm.SRTOffsetError);

                // 不正状態のまま確定（フォーカス移動相当）しても直前の妥当値へ復元し設定を保護
                vm.CommitSRTOffset();
                Assert.Equal(-250, vm.SRTOffset);
                Assert.Equal("-250", vm.SRTOffsetText);
                Assert.False(vm.HasSRTOffsetError);

                // 空欄で取消（Escape相当）しても直前の妥当値へ復元
                vm.SRTOffsetText = string.Empty;
                vm.CancelSRTOffsetEdit();
                Assert.Equal(-250, vm.SRTOffset);
                Assert.Equal("-250", vm.SRTOffsetText);
                Assert.False(vm.HasSRTOffsetError);

                // 符号付き正数の確定で正規化・即時反映
                vm.SRTOffsetText = " +500 ";
                vm.CommitSRTOffset();
                Assert.Equal(500, vm.SRTOffset);
                Assert.Equal("500", vm.SRTOffsetText);
                Assert.Equal(500, SMFConverter.Def.Setting.SRTOffset);
                Assert.False(vm.HasSRTOffsetError);
            }
            finally
            {
                host.Close();
                vm.Dispose();
                SMFConverter.Def.Setting.SRTOffset = originalOffset;
                SettingService.ApplyLanguage("en-US");
            }
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task R14_WindowBoundsHelperClampsHighDpiSmallWorkAreaAndMultiMonitorNegativeCoords()
    {
        // 1. 100% DPI (1920x1032): 全ウィンドウの通常サイズを維持
        var work100 = new PixelRect(0, 0, 1920, 1032);
        var shell100 = WindowBoundsHelper.FitToWorkingArea(1300, 800, 840, 600, work100, 1.0);
        Assert.Equal(1300, shell100.Width);
        Assert.Equal(800, shell100.Height);
        Assert.True(shell100.Position.X >= 0 && shell100.Position.Y >= 0);

        var detail100 = WindowBoundsHelper.FitToWorkingArea(1100, 700, 640, 420, work100, 1.0);
        Assert.Equal(1100, detail100.Width);
        Assert.Equal(700, detail100.Height);
        Assert.True(detail100.Position.Y >= 0);

        // 2. 150% DPI (1920x1032 => 1280x688 DIP): TrackDetail(1100x700) と Shell(1300x800) が作業領域内に収まりタイトルバーが画面外に出ない
        var detail150 = WindowBoundsHelper.FitToWorkingArea(1100, 700, 640, 420, work100, 1.5, new PixelPoint(100, -40));
        Assert.Equal(1100, detail150.Width);
        Assert.True(detail150.Height <= 648, $"TrackDetail height ({detail150.Height}) exceeded 150% working area.");
        Assert.True(detail150.Position.Y >= work100.Y);
        var detail150OuterH = (int)Math.Ceiling((detail150.Height + WindowBoundsHelper.DefaultFrameHeightDip) * 1.5);
        Assert.True(detail150.Position.Y + detail150OuterH <= work100.Bottom);

        var shell150 = WindowBoundsHelper.FitToWorkingArea(1300, 800, 840, 600, work100, 1.5);
        Assert.True(shell150.Width <= 1264);
        Assert.True(shell150.Height <= 648);
        Assert.True(shell150.Position.X >= work100.X && shell150.Position.Y >= work100.Y);

        var save150 = WindowBoundsHelper.FitToWorkingArea(720, 440, 0, 0, work100, 1.5);
        Assert.Equal(720, save150.Width);
        Assert.Equal(440, save150.Height);
        Assert.True(save150.Position.X >= work100.X && save150.Position.Y >= work100.Y);

        // 3. 125% DPI (1920x1032 => 1536x825.6 DIP): Shell(1300x800) の高さが収まる
        var shell125 = WindowBoundsHelper.FitToWorkingArea(1300, 800, 840, 600, work100, 1.25);
        Assert.Equal(1300, shell125.Width);
        Assert.True(shell125.Height <= 785);
        Assert.True(shell125.Position.Y >= work100.Y);

        // 4. 小さい作業領域 (1024x600 @ 150% => 682x400 DIP): MinWidth/MinHeight も安全にクランプ
        var smallWork = new PixelRect(0, 0, 1024, 600);
        var smallSave = WindowBoundsHelper.FitToWorkingArea(720, 440, 0, 0, smallWork, 1.5);
        Assert.True(smallSave.Width <= 666);
        Assert.True(smallSave.Height <= 360);
        Assert.True(smallSave.Position.X >= 0 && smallSave.Position.Y >= 0);

        // 5. 複数モニター・負座標 ((-1920, -100, 1920, 1032) @ 150%)
        var leftMonitor = new PixelRect(-1920, -100, 1920, 1032);
        var multiDetail = WindowBoundsHelper.FitToWorkingArea(1100, 700, 640, 420, leftMonitor, 1.5, new PixelPoint(-2000, -250));
        Assert.True(multiDetail.Position.X >= leftMonitor.X);
        Assert.True(multiDetail.Position.Y >= leftMonitor.Y);
        var multiOuterW = (int)Math.Ceiling((multiDetail.Width + WindowBoundsHelper.DefaultFrameWidthDip) * 1.5);
        var multiOuterH = (int)Math.Ceiling((multiDetail.Height + WindowBoundsHelper.DefaultFrameHeightDip) * 1.5);
        Assert.True(multiDetail.Position.X + multiOuterW <= leftMonitor.Right);
        Assert.True(multiDetail.Position.Y + multiOuterH <= leftMonitor.Bottom);

        // 6. 縮小高さ時でも SavePage のフッター(Save/Cancel)が可視・クリップなしを維持すること
        await HeadlessTestSession.Instance.Value.Dispatch(() =>
        {
            LocalizationManager.Instance.RegisterResourceManager("QBMidicon.Resources", QBMidicon.Resources.ResourceManager);
            LocalizationManager.Instance.Initialize(Path.Combine(AppContext.BaseDirectory, "Languages"));
            SettingService.ApplyLanguage("ja-JP");

            var vm = new SaveViewModel(new FakeDialogService());
            var saveWindow = new SavePage
            {
                DataContext = vm,
                Width = smallSave.Width,
                Height = smallSave.Height
            };

            try
            {
                saveWindow.Show();
                saveWindow.UpdateLayout();

                var saveBtn = saveWindow.FindControl<Button>("SaveButton");
                var cancelBtn = saveWindow.FindControl<Button>("CancelButton");
                Assert.NotNull(saveBtn);
                Assert.NotNull(cancelBtn);
                Assert.True(saveBtn.IsVisible);
                Assert.True(cancelBtn.IsVisible);

                foreach (var btn in new[] { saveBtn, cancelBtn })
                {
                    var tl = btn.TranslatePoint(new Point(0, 0), saveWindow);
                    var br = btn.TranslatePoint(new Point(btn.Bounds.Width, btn.Bounds.Height), saveWindow);
                    Assert.NotNull(tl);
                    Assert.NotNull(br);
                    Assert.True(tl.Value.Y >= 0 && br.Value.Y <= saveWindow.Bounds.Height + 0.5);
                    Assert.True(tl.Value.X >= 0 && br.Value.X <= saveWindow.Bounds.Width + 0.5);
                }
            }
            finally
            {
                saveWindow.Close();
                SettingService.ApplyLanguage("en-US");
            }
        }, TestContext.Current.CancellationToken);
    }
}
