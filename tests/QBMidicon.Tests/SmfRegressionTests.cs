using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using libMidi.Messages;
using libMidi.SMF;
using libMidi.SMF.enums;
using QBMidicon.Services;

namespace QBMidicon.Tests;

public sealed class SmfRegressionTests
{
    private sealed record BaselineManifest(
        string CapturedFrom,
        string LibMidiVersion,
        Dictionary<string, BaselineCase> Cases);

    private sealed record BaselineCase(
        string Format,
        int NumberOfTracks,
        int Division,
        string MidiStd,
        string ConvertType,
        string Lyric,
        string SRT,
        BaselineTrack[] ConvertedTracks,
        BaselineFile[] OutputFiles);

    private sealed record BaselineTrack(
        int TrackNumber,
        string Name,
        byte Channel,
        bool IsDrum,
        int EventCount,
        double LyricMatchRatio,
        bool LyricMatched,
        int Transpose);

    private sealed record BaselineFile(
        string FileName,
        int Size,
        string Sha256);

    [Fact]
    public void AllSevenBaselineCases_MatchWpfV201OutputsByteForByte()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        string baselinePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "BaselineV201.json");
        Assert.True(File.Exists(baselinePath), $"Baseline fixture not found: {baselinePath}");

        var manifest = JsonSerializer.Deserialize<BaselineManifest>(File.ReadAllText(baselinePath));
        Assert.NotNull(manifest);
        Assert.Equal(7, manifest.Cases.Count);

        string workRoot = Path.Combine(Path.GetTempPath(), $"qbmidicon-smf-reg-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workRoot);
        string originalRoot = ConverterSetting.Root;

        try
        {
            MidiEnvironmentInitializer.Initialize(workRoot);

            var actualCases = new Dictionary<string, BaselineCase>
            {
                ["Case1_Format1_MultiProgram"] = RunCase(
                    workRoot, "case1", CreateFormat1MultiProgram(workRoot), "Case1", SMFEncode.SJIS, 500, true),
                ["Case2_Format0_SingleTrack"] = RunCase(
                    workRoot, "case2", CreateFormat0SingleTrack(workRoot), "Case2", SMFEncode.SJIS, 500, true),
                ["Case3_LyricVocal_SJIS"] = RunCase(
                    workRoot, "case3_sjis", CreateLyricVocal(workRoot, "case3_s.mid"), "Case3SJIS", SMFEncode.SJIS, 500, true),
                ["Case3_LyricVocal_UTF8"] = RunCase(
                    workRoot, "case3_utf8", CreateLyricVocal(workRoot, "case3_u.mid"), "Case3UTF8", SMFEncode.UTF8, 500, true),
                ["Case4_XFKaraoke_RemoveComment"] = RunCase(
                    workRoot, "case4_clean", CreateXFKaraoke(workRoot, "case4_c.mid"), "Case4Clean", SMFEncode.SJIS, 500, true),
                ["Case4_XFKaraoke_KeepComment"] = RunCase(
                    workRoot, "case4_comments", CreateXFKaraoke(workRoot, "case4_k.mid"), "Case4Comments", SMFEncode.SJIS, 0, false),
                ["Case5_Transpose_Plus1"] = RunCase(
                    workRoot, "case5_transpose", CreateFormat1MultiProgram(workRoot, "case5_in.mid"), "Case5", SMFEncode.SJIS, 500, true,
                    beforeSave: midi =>
                    {
                        var melodic = midi.Tracks.FirstOrDefault(t => !t.IsDrum && t.Events.Any(e => e.Message is NoteOn));
                        if (melodic != null)
                        {
                            melodic.Transpose = 1;
                        }
                    }),
            };

            foreach (var (caseName, expected) in manifest.Cases)
            {
                Assert.True(actualCases.TryGetValue(caseName, out var actual), $"Missing actual case: {caseName}");
                Assert.Equal(expected.Format, actual.Format);
                Assert.Equal(expected.NumberOfTracks, actual.NumberOfTracks);
                Assert.Equal(expected.Division, actual.Division);
                Assert.Equal(expected.MidiStd, actual.MidiStd);
                Assert.Equal(expected.ConvertType, actual.ConvertType);
                Assert.Equal(expected.Lyric, actual.Lyric);
                Assert.Equal(expected.SRT, actual.SRT);

                Assert.Equal(expected.ConvertedTracks.Length, actual.ConvertedTracks.Length);
                for (int i = 0; i < expected.ConvertedTracks.Length; i++)
                {
                    Assert.Equal(expected.ConvertedTracks[i], actual.ConvertedTracks[i]);
                }

                Assert.Equal(expected.OutputFiles.Length, actual.OutputFiles.Length);
                for (int i = 0; i < expected.OutputFiles.Length; i++)
                {
                    Assert.Equal(expected.OutputFiles[i], actual.OutputFiles[i]);
                }
            }
        }
        finally
        {
            ConverterSetting.Root = originalRoot;
            if (Directory.Exists(workRoot))
            {
                Directory.Delete(workRoot, recursive: true);
            }
        }
    }

    private static BaselineCase RunCase(
        string workRoot,
        string caseId,
        string inputMidPath,
        string prefix,
        SMFEncode encode,
        int srtOffset,
        bool srtRemoveComment,
        Action<MidiData>? beforeSave = null)
    {
        SMFConverter.Def.Setting.ChannelFix = true;
        SMFConverter.Def.Setting.InsertTrackName = true;
        SMFConverter.Def.Setting.RemoveProgramChange = true;
        SMFConverter.Def.Setting.ReplaceNoteOn = true;
        SMFConverter.Def.Setting.CreateCodeTrack = false;
        SMFConverter.Def.Setting.LyricAdjustment = true;
        SMFConverter.Def.Setting.LyricPaddingPlus = true;
        SMFConverter.Def.Setting.SRTOffset = srtOffset;
        SMFConverter.Def.Setting.SRTRemoveComment = srtRemoveComment;
        SMFConverter.Def.Setting.XFStyleConvert = false;
        SMFConverter.Def.Setting.Encode = encode;

        var loaded = SMFLoader.Load(inputMidPath);
        var convType = loaded.IsMultiTimber ? ConvertType.MultiTimber : ConvertType.Instrument;
        var midiData = new MidiData();
        SMFConverter.Convert(convType, loaded, midiData);

        beforeSave?.Invoke(midiData);

        string outDir = Path.Combine(workRoot, "out", caseId);
        Directory.CreateDirectory(outDir);

        SMFConverter.SaveSetMidiData(
            midiData,
            outDir,
            prefix,
            mid: true,
            nopc: true,
            vocal: true,
            srttext: true,
            lyrictext: true);

        var outputFiles = Directory.GetFiles(outDir)
            .OrderBy(p => Path.GetFileName(p), StringComparer.Ordinal)
            .Select(p =>
            {
                byte[] bytes = File.ReadAllBytes(p);
                return new BaselineFile(
                    Path.GetFileName(p),
                    bytes.Length,
                    Convert.ToHexStringLower(SHA256.HashData(bytes)));
            })
            .ToArray();

        string srt = midiData.Origin?.Tracks.FirstOrDefault(x => x is XFKaraokeMessage) is XFKaraokeMessage km
            ? km.GetSRT(srtOffset, srtRemoveComment)
            : string.Empty;

        return new BaselineCase(
            Format: midiData.Origin?.Format.ToString() ?? string.Empty,
            NumberOfTracks: midiData.Origin?.NumberOfTrack ?? 0,
            Division: midiData.Division,
            MidiStd: midiData.Origin?.MidiStd.ToString() ?? string.Empty,
            ConvertType: convType.ToString(),
            Lyric: midiData.LyricTrack?.Lyric ?? string.Empty,
            SRT: srt,
            ConvertedTracks: midiData.Tracks.Select(t => new BaselineTrack(
                t.TrackNumber,
                t.ToString() ?? string.Empty,
                t.Channel,
                t.IsDrum,
                t.Events.Count(),
                Math.Round(t.LyricMatchRatio, 4),
                t.LyricMatched,
                t.Transpose)).ToArray(),
            OutputFiles: outputFiles);
    }

    private static byte[] Hex(string text)
    {
        return Convert.FromHexString(string.Concat(text.Where(c => !char.IsWhiteSpace(c))));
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
            byte[] data = Hex(track.Hex);
            stream.Write(Encoding.ASCII.GetBytes(track.Id));
            BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
            stream.Write(length);
            stream.Write(data);
        }

        return path;
    }

    private static string CreateFormat1MultiProgram(string root, string name = "case1.mid")
    {
        const string conductor = "00 FF 51 03 07 A1 20 00 FF 58 04 04 02 18 08 00 FF 59 02 00 00 00 F0 05 7E 7F 09 01 F7 00 FF 2F 00";
        const string multiProg = """
            00 FF 03 05 4D 75 6C 74 69
            00 B0 07 64 00 B0 0A 40
            00 C0 00 00 90 3C 64 83 60 80 3C 40
            00 C0 30 00 90 40 60 83 60 80 40 40
            00 FF 2F 00
            """;
        const string drum = """
            00 FF 03 05 44 72 75 6D 73
            00 C9 00 00 99 24 64 83 60 89 24 40
            00 FF 2F 00
            """;
        return WriteSmf(root, name, 1, ("MTrk", conductor), ("MTrk", multiProg), ("MTrk", drum));
    }

    private static string CreateFormat0SingleTrack(string root)
    {
        const string track = """
            00 FF 51 03 07 A1 20 00 FF 58 04 04 02 18 08
            00 FF 03 04 54 75 6E 65
            00 C0 05 00 90 3C 64 83 60 80 3C 40
            00 C1 20 00 91 30 50 83 60 81 30 40
            00 FF 2F 00
            """;
        return WriteSmf(root, "case2.mid", 0, ("MTrk", track));
    }

    private static string CreateLyricVocal(string root, string name)
    {
        const string conductor = "00 FF 51 03 07 A1 20 00 FF 58 04 04 02 18 08 00 FF 2F 00";
        const string vocal = """
            00 FF 03 05 56 6F 63 61 6C
            00 C0 34
            00 FF 05 02 82 A0 00 90 3C 64 83 60 80 3C 40
            00 FF 05 02 82 A2 00 90 3E 64 83 60 80 3E 40
            00 FF 05 02 82 A4 00 90 40 64 83 60 80 40 40
            00 FF 05 02 82 A6 00 90 41 64 83 60 80 41 40
            00 FF 2F 00
            """;
        return WriteSmf(root, name, 1, ("MTrk", conductor), ("MTrk", vocal));
    }

    private static string CreateXFKaraoke(string root, string name)
    {
        const string conductor = "00 FF 51 03 07 A1 20 00 FF 58 04 04 02 18 08 00 FF 2F 00";
        const string xfih = "00 FF 7F 07 43 7B 01 31 00 7F 7F 00 FF 2F 00";
        const string xfkm = """
            83 60 FF 05 05 3C 41 5B 78 5D
            83 60 FF 05 04 42 5E 43 3E
            83 60 FF 05 02 2F 44
            83 60 FF 05 02 2F 45 00 FF 2F 00
            """;
        return WriteSmf(root, name, 1, ("MTrk", conductor), ("XFIH", xfih), ("XFKM", xfkm));
    }
}
