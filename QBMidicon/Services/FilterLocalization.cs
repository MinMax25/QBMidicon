using libQBAvalonia.Localization;

namespace QBMidicon.Services;

public static class FilterLocalization
{
    private const string ResourcePrefix = "QBMidicon.Resources.";

    private static readonly IReadOnlyDictionary<string, string> ResourceKeyMap =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Meta events (SMFConverter.Def.InitMeta)
            ["MIDIチャンネルプリフィックス"] = "Filter_Meta_ChannelPrefix",
            ["著作権表示"] = "Filter_Meta_CopyrightNotice",
            ["キューポイント"] = "Filter_Meta_CuePoint",
            ["デバイス名"] = "Filter_Meta_DeviceName",
            ["インストゥルメント名"] = "Filter_Meta_InstrumentName",
            ["調の設定"] = "Filter_Meta_KeySignature",
            ["歌詞"] = "Filter_Meta_Lyric",
            ["マーカー"] = "Filter_Meta_Marker",
            ["テキスト"] = "Filter_Meta_MetaText",
            ["ポート指定"] = "Filter_Meta_PortPrefix",
            ["プログラム名"] = "Filter_Meta_ProgramName",
            ["シーケンス番号"] = "Filter_Meta_SequenceNumber",
            ["シーケンサ特定メタイベント"] = "Filter_Meta_SequencerSpecific",
            ["シーケンス名 (曲タイトル) /トラック名"] = "Filter_Meta_SequenceTrackName",
            ["SMPTEオフセット"] = "Filter_Meta_SmpteOffset",
            ["テンポ"] = "Filter_Meta_Tempo",
            ["拍子の設定"] = "Filter_Meta_TimeSignature",
            ["XF Style コード名"] = "Filter_Meta_XFStyleCode",
            ["XF Style ガイドトラックフラグ"] = "Filter_Meta_XFStyleGuideTrackFlag",
            ["XF Style リハーサルマーク"] = "Filter_Meta_XFStyleRehearsalMark",

            // Channel Voice events (SMFConverter.Def.InitChannelVoice)
            ["アフタータッチ"] = "Filter_ChannelVoice_AfterTouch",
            ["ノート・オフ"] = "Filter_ChannelVoice_NoteOff",
            ["ノート・オン"] = "Filter_ChannelVoice_NoteOn",
            ["ピッチベンド"] = "Filter_ChannelVoice_PitchBend",
            ["ポリフォニックキープレッシャー"] = "Filter_ChannelVoice_PolyphonicKeyPressure",
            ["プログラムチェンジ"] = "Filter_ChannelVoice_ProgramChange",

            // SysEx events (SMFConverter.Def.InitSysEx)
            ["一般"] = "Filter_SysEx_Undefined",
            ["GM システムオフ"] = "Filter_SysEx_GMSystemOff",
            ["GM システムオン"] = "Filter_SysEx_GMSystemOn",
            ["GM2 システムオン"] = "Filter_SysEx_GM2SystemOn",
            ["GS リセット"] = "Filter_SysEx_GSReset",
            ["GS リスムパート指定"] = "Filter_SysEx_GSUseForRhythmPart",
            ["XG システムオン"] = "Filter_SysEx_XGSystemOn",

            // Named Control Change events (SMFConverter.Def.InitControlChange)
            ["BankMSB"] = "Filter_CC_BankMSB",
            ["Modulation"] = "Filter_CC_Modulation",
            ["Breath"] = "Filter_CC_Breath",
            ["FootController"] = "Filter_CC_FootController",
            ["PortamentoTime"] = "Filter_CC_PortamentoTime",
            ["DataEntryMSB"] = "Filter_CC_DataEntryMSB",
            ["Volume"] = "Filter_CC_Volume",
            ["Balance"] = "Filter_CC_Balance",
            ["Pan"] = "Filter_CC_Pan",
            ["Expression"] = "Filter_CC_Expression",
            ["BankLSB"] = "Filter_CC_BankLSB",
            ["DataEntryLSB"] = "Filter_CC_DataEntryLSB",
            ["Hold1"] = "Filter_CC_Hold1",
            ["Portamento"] = "Filter_CC_Portamento",
            ["Sostenuto"] = "Filter_CC_Sostenuto",
            ["SoftPedal"] = "Filter_CC_SoftPedal",
            ["Hold2"] = "Filter_CC_Hold2",
            ["HarmonicContent"] = "Filter_CC_HarmonicContent",
            ["Release"] = "Filter_CC_Release",
            ["Attack"] = "Filter_CC_Attack",
            ["Brightness"] = "Filter_CC_Brightness",
            ["Decay"] = "Filter_CC_Decay",
            ["VibrateRate"] = "Filter_CC_VibrateRate",
            ["VibrateDepth"] = "Filter_CC_VibrateDepth",
            ["VibrateDelay"] = "Filter_CC_VibrateDelay",
            ["PortamentoControl"] = "Filter_CC_PortamentoControl",
            ["Reverb"] = "Filter_CC_Reverb",
            ["Chorus"] = "Filter_CC_Chorus",
            ["VariationEffect"] = "Filter_CC_VariationEffect",
            ["RPNInc"] = "Filter_CC_RPNInc",
            ["RPNDec"] = "Filter_CC_RPNDec",
            ["NRPN_LSB"] = "Filter_CC_NRPN_LSB",
            ["NRPN_MSB"] = "Filter_CC_NRPN_MSB",
            ["RPN_LSB"] = "Filter_CC_RPN_LSB",
            ["RPN_MSB"] = "Filter_CC_RPN_MSB",
            ["AllSoundOff"] = "Filter_CC_AllSoundOff",
            ["ResetAllControllers"] = "Filter_CC_ResetAllControllers",
            ["AllNotesOff"] = "Filter_CC_AllNotesOff",
            ["OmniOff"] = "Filter_CC_OmniOff",
            ["OmniOn"] = "Filter_CC_OmniOn",
            ["Mono"] = "Filter_CC_Mono",
            ["Poly"] = "Filter_CC_Poly",
        };

    public static IReadOnlyDictionary<string, string> AllResourceKeys => ResourceKeyMap;

    public static bool TryGetResourceKey(string internalKey, out string resourceKey)
    {
        if (string.IsNullOrEmpty(internalKey))
        {
            resourceKey = string.Empty;
            return false;
        }

        return ResourceKeyMap.TryGetValue(internalKey, out resourceKey);
    }

    public static string GetDisplayName(string internalKey)
    {
        if (string.IsNullOrEmpty(internalKey))
        {
            return string.Empty;
        }

        if (!ResourceKeyMap.TryGetValue(internalKey, out var resourceKey))
        {
            return internalKey;
        }

        var fullKey = ResourcePrefix + resourceKey;
        var localized = LocalizationManager.Instance[fullKey];
        if (string.IsNullOrEmpty(localized) || string.Equals(localized, fullKey, StringComparison.Ordinal))
        {
            return internalKey;
        }

        return localized;
    }
}
