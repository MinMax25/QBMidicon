using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using libMidi.SMF;
using libMidi.SMF.enums;
using libQBAvalonia.Attributes;
using libQBAvalonia.Localization;
using QBMidicon.Views;

namespace QBMidicon.ViewModels;

[DIPage<ConvertSettingPage>(CacheMode = PageCacheMode.Enabled)]
public partial class ConvertSettingPageViewModel : ViewModelBase
{
    private enum SrtOffsetErrorKind
    {
        None,
        Invalid,
        OutOfRange
    }

    private SrtOffsetErrorKind _srtOffsetErrorKind;
    private bool _isSyncingSrtOffsetText;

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
    private string _sRTOffsetText = "0";

    [ObservableProperty]
    private string _sRTOffsetError = string.Empty;

    [ObservableProperty]
    private bool _hasSRTOffsetError;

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
        _sRTOffsetText = _sRTOffset.ToString(CultureInfo.InvariantCulture);
        _sRTRemoveComment = SMFConverter.Def.Setting.SRTRemoveComment;
        _xFStyleConvert = SMFConverter.Def.Setting.XFStyleConvert;
        _encode = SMFConverter.Def.Setting.Encode;

        LocalizationManager.Instance.PropertyChanged += OnLocalizationChanged;
    }

    partial void OnChannelFixChanged(bool value) => SMFConverter.Def.Setting.ChannelFix = value;

    partial void OnInsertTrackNameChanged(bool value) => SMFConverter.Def.Setting.InsertTrackName = value;

    partial void OnRemoveProgramChangeChanged(bool value) => SMFConverter.Def.Setting.RemoveProgramChange = value;

    partial void OnReplaceNoteOnChanged(bool value) => SMFConverter.Def.Setting.ReplaceNoteOn = value;

    partial void OnCreateCodeTrackChanged(bool value) => SMFConverter.Def.Setting.CreateCodeTrack = value;

    partial void OnLyricAdjustmentChanged(bool value) => SMFConverter.Def.Setting.LyricAdjustment = value;

    partial void OnLyricPaddingPlusChanged(bool value) => SMFConverter.Def.Setting.LyricPaddingPlus = value;

    partial void OnSRTOffsetChanged(int value)
    {
        SMFConverter.Def.Setting.SRTOffset = value;

        if (!_isSyncingSrtOffsetText)
        {
            _isSyncingSrtOffsetText = true;
            try
            {
                SRTOffsetText = value.ToString(CultureInfo.InvariantCulture);
                SetSrtOffsetError(SrtOffsetErrorKind.None);
            }
            finally
            {
                _isSyncingSrtOffsetText = false;
            }
        }
    }

    partial void OnSRTOffsetTextChanged(string value)
    {
        if (_isSyncingSrtOffsetText)
        {
            return;
        }

        var trimmed = (value ?? string.Empty).Trim();

        // 入力中は文字列の検証とエラー表示のみ行い、確定前の設定値は変更しない
        if (trimmed.Length == 0 || trimmed == "-" || trimmed == "+")
        {
            SetSrtOffsetError(SrtOffsetErrorKind.None);
            return;
        }

        if (TryParseSrtOffset(trimmed, out _, out var errorKind))
        {
            SetSrtOffsetError(SrtOffsetErrorKind.None);
            return;
        }

        SetSrtOffsetError(errorKind);
    }

    public void CommitSRTOffset()
    {
        var trimmed = (SRTOffsetText ?? string.Empty).Trim();
        if (TryParseSrtOffset(trimmed, out var parsed, out _))
        {
            var normalized = parsed.ToString(CultureInfo.InvariantCulture);
            _isSyncingSrtOffsetText = true;
            try
            {
                if (SRTOffset != parsed)
                {
                    SRTOffset = parsed;
                }

                if (!string.Equals(SRTOffsetText, normalized, StringComparison.Ordinal))
                {
                    SRTOffsetText = normalized;
                }
            }
            finally
            {
                _isSyncingSrtOffsetText = false;
            }

            SetSrtOffsetError(SrtOffsetErrorKind.None);
            return;
        }

        // 不正値・空欄・符号のみで確定された場合は設定値を破壊せず編集前の確定値へ復元する
        CancelSRTOffsetEdit();
    }

    public void CancelSRTOffsetEdit()
    {
        _isSyncingSrtOffsetText = true;
        try
        {
            SRTOffsetText = SRTOffset.ToString(CultureInfo.InvariantCulture);
        }
        finally
        {
            _isSyncingSrtOffsetText = false;
        }

        SetSrtOffsetError(SrtOffsetErrorKind.None);
    }

    partial void OnSRTRemoveCommentChanged(bool value) => SMFConverter.Def.Setting.SRTRemoveComment = value;

    partial void OnXFStyleConvertChanged(bool value) => SMFConverter.Def.Setting.XFStyleConvert = value;

    partial void OnEncodeChanged(SMFEncode value) => SMFConverter.Def.Setting.Encode = value;

    private static bool TryParseSrtOffset(string text, out int value, out SrtOffsetErrorKind errorKind)
    {
        value = 0;

        if (string.IsNullOrEmpty(text))
        {
            errorKind = SrtOffsetErrorKind.Invalid;
            return false;
        }

        int start = (text[0] == '-' || text[0] == '+') ? 1 : 0;
        if (start == text.Length)
        {
            errorKind = SrtOffsetErrorKind.Invalid;
            return false;
        }

        for (int i = start; i < text.Length; i++)
        {
            if (text[i] < '0' || text[i] > '9')
            {
                errorKind = SrtOffsetErrorKind.Invalid;
                return false;
            }
        }

        if (int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
        {
            errorKind = SrtOffsetErrorKind.None;
            return true;
        }

        errorKind = SrtOffsetErrorKind.OutOfRange;
        return false;
    }

    private void OnLocalizationChanged(object sender, PropertyChangedEventArgs e)
    {
        UpdateSrtOffsetErrorText();
    }

    private void SetSrtOffsetError(SrtOffsetErrorKind kind)
    {
        _srtOffsetErrorKind = kind;
        UpdateSrtOffsetErrorText();
    }

    private void UpdateSrtOffsetErrorText()
    {
        SRTOffsetError = _srtOffsetErrorKind switch
        {
            SrtOffsetErrorKind.Invalid => LocalizationManager.Instance["QBMidicon.Resources.Convert_Error_SRTOffsetInvalid"] ?? "Enter a valid integer.",
            SrtOffsetErrorKind.OutOfRange => LocalizationManager.Instance["QBMidicon.Resources.Convert_Error_SRTOffsetOutOfRange"] ?? "Value is out of range.",
            _ => string.Empty
        };
        HasSRTOffsetError = !string.IsNullOrEmpty(SRTOffsetError);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            LocalizationManager.Instance.PropertyChanged -= OnLocalizationChanged;
        }

        base.Dispose(disposing);
    }
}
