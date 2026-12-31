using Avalonia.Media;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using QBMidicon.Class;
using QBMidicon.Contracts.Services;
using QBMidicon.Services;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIPage<SettingPage>(CacheMode = PageCacheMode.Enabled)]
public partial class SettingViewModel : ViewModelBase
{
    private readonly ISettingService _settingService;

    private static readonly Dictionary<string, string> DisplayNameOverrides = new()
    {
        ["zh-TW"] = "繁體中文",
        ["zh-CN"] = "简体中文",
        ["ko-KR"] = "한국어",
        ["es-ES"] = "Español",
        ["pt-BR"] = "Português (Brasil)",
        ["de-DE"] = "Deutsch",
        ["fr-FR"] = "Français",
    };

    private static readonly string[] BuiltInOrder = ["ja-JP", "en-US"];

    public ISettingService Setting => _settingService;

    public Dictionary<string, Brush> AccentColors { get; }

    public string SelectedAccentColor
    {
        get => Setting.ThemeColor;
        set
        {
            // Avalonia ComboBox は画面離脱時に null を書き戻す場合があるためガードする
            if (!string.IsNullOrEmpty(value))
            {
                Setting.ThemeColor = value;
            }

            OnPropertyChanged();
        }
    }

    public string SelectedLanguageCode
    {
        get => Setting.Language;
        set
        {
            if (!string.IsNullOrEmpty(value))
            {
                Setting.Language = value;
            }

            OnPropertyChanged();
        }
    }

    public IReadOnlyList<object> AvailableLanguages
    {
        get
        {
            var languages = LocalizationManager.Instance.AvailableLanguages
                .Select(l => DisplayNameOverrides.TryGetValue(l.Code, out var name)
                    ? new LanguageInfo { Code = l.Code, DisplayName = name, IsBuiltIn = l.IsBuiltIn }
                    : l)
                .ToList();

            var builtIn = BuiltInOrder
                .Select(code => languages.FirstOrDefault(l => l.Code == code))
                .Where(l => l != null)
                .ToList();

            var external = languages
                .Where(l => !l.IsBuiltIn)
                .OrderBy(l => l.DisplayName, StringComparer.Ordinal)
                .ToList();

            var result = new List<object>();
            if (builtIn.Count > 0)
            {
                result.Add(LanguageGroupHeaderItem.BuiltIn);
                result.AddRange(builtIn);
            }

            if (external.Count > 0)
            {
                result.Add(LanguageGroupHeaderItem.LanguagePacks);
                result.AddRange(external);
            }

            return result;
        }
    }

    public SettingViewModel(ISettingService settingService)
    {
        _settingService = settingService;
        AccentColors = ThemeSelectorService.AccentColors
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .ToDictionary(x => x.Key, x => (Brush)new SolidColorBrush(x.Value));
    }
}
