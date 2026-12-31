using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using libQBAvalonia.Attributes;
using libQBAvalonia.Enums;
using libQBAvalonia.Localization;
using libQBAvalonia.Settings;
using QBMidicon.Contracts.Services;
using QBMidicon.Models;

namespace QBMidicon.Services;

[DISingleton<ISettingService>]
public partial class SettingService : ObservableObject, ISettingService
{
    private readonly ISettingStore<AppSettings> _settingStore;
    private readonly IThemeSelectorService _themeSelector;

    public const string DefaultLanguage = "en-US";

    private bool _isLoaded;

    [ObservableProperty]
    private BaseTheme _baseTheme = BaseTheme.Dark;

    [ObservableProperty]
    private string _themeColor = ThemeSelectorService.DefaultAccentColor;

    [ObservableProperty]
    private string _language = DefaultLanguage;

    [ObservableProperty]
    private string _lastOpenedFilePath = string.Empty;

    [ObservableProperty]
    private string _lastSaveFolderPath = string.Empty;

    public SettingService(
        ISettingStore<AppSettings> settingStore,
        IThemeSelectorService themeSelector)
    {
        _settingStore = settingStore;
        _themeSelector = themeSelector;
    }

    partial void OnBaseThemeChanged(BaseTheme value)
    {
        _themeSelector?.SetTheme(value, ThemeColor);
    }

    partial void OnThemeColorChanged(string value)
    {
        _themeSelector?.SetTheme(BaseTheme, value);
    }

    partial void OnLanguageChanged(string value)
    {
        ApplyLanguage(value);
    }

    public SettingLoadReport Load()
    {
        var result = _settingStore.Load();
        var settings = result.Settings;

        string invalidLanguage = null;
        string unavailableLanguage = null;
        var languageCode = settings.Language;
        if (!IsValidLanguageCode(languageCode))
        {
            invalidLanguage = languageCode;
            languageCode = DefaultLanguage;
        }
        else if (!IsAvailableLanguage(languageCode))
        {
            unavailableLanguage = languageCode;
            languageCode = DefaultLanguage;
        }

        BaseTheme = settings.BaseTheme;
        ThemeColor = ThemeSelectorService.NormalizeAccentColor(settings.ThemeColor);
        Language = languageCode;
        LastOpenedFilePath = settings.LastOpenedFilePath ?? string.Empty;
        LastSaveFolderPath = settings.LastSaveFolderPath ?? string.Empty;

        ApplyLanguage(Language);
        _themeSelector?.SetTheme(BaseTheme, ThemeColor);

        _isLoaded = true;

        return new SettingLoadReport(
            result.BackupPath,
            invalidLanguage,
            unavailableLanguage,
            LocalizationManager.Instance.LanguagePackErrors);
    }

    public void Save()
    {
        if (!_isLoaded)
        {
            return;
        }

        _settingStore.Save(new AppSettings
        {
            BaseTheme = BaseTheme,
            ThemeColor = ThemeColor,
            Language = Language,
            LastOpenedFilePath = LastOpenedFilePath ?? string.Empty,
            LastSaveFolderPath = LastSaveFolderPath ?? string.Empty
        });
    }

    public static bool IsValidLanguageCode(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return false;
        }

        if (LocalizationManager.Instance.AvailableLanguages
            .Any(l => string.Equals(l.Code, languageCode, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        try
        {
            CultureInfo.GetCultureInfo(languageCode, predefinedOnly: true);
            return true;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }

    public static bool IsAvailableLanguage(string languageCode)
    {
        return LocalizationManager.Instance.AvailableLanguages
            .Any(l => string.Equals(l.Code, languageCode, StringComparison.OrdinalIgnoreCase));
    }

    public static void ApplyLanguage(string cultureCode)
    {
        CultureInfo culture;
        try
        {
            culture = new CultureInfo(cultureCode);
        }
        catch (CultureNotFoundException)
        {
            culture = new CultureInfo(DefaultLanguage);
        }

        Resources.Culture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        if (Avalonia.Application.Current is { } application)
        {
            application.Resources["ContentControlThemeFontFamily"] = new Avalonia.Media.FontFamily(
                culture.TwoLetterISOLanguageName == "ja" ? "Meiryo UI" : "Segoe UI, Meiryo UI");
        }

        LocalizationManager.Instance.SetCulture(culture.Name);
    }

    public void Dispose()
    {
    }
}
