using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using Avalonia.Data.Converters;
using QBMidicon.Class.Enums;

namespace QBMidicon.Class.ValueConverters;

public sealed class OctaveTransposeDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not OctaveTranspose transpose)
        {
            return string.Empty;
        }

        return transpose.GetType()
            .GetMember(transpose.ToString())
            .FirstOrDefault()
            ?.GetCustomAttribute<DisplayAttribute>()?.Name ?? transpose.ToString();
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
