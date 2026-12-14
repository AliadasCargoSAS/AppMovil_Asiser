using System.Globalization;

namespace AsiserApp.Converters;

// Colapsa la columna de una opción que el rol no tiene, para que las demás ocupen su lugar.
public class VisibleAColumnaConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? GridLength.Star : new GridLength(0);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
