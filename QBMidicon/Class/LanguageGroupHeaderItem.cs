#nullable enable

using System.ComponentModel;
using libQBAvalonia.Localization;

namespace QBMidicon.Class;

public sealed class LanguageGroupHeaderItem : INotifyPropertyChanged
{
    public static readonly LanguageGroupHeaderItem BuiltIn = new("QBMidicon.Resources.BuiltInLanguages");
    public static readonly LanguageGroupHeaderItem LanguagePacks = new("QBMidicon.Resources.LanguagePacks");

    private readonly string _key;

    private LanguageGroupHeaderItem(string key)
    {
        _key = key;
        LocalizationManager.Instance.PropertyChanged += (_, _) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayName)));
    }

    public string Code => string.Empty;

    public string DisplayName => LocalizationManager.Instance[_key] ?? _key;

    public event PropertyChangedEventHandler? PropertyChanged;
}
