using libQBAvalonia.Enums;

namespace QBMidicon.Contracts.Services;

public interface IThemeSelectorService
{
    void SetTheme(BaseTheme theme, string colorName);
}
