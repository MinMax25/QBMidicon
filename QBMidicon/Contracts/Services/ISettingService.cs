using System.ComponentModel;
using libQBAvalonia.Enums;
using QBMidicon.Models;

namespace QBMidicon.Contracts.Services;

public interface ISettingService : INotifyPropertyChanged, IDisposable
{
    BaseTheme BaseTheme { get; set; }

    string ThemeColor { get; set; }

    string Language { get; set; }

    string LastOpenedFilePath { get; set; }

    string LastSaveFolderPath { get; set; }

    SettingLoadReport Load();

    void Save();
}
