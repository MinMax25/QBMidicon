using CommunityToolkit.Mvvm.ComponentModel;
using libMidi.Messages;
using libMidi.SMF.interfaces;
using QBMidicon.Class.Enums;

namespace QBMidicon.ViewModels;

public partial class TrackItemViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _filterEnabled;

    [ObservableProperty]
    private bool _lyricMatched;

    [ObservableProperty]
    private byte? _minPitch;

    [ObservableProperty]
    private byte? _maxPitch;

    [ObservableProperty]
    private OctaveTranspose _transpose = OctaveTranspose.Zero;

    public static IReadOnlyList<OctaveTranspose> TransposeChoices { get; } = Enum.GetValues<OctaveTranspose>();

    public ITrack Track { get; }

    public int TrackNumber => Track.TrackNumber;

    public string TrackName => Track.ToString();

    public byte Channel => Track.Channel;

    public bool IsDrum => Track.IsDrum;

    public bool CanTranspose => !Track.IsDrum && (MinPitch != null || MaxPitch != null) && TrackName != "#Code Track#";

    public double LyricMatchRatio => Track.LyricMatchRatio;

    public int EventCount => Track.Events.Count();

    public TrackItemViewModel(ITrack track)
    {
        Track = track;
        FilterEnabled = track.FilterEnabled;
        LyricMatched = track.LyricMatched;
        // libMidi の ITrack.Transpose はオクターブ単位（-1/0/+1）で保持するため、12 除算せず直接復元する
        Transpose = Enum.IsDefined(typeof(OctaveTranspose), track.Transpose)
            ? (OctaveTranspose)track.Transpose
            : OctaveTranspose.Zero;

        CalculatePitchRange();
    }

    partial void OnLyricMatchedChanged(bool value)
    {
        Track.LyricMatched = value;
    }

    partial void OnFilterEnabledChanged(bool value)
    {
        Track.FilterEnabled = value;
    }

    partial void OnTransposeChanged(OctaveTranspose value)
    {
        Track.Transpose = (int)value;
    }

    private void CalculatePitchRange()
    {
        var notes = Track.Events
            .Where(x => x.Message is NoteOn)
            .Select(x => ((NoteOn)x.Message).Pitch)
            .ToList();

        if (notes.Count == 0)
        {
            MinPitch = null;
            MaxPitch = null;
            return;
        }

        MinPitch = notes.Min();
        MaxPitch = notes.Max();
    }
}
