using System.Globalization;
using Avalonia.Data.Converters;
using libMidi;
using libMidi.SMF.interfaces;

namespace QBMidicon.Class.ValueConverters;

public sealed class BreakedTimeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not IMidiEvent midiEvent)
        {
            return string.Empty;
        }

        return midiEvent.BreakedTime().ToString();
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
