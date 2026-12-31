using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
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
}
