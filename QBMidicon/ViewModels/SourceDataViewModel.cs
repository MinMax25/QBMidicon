using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using libMidi.Messages;
using libMidi.SMF;
using libMidi.SMF.enums;
using libMidi.SMF.interfaces;
using libQBAvalonia.Attributes;
using libQBAvalonia.DialogServices;
using libQBAvalonia.Localization;
using libQBAvalonia.WindowServices;
using QBMidicon.Contracts.Services;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIPage<SourceDataPage>(CacheMode = PageCacheMode.Enabled)]
public partial class SourceDataViewModel : ViewModelBase
{
    private readonly MidiData _midiData;
    private readonly ISettingService _settingService;
    private readonly IDialogService _dialog;
    private readonly IWindowService _windowService;

    [ObservableProperty]
    private ITrack _selectedTrack;

    [ObservableProperty]
    private ObservableCollection<MidiEvent> _tempo = new();

    [ObservableProperty]
    private ObservableCollection<MidiEvent> _key = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ReloadCommand))]
    private bool _canReload;

    public ObservableCollection<ITrack> Tracks =>
        _midiData.Origin != null ? new ObservableCollection<ITrack>(_midiData.Origin.Tracks) : new ObservableCollection<ITrack>();

    public string FilePath =>
        // MidiData.FilePath は保存時に出力先へ書き換わるため、開いたファイルは設定から取得する（v2.0.1 修正維持）
        _midiData?.Origin == null ? string.Empty : _settingService.LastOpenedFilePath;

    public string Format =>
        _midiData?.Origin == null ? string.Empty : _midiData.Origin.Format.ToString();

    public string NumberOfTracks =>
        _midiData?.Origin == null ? string.Empty : _midiData.Origin.NumberOfTrack.ToString();

    public string Division =>
        _midiData?.Origin == null ? string.Empty : $"{_midiData.Division}";

    public string MidiStd =>
        _midiData?.Origin == null ? string.Empty : _midiData.Origin.MidiStd.ToString();

    public string Lyric =>
        _midiData?.Origin == null ? string.Empty : _midiData.LyricTrack?.Lyric ?? string.Empty;

    public string SRT
    {
        get
        {
            if (_midiData.Origin?.Tracks.FirstOrDefault(x => x is XFKaraokeMessage) is not XFKaraokeMessage karaoke)
            {
                return string.Empty;
            }

            return karaoke.GetSRT(SMFConverter.Def.Setting.SRTOffset, SMFConverter.Def.Setting.SRTRemoveComment);
        }
    }

    public SourceDataViewModel(
        MidiData midiData,
        ISettingService settingService,
        IDialogService dialog,
        IWindowService windowService)
    {
        _midiData = midiData;
        _settingService = settingService;
        _dialog = dialog;
        _windowService = windowService;

        SetDetail();
        CanReload = !string.IsNullOrWhiteSpace(FilePath);
        _midiData.Converted += OnMidiDataConverted;
    }

    private void OnMidiDataConverted(object sender, EventArgs e)
    {
        SelectedTrack = null;
        OnPropertyChanged(nameof(Tracks));
        OnPropertyChanged(nameof(FilePath));
        OnPropertyChanged(nameof(Format));
        OnPropertyChanged(nameof(NumberOfTracks));
        OnPropertyChanged(nameof(Division));
        OnPropertyChanged(nameof(MidiStd));
        OnPropertyChanged(nameof(Lyric));
        OnPropertyChanged(nameof(SRT));

        SetDetail();
        CanReload = !string.IsNullOrWhiteSpace(FilePath);
    }

    public override void OnNavigatedTo(object parameter)
    {
        // Convert Settings の SRTOffset / SRTRemoveComment 変更をキャッシュ済み画面へ反映する
        OnPropertyChanged(nameof(SRT));
    }

    [RelayCommand]
    public async Task ShowTrackDetailAsync()
    {
        if (SelectedTrack == null)
        {
            return;
        }

        await _windowService.ShowWindowAsync<TrackDetailWindow, TrackDetailViewModel>(
            parameter: SelectedTrack,
            owner: GetActiveWindow());
    }

    [RelayCommand(CanExecute = nameof(CanExecuteReload))]
    public async Task ReloadAsync()
    {
        if (await _dialog.ShowConfirmAsync(
                Text("Source_ReloadConfirm", "Reload the current file?"),
                Text("Source_Reload", "Reload")) != true)
        {
            return;
        }

        try
        {
            var result = SMFLoader.Load(FilePath);
            var convType = result.IsMultiTimber ? ConvertType.MultiTimber : ConvertType.Instrument;

            SMFConverter.Convert(convType, result, _midiData);
            _midiData.Converted?.Invoke(_midiData, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            Trace.TraceError($"Failed to reload SMF '{FilePath}': {ex}");
            await _dialog.ShowErrorAsync(Text("Error_ReloadFailed", "Failed to reload the file."));
        }
    }

    private bool CanExecuteReload()
    {
        return CanReload;
    }

    private void SetDetail()
    {
        Tempo.Clear();
        foreach (var midiEvent in _midiData.GetAllEvents().Where(x => x.Message is Tempo))
        {
            Tempo.Add(midiEvent);
        }

        Key.Clear();
        foreach (var midiEvent in _midiData.GetAllEvents().Where(x => x.Message is KeySignature))
        {
            Key.Add(midiEvent);
        }
    }

    private static Window GetActiveWindow()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
        }

        return null;
    }

    private static string Text(string key, string fallback)
    {
        return LocalizationManager.Instance[$"QBMidicon.Resources.{key}"] ?? fallback;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _midiData.Converted -= OnMidiDataConverted;
        }

        base.Dispose(disposing);
    }
}
