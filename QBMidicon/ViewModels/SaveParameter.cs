using CommunityToolkit.Mvvm.ComponentModel;

namespace QBMidicon.ViewModels;

public partial class SaveParameter : ObservableObject
{
    [ObservableProperty]
    private string _folderPath = string.Empty;

    [ObservableProperty]
    private string _fileName = string.Empty;

    [ObservableProperty]
    private bool _isRawData = true;

    [ObservableProperty]
    private bool _isFilteredData = true;

    [ObservableProperty]
    private bool _isLyricTrackData = true;

    [ObservableProperty]
    private bool _isLyricTextData = true;

    [ObservableProperty]
    private bool _isLyricSRTData = true;

    public SaveParameter()
    {
    }

    public SaveParameter(string folderOrFilePath, string name)
    {
        FolderPath = Path.GetDirectoryName(folderOrFilePath) ?? folderOrFilePath ?? string.Empty;
        FileName = name ?? string.Empty;
    }
}
