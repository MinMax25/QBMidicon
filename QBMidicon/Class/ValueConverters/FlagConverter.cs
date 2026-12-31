#nullable enable

using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;

namespace QBMidicon.Class.ValueConverters;

public sealed class FlagConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string cultureName || FlagImageProvider.Resolve(cultureName) is not string path)
        {
            return null;
        }

        try
        {
            return new Bitmap(path);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
