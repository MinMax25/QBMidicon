using libQBAvalonia.Enums;
using Tomlyn.Serialization;

namespace QBMidicon.Models;

public sealed class AppSettings
{
    [TomlConverter(typeof(EnumTomlConverter<BaseTheme>))]
    public BaseTheme BaseTheme { get; set; } = BaseTheme.Dark;

    public string ThemeColor { get; set; } = "Steel";

    public string Language { get; set; } = "en-US";

    public string LastOpenedFilePath { get; set; } = string.Empty;

    public string LastSaveFolderPath { get; set; } = string.Empty;
}

internal sealed class EnumTomlConverter<TEnum> : TomlConverter<TEnum>
    where TEnum : struct, Enum
{
    public override TEnum Read(TomlReader reader)
    {
        var raw = reader.GetString();
        if (string.IsNullOrEmpty(raw) || !Enum.TryParse<TEnum>(raw, ignoreCase: false, out var value) || !Enum.IsDefined(value))
        {
            throw new FormatException($"Invalid {typeof(TEnum).Name} value: '{raw}'.");
        }

        return value;
    }

    public override void Write(TomlWriter writer, TEnum value)
    {
        writer.WriteStringValue(value.ToString());
    }
}
