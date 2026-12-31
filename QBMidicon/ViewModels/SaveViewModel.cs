using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.WindowServices;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIWindow<SavePage>]
public partial class SaveViewModel : ViewModelBase, IParameterReceiver, IResultProvider<object>
{
    private readonly IDialogService _dialog;

    [ObservableProperty]
    private string _title;

    [ObservableProperty]
    private SaveParameter _param = new();

    private SaveParameter Result { get; set; }

    public event EventHandler CloseRequested;

    public SaveViewModel(IDialogService dialog)
    {
        _dialog = dialog;
        _title = LocalizationManager.Instance["QBMidicon.Resources.Save_Title"] ?? "Save SMF File";
    }

    [RelayCommand]
    private async Task SelectFolderAsync()
    {
        var dialogTitle = LocalizationManager.Instance["QBMidicon.Resources.Save_SelectFolder"] ?? "Select Folder";
        var path = await _dialog.ShowSelectFolderDialog(dialogTitle, Param.FolderPath);
        if (!string.IsNullOrWhiteSpace(path))
        {
            Param.FolderPath = path;
        }
    }

    [RelayCommand]
    private void Save()
    {
        Result = new SaveParameter
        {
            FolderPath = Param.FolderPath,
            FileName = Param.FileName,
            IsRawData = Param.IsRawData,
            IsFilteredData = Param.IsFilteredData,
            IsLyricTrackData = Param.IsLyricTrackData,
            IsLyricTextData = Param.IsLyricTextData,
            IsLyricSRTData = Param.IsLyricSRTData
        };

        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void Cancel()
    {
        Result = null;
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    public void ReceiveParameter(object parameter)
    {
        if (parameter is not SaveParameter p)
        {
            return;
        }

        Param.FolderPath = p.FolderPath;
        Param.FileName = p.FileName;
        Param.IsRawData = p.IsRawData;
        Param.IsFilteredData = p.IsFilteredData;
        Param.IsLyricTrackData = p.IsLyricTrackData;
        Param.IsLyricTextData = p.IsLyricTextData;
        Param.IsLyricSRTData = p.IsLyricSRTData;
    }

    public object GetResult()
    {
        return Result;
    }
}
