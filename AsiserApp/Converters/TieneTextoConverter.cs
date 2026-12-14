using System.Globalization;

namespace AsiserApp.Converters;

// Oculta un mensaje opcional, como un error, mientras no tenga texto.
public class TieneTextoConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        !string.IsNullOrEmpty(value as string);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
