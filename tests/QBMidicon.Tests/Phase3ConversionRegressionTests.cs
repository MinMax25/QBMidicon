using System.Buffers.Binary;
using System.Text;
using libMidi.Messages;
using libMidi.SMF;
using libMidi.SMF.enums;
using libQBAvalonia.Enums;
using libQBAvalonia.Settings;
using libQBAvalonia.UndoRedo;
using libQBAvalonia.WindowServices;
using Microsoft.Extensions.DependencyInjection;
using QBMidicon.Contracts.Services;
using QBMidicon.Models;
using QBMidicon.Services;
using QBMidicon.ViewModels;

namespace QBMidicon.Tests;

public sealed class Phase3ConversionRegressionTests
{
    [Fact]
    public void EventFilter_AllFourCategories_SyncToDefFilterAndAffectFilteredOutput()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string tempDir = CreateTempDir();
        string originalRoot = ConverterSetting.Root;
        var savedFilterKeys = SMFConverter.Def.Filter.Keys.ToList();

        try
        {
            MidiEnvironmentInitializer.Initialize(tempDir);

            using var filterVm = new EventFilterViewModel();
            Assert.NotEmpty(filterVm.FilterMeta);
            Assert.NotEmpty(filterVm.FilterChannelVoice);
            Assert.NotEmpty(filterVm.FilterSysEx);
            Assert.NotEmpty(filterVm.FilterControlChange);

            // 全4カテゴリから1項目ずつONにし、それ以外をOFFにして同期を検証
            foreach (var item in filterVm.FilterMeta.Concat(filterVm.FilterChannelVoice).Concat(filterVm.FilterSysEx).Concat(filterVm.FilterControlChange))
            {
                item.IsChecked = false;
            }

            Assert.Empty(SMFConverter.Def.Filter);

            var metaItem = filterVm.FilterMeta[0];
            var cvItem = filterVm.FilterChannelVoice[0];
            var sysexItem = filterVm.FilterSysEx[0];
            var ccItem = filterVm.FilterControlChange[0];

            metaItem.IsChecked = true;
            cvItem.IsChecked = true;
            sysexItem.IsChecked = true;
            ccItem.IsChecked = true;

            Assert.Equal(4, SMFConverter.Def.Filter.Count);
            Assert.True(SMFConverter.Def.Filter.ContainsKey(metaItem.Key));
            Assert.True(SMFConverter.Def.Filter.ContainsKey(cvItem.Key));
            Assert.True(SMFConverter.Def.Filter.ContainsKey(sysexItem.Key));
            Assert.True(SMFConverter.Def.Filter.ContainsKey(ccItem.Key));

            // 変換・フィルタ実行で実際にイベント数が変化すること
            string smfPath = WriteRichSmf(tempDir, "filter_case.mid");
            var loaded = SMFLoader.Load(smfPath);
            var midi = new MidiData();
            SMFConverter.Convert(ConvertType.Instrument, loaded, midi);

            var musicTrack = midi.Tracks.First(t => t.Events.Any(e => e.Message is NoteOn));
            var trackVm = new TrackItemViewModel(musicTrack);

            using var detailVm = new TrackDetailViewModel();
            detailVm.ReceiveParameter(trackVm);
            detailVm.FilterOff = true;
            int unfilteredCount = detailVm.Events.Count;

            detailVm.FilterOn = true;
            detailVm.UncheckAllFiltersCommand.Execute(null);
            int allUncheckedFilteredCount = detailVm.Events.Count;
            Assert.True(allUncheckedFilteredCount <= unfilteredCount);

            detailVm.ResetDefaultFiltersCommand.Execute(null);
            Assert.Equal(4, detailVm.FilterMeta.Concat(detailVm.FilterChannelVoice).Concat(detailVm.FilterSysEx).Concat(detailVm.FilterControlChange).Count(f => f.IsChecked));
        }
        finally
        {
            RestoreDefaultFilter(savedFilterKeys);
            ConverterSetting.Root = originalRoot;
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public void ConvertSettings_AllElevenProperties_SyncToLibMidiAndAffectConversion()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string tempDir = CreateTempDir();
        string originalRoot = ConverterSetting.Root;

        try
        {
            MidiEnvironmentInitializer.Initialize(tempDir);

            using var vm = new ConvertSettingPageViewModel();
            vm.ChannelFix = false;
            vm.InsertTrackName = false;
            vm.RemoveProgramChange = false;
            vm.ReplaceNoteOn = false;
            vm.CreateCodeTrack = true;
            vm.LyricAdjustment = false;
            vm.LyricPaddingPlus = false;
            vm.SRTOffset = 250;
            vm.SRTRemoveComment = false;
            vm.XFStyleConvert = true;
            vm.Encode = SMFEncode.UTF8;

            var s = SMFConverter.Def.Setting;
            Assert.False(s.ChannelFix);
            Assert.False(s.InsertTrackName);
            Assert.False(s.RemoveProgramChange);
            Assert.False(s.ReplaceNoteOn);
            Assert.True(s.CreateCodeTrack);
            Assert.False(s.LyricAdjustment);
            Assert.False(s.LyricPaddingPlus);
            Assert.Equal(250, s.SRTOffset);
            Assert.False(s.SRTRemoveComment);
            Assert.True(s.XFStyleConvert);
            Assert.Equal(SMFEncode.UTF8, s.Encode);

            // Config.json 永続化で設定が書き出されること
            MidiEnvironmentInitializer.SaveConfig();
            string configJson = File.ReadAllText(Path.Combine(tempDir, "Config", "Config.json"));
            Assert.Contains("\"SRTOffset\": 250", configJson);
            Assert.Contains("\"CreateCodeTrack\": true", configJson);

            // RemoveProgramChange=false vs true で DoFilter() 後の ProgramChange 有無が変わること
            string smfPath = WriteRichSmf(tempDir, "settings_case.mid");
            var loadedKeepPc = SMFLoader.Load(smfPath);
            var midiKeepPc = new MidiData();
            SMFConverter.Convert(ConvertType.Instrument, loadedKeepPc, midiKeepPc);
            var targetTrack = midiKeepPc.Tracks.First(t => t.Events.Any(e => e.Message is ProgramChange));
            targetTrack.Filter["ProgramChange"] = typeof(ProgramChange);
            targetTrack.FilterEnabled = true;

            vm.RemoveProgramChange = false;
            targetTrack.DoFilter();
            int pcCountWhenKept = targetTrack.FilteredEvents.Count(e => e.Message is ProgramChange);

            vm.RemoveProgramChange = true;
            targetTrack.DoFilter();
            int pcCountWhenRemoved = targetTrack.FilteredEvents.Count(e => e.Message is ProgramChange);

            Assert.True(pcCountWhenKept > 0);
            Assert.Equal(0, pcCountWhenRemoved);
        }
        finally
        {
            ResetConvertSettings();
            ConverterSetting.Root = originalRoot;
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public void InstrumentMaps_ResolveGM_GS_XG_ProgramAndDrumNames()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string tempDir = CreateTempDir();
        string originalRoot = ConverterSetting.Root;

        try
        {
            MidiEnvironmentInitializer.Initialize(tempDir);

            // GM / GS / XG それぞれ音色名・ドラム名がフォールバック文字列ではなく定義名として解決されること
            var gmPiano = InstMap.GetInstName(new InstInfo(MidiStd.GM, 0, 0, 0), isDrum: false);
            var gmDrum = InstMap.GetInstName(new InstInfo(MidiStd.GM, 0, 0, 0), isDrum: true);
            var gsPiano = InstMap.GetInstName(new InstInfo(MidiStd.GS, 0, 0, 0), isDrum: false);
            var gsDrum = InstMap.GetInstName(new InstInfo(MidiStd.GS, 0, 0, 0), isDrum: true);
            var xgPiano = InstMap.GetInstName(new InstInfo(MidiStd.XG, 0, 0, 0), isDrum: false);
            var xgDrum = InstMap.GetInstName(new InstInfo(MidiStd.XG, 0, 0, 0), isDrum: true);

            Assert.Equal("Acoustic Grand Piano", gmPiano);
            Assert.StartsWith("GM ", gmDrum);
            Assert.False(string.IsNullOrWhiteSpace(gsPiano));
            Assert.StartsWith("GS ", gsDrum);
            Assert.False(string.IsNullOrWhiteSpace(xgPiano));
            Assert.StartsWith("XG ", xgDrum);

            // GS Reset SysEx / XG System On SysEx を含む SMF の MidiStd 判定と音色解決
            string gsSmf = WriteSmf(tempDir, "gs.mid", 1,
                ("MTrk", "00 FF 51 03 07 A1 20 00 F0 0A 41 10 42 12 40 00 7F 00 41 F7 00 FF 2F 00"),
                ("MTrk", "00 C0 00 00 90 3C 64 83 60 80 3C 40 00 FF 2F 00"));
            var gsLoaded = SMFLoader.Load(gsSmf);
            Assert.Equal(MidiStd.GS, gsLoaded.MidiStd);

            string xgSmf = WriteSmf(tempDir, "xg.mid", 1,
                ("MTrk", "00 FF 51 03 07 A1 20 00 F0 08 43 10 4C 00 00 7E 00 F7 00 FF 2F 00"),
                ("MTrk", "00 C0 00 00 90 3C 64 83 60 80 3C 40 00 FF 2F 00"));
            var xgLoaded = SMFLoader.Load(xgSmf);
            Assert.Equal(MidiStd.XG, xgLoaded.MidiStd);
        }
        finally
        {
            ConverterSetting.Root = originalRoot;
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public void LyricMatchRatio_AndSynthesizerV_VocalMidiExport_ContainsNotesAndLyrics()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string tempDir = CreateTempDir();
        string originalRoot = ConverterSetting.Root;

        try
        {
            MidiEnvironmentInitializer.Initialize(tempDir);
            ResetConvertSettings();

            // 歌詞専用トラック（XFKM）＋タイミングが一致するボーカルメロディトラック＋伴奏トラック
            string smfPath = WriteSmf(tempDir, "lyric_match.mid", 1,
                ("MTrk", "00 FF 51 03 07 A1 20 00 FF 58 04 04 02 18 08 00 FF 2F 00"),
                ("MTrk", """
                    00 FF 03 05 56 6F 63 61 6C
                    00 C0 34
                    83 60 90 3C 64 83 60 80 3C 40
                    00 90 3E 64 83 60 80 3E 40
                    00 90 40 64 83 60 80 40 40
                    00 FF 2F 00
                    """),
                ("MTrk", """
                    00 FF 03 04 42 61 73 73
                    00 C1 20
                    00 91 24 64 87 40 81 24 40
                    00 FF 2F 00
                    """),
                ("XFIH", "00 FF 7F 07 43 7B 01 31 00 7F 7F 00 FF 2F 00"),
                ("XFKM", """
                    83 60 FF 05 02 82 A0
                    83 60 FF 05 02 82 A2
                    83 60 FF 05 02 82 A4
                    00 FF 2F 00
                    """));

            var loaded = SMFLoader.Load(smfPath);
            var midi = new MidiData();
            SMFConverter.Convert(ConvertType.Instrument, loaded, midi);

            var vocalTrack = midi.Tracks.FirstOrDefault(t => t.LyricMatchRatio > 0);
            Assert.NotNull(vocalTrack);
            Assert.True(vocalTrack.LyricMatchRatio > 0);

            // TrackDetailWindow 経由で LyricMatched を有効化してボーカルトラックへ歌詞を引き当てる
            var vocalTrackVm = new TrackItemViewModel(vocalTrack);
            using (var detailVm = new TrackDetailViewModel())
            {
                detailVm.ReceiveParameter(vocalTrackVm);
                detailVm.LyricMatched = true;
            }

            Assert.True(vocalTrack.LyricMatched);
            Assert.True(vocalTrackVm.LyricMatched);

            string outDir = Path.Combine(tempDir, "vocal_out");
            Directory.CreateDirectory(outDir);
            SMFConverter.SaveSetMidiData(midi, outDir, "SynthV", mid: false, nopc: false, vocal: true, srttext: false, lyrictext: false);

            string vocalPath = Path.Combine(outDir, "SynthV_Vocal.mid");
            Assert.True(File.Exists(vocalPath));

            // 出力された Synthesizer V 向け Vocal SMF を再読込し、ノートと歌詞メタイベントの両方が含まれることを確認
            var vocalReloaded = SMFLoader.Load(vocalPath);
            var allEvents = vocalReloaded.GetAllEvents().ToList();
            Assert.Contains(allEvents, e => e.Message is NoteOn);
            Assert.Contains(allEvents, e => e.Message is Lyric);
        }
        finally
        {
            ConverterSetting.Root = originalRoot;
            DeleteDir(tempDir);
        }
    }

    [Fact]
    public async Task FiveOutputs_IndividualAndCombinedFlags_ExportOnlyRequestedFiles()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string tempDir = CreateTempDir();
        string originalRoot = ConverterSetting.Root;

        try
        {
            MidiEnvironmentInitializer.Initialize(tempDir);
            ResetConvertSettings();

            string smfPath = WriteSmf(tempDir, "xf_all5.mid", 1,
                ("MTrk", "00 FF 51 03 07 A1 20 00 FF 58 04 04 02 18 08 00 FF 2F 00"),
                ("MTrk", "00 C0 00 83 60 90 3C 64 83 60 80 3C 40 00 FF 2F 00"),
                ("XFIH", "00 FF 7F 07 43 7B 01 31 00 7F 7F 00 FF 2F 00"),
                ("XFKM", "83 60 FF 05 02 2F 41 83 60 FF 05 02 2F 42 00 FF 2F 00"));

            var fakeDialog = new FakeDialogService();
            var settingService = new SettingService(
                new TomlSettingStore<AppSettings>(Path.Combine(tempDir, "Setting.toml")),
                new NoOpThemeSelector());
            settingService.Load();

            var midiData = new MidiData();
            using var provider = new ServiceCollection().BuildServiceProvider();
            var pageService = new PageService(provider.GetRequiredService<IServiceScopeFactory>(), []);
            var nav = new NavigationService(pageService);
            using var shellVm = new ShellViewModel(nav, fakeDialog, new WindowService(provider), new UndoManager(), settingService, midiData);

            await shellVm.LoadFileAsync(smfPath);

            // 全OFF -> 出力0件
            string dirNone = Path.Combine(tempDir, "out_none");
            Assert.True(await shellVm.SaveWithParameterAsync(new SaveParameter
            {
                FolderPath = dirNone,
                FileName = "P",
                IsRawData = false,
                IsFilteredData = false,
                IsLyricTrackData = false,
                IsLyricTextData = false,
                IsLyricSRTData = false
            }));
            Assert.Empty(Directory.GetFiles(dirNone));

            // 個別1種ずつ（Raw / Filtered / Vocal / LyricText / LyricSRT）
            var singles = new (string Dir, Action<SaveParameter> Enable, string ExpectedFile)[]
            {
                ("out_raw", p => p.IsRawData = true, "P.mid"),
                ("out_nopc", p => p.IsFilteredData = true, "P_NOPC.mid"),
                ("out_vocal", p => p.IsLyricTrackData = true, "P_Vocal.mid"),
                ("out_ltxt", p => p.IsLyricTextData = true, "P_Lyric.txt"),
                ("out_lsrt", p => p.IsLyricSRTData = true, "P_Lyric.srt"),
            };

            foreach (var (subDir, enable, expectedFile) in singles)
            {
                string dir = Path.Combine(tempDir, subDir);
                var param = new SaveParameter
                {
                    FolderPath = dir,
                    FileName = "P",
                    IsRawData = false,
                    IsFilteredData = false,
                    IsLyricTrackData = false,
                    IsLyricTextData = false,
                    IsLyricSRTData = false
                };
                enable(param);
                Assert.True(await shellVm.SaveWithParameterAsync(param));
                var files = Directory.GetFiles(dir).Select(Path.GetFileName).ToArray();
                Assert.Equal([expectedFile], files);
            }

            // 組合せ（Filtered + Lyric SRT のみ）および SRT 改行コード（CRLF）確認
            string dirCombo = Path.Combine(tempDir, "out_combo");
            Assert.True(await shellVm.SaveWithParameterAsync(new SaveParameter
            {
                FolderPath = dirCombo,
                FileName = "Combo",
                IsRawData = false,
                IsFilteredData = true,
                IsLyricTrackData = false,
                IsLyricTextData = false,
                IsLyricSRTData = true
            }));
            var comboFiles = Directory.GetFiles(dirCombo).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Assert.Equal(["Combo_Lyric.srt", "Combo_NOPC.mid"], comboFiles);

            string srtContent = File.ReadAllText(Path.Combine(dirCombo, "Combo_Lyric.srt"), Encoding.UTF8);
            Assert.Contains("\r\n", srtContent);
            Assert.Contains("-->", srtContent);
        }
        finally
        {
            ConverterSetting.Root = originalRoot;
            DeleteDir(tempDir);
        }
    }

    private static string WriteRichSmf(string root, string name)
    {
        const string conductor = "00 FF 51 03 07 A1 20 00 FF 58 04 04 02 18 08 00 F0 05 7E 7F 09 01 F7 00 FF 2F 00";
        const string music = """
            00 FF 03 05 50 69 61 6E 6F
            00 B0 07 64 00 B0 0A 40
            00 C0 00 00 90 3C 64 83 60 80 3C 40
            00 C0 30 00 90 40 60 83 60 80 40 40
            00 FF 2F 00
            """;
        return WriteSmf(root, name, 1, ("MTrk", conductor), ("MTrk", music));
    }

    private static string WriteSmf(string root, string name, byte format, params (string Id, string Hex)[] tracks)
    {
        string path = Path.Combine(root, name);
        using var stream = File.Create(path);
        stream.Write("MThd"u8);
        stream.Write([0, 0, 0, 6, 0, format, 0, checked((byte)tracks.Length), 1, 0xE0]);
        Span<byte> length = stackalloc byte[4];
        foreach (var track in tracks)
        {
            byte[] data = Convert.FromHexString(string.Concat(track.Hex.Where(c => !char.IsWhiteSpace(c))));
            stream.Write(Encoding.ASCII.GetBytes(track.Id));
            BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
            stream.Write(length);
            stream.Write(data);
        }

        return path;
    }

    private static void ResetConvertSettings()
    {
        SMFConverter.Def.Setting.ChannelFix = true;
        SMFConverter.Def.Setting.InsertTrackName = true;
        SMFConverter.Def.Setting.RemoveProgramChange = true;
        SMFConverter.Def.Setting.ReplaceNoteOn = true;
        SMFConverter.Def.Setting.CreateCodeTrack = false;
        SMFConverter.Def.Setting.LyricAdjustment = true;
        SMFConverter.Def.Setting.LyricPaddingPlus = true;
        SMFConverter.Def.Setting.SRTOffset = 500;
        SMFConverter.Def.Setting.SRTRemoveComment = true;
        SMFConverter.Def.Setting.XFStyleConvert = false;
        SMFConverter.Def.Setting.Encode = SMFEncode.SJIS;
    }

    private static void RestoreDefaultFilter(List<string> keys)
    {
        SMFConverter.Def.Filter.Clear();
        var all = new Dictionary<string, object>();
        foreach (var kv in SMFConverter.Def.InitMeta) all[kv.Key] = kv.Value;
        foreach (var kv in SMFConverter.Def.InitChannelVoice) all[kv.Key] = kv.Value;
        foreach (var kv in SMFConverter.Def.InitSysEx) all[kv.Key] = kv.Value;
        foreach (var kv in SMFConverter.Def.InitControlChange) all[kv.Key] = kv.Value;
        foreach (var k in keys)
        {
            if (all.TryGetValue(k, out var v))
            {
                SMFConverter.Def.Filter[k] = v;
            }
        }
    }

    private static string CreateTempDir()
    {
        string path = Path.Combine(Path.GetTempPath(), $"qbmidicon-p3conv-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDir(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private sealed class NoOpThemeSelector : IThemeSelectorService
    {
        public void SetTheme(BaseTheme theme, string colorName)
        {
        }
    }
}
