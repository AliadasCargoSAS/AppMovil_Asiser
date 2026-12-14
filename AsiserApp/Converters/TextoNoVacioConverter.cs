using System.Globalization;

namespace AsiserApp.Converters;

/// <summary>True si el valor es un texto con contenido. Útil para mostrar mensajes de error solo cuando existen.</summary>
public class TextoNoVacioConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string texto && !string.IsNullOrWhiteSpace(texto);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
