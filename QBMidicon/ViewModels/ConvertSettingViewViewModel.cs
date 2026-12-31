using CommunityToolkit.Mvvm.ComponentModel;
using libMidi.SMF;
using libMidi.SMF.enums;
using libQBAvalonia.Attributes;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIPage<ConvertSettingPage>(CacheMode = PageCacheMode.Enabled)]
public partial class ConvertSettingPageViewModel : ViewModelBase
{
    [ObservableProperty]
    private bool _channelFix;

    [ObservableProperty]
    private bool _insertTrackName;

    [ObservableProperty]
    private bool _removeProgramChange;

    [ObservableProperty]
    private bool _replaceNoteOn;

    [ObservableProperty]
    private bool _createCodeTrack;

    [ObservableProperty]
    private bool _lyricAdjustment;

    [ObservableProperty]
    private bool _lyricPaddingPlus;

    [ObservableProperty]
    private int _sRTOffset;

    [ObservableProperty]
    private bool _sRTRemoveComment;

    [ObservableProperty]
    private bool _xFStyleConvert;

    [ObservableProperty]
    private SMFEncode _encode;

    public IReadOnlyList<SMFEncode> EncodeChoices { get; } = Enum.GetValues<SMFEncode>();

    public ConvertSettingPageViewModel()
    {
        _channelFix = SMFConverter.Def.Setting.ChannelFix;
        _insertTrackName = SMFConverter.Def.Setting.InsertTrackName;
        _removeProgramChange = SMFConverter.Def.Setting.RemoveProgramChange;
        _replaceNoteOn = SMFConverter.Def.Setting.ReplaceNoteOn;
        _createCodeTrack = SMFConverter.Def.Setting.CreateCodeTrack;
        _lyricAdjustment = SMFConverter.Def.Setting.LyricAdjustment;
        _lyricPaddingPlus = SMFConverter.Def.Setting.LyricPaddingPlus;
        _sRTOffset = SMFConverter.Def.Setting.SRTOffset;
        _sRTRemoveComment = SMFConverter.Def.Setting.SRTRemoveComment;
        _xFStyleConvert = SMFConverter.Def.Setting.XFStyleConvert;
        _encode = SMFConverter.Def.Setting.Encode;
    }

    partial void OnChannelFixChanged(bool value) => SMFConverter.Def.Setting.ChannelFix = value;

    partial void OnInsertTrackNameChanged(bool value) => SMFConverter.Def.Setting.InsertTrackName = value;

    partial void OnRemoveProgramChangeChanged(bool value) => SMFConverter.Def.Setting.RemoveProgramChange = value;

    partial void OnReplaceNoteOnChanged(bool value) => SMFConverter.Def.Setting.ReplaceNoteOn = value;

    partial void OnCreateCodeTrackChanged(bool value) => SMFConverter.Def.Setting.CreateCodeTrack = value;

    partial void OnLyricAdjustmentChanged(bool value) => SMFConverter.Def.Setting.LyricAdjustment = value;

    partial void OnLyricPaddingPlusChanged(bool value) => SMFConverter.Def.Setting.LyricPaddingPlus = value;

    partial void OnSRTOffsetChanged(int value) => SMFConverter.Def.Setting.SRTOffset = value;

    partial void OnSRTRemoveCommentChanged(bool value) => SMFConverter.Def.Setting.SRTRemoveComment = value;

    partial void OnXFStyleConvertChanged(bool value) => SMFConverter.Def.Setting.XFStyleConvert = value;

    partial void OnEncodeChanged(SMFEncode value) => SMFConverter.Def.Setting.Encode = value;
}
