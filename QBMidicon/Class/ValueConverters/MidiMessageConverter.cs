using System.Globalization;
using Avalonia.Data.Converters;
using libMidi.Messages;
using libMidi.SMF;
using libQBAvalonia.Localization;

namespace QBMidicon.Class.ValueConverters;

public sealed class MidiMessageConverter : IValueConverter, IMultiValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not MidiEvent midiEvent)
        {
            return string.Empty;
        }

        // 調号は libMidi の表示名が日本語固定のため、UIリソースで組み立てる
        if (midiEvent.Message is KeySignature keySignature)
        {
            return FormatKeySignature(keySignature);
        }

        return $"{midiEvent.Message}" +
            (
                midiEvent.Message is ProgramChange && midiEvent.InstrumentInfo != null
                    ? $" ({InstMap.GetInstName(midiEvent.InstrumentInfo, midiEvent.Parent?.Parent?.IsDrum(midiEvent) ?? false)})"
                    : string.Empty
            );
    }

    private static string FormatKeySignature(KeySignature keySignature)
    {
        var resourceKey = $"QBMidicon.Resources.Key_{keySignature.Key}";
        var name = LocalizationManager.Instance[resourceKey];

        // 未定義の値やリソースがない場合は libMidi の表示をそのまま使う
        if (string.IsNullOrEmpty(name) || string.Equals(name, resourceKey, StringComparison.Ordinal) || !Enum.IsDefined(keySignature.Key))
        {
            return keySignature.ToString();
        }

        return $"{nameof(KeySignature)} {name}";
    }

    // 2番目以降の値は言語切替を通知するためのもので、表示には使わない
    public object Convert(IList<object> values, Type targetType, object parameter, CultureInfo culture)
    {
        return Convert(values.Count > 0 ? values[0] : null, targetType, parameter, culture);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
