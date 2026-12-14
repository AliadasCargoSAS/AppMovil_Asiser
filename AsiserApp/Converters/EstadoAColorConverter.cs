using System.Globalization;
using AsiserApp.Shared.Servicios;

namespace AsiserApp.Converters;

// Color de cada etapa del servicio. Un solo lugar para que franjas, puntos, etiquetas y calendario coincidan.
public static class ColoresEstado
{
    public static Color Fuerte(EstadoServicio estado) => Recurso(estado, string.Empty);
    public static Color Suave(EstadoServicio estado) => Recurso(estado, "Suave");
    public static Color Texto(EstadoServicio estado) => Recurso(estado, "Texto");

    private static Color Recurso(EstadoServicio estado, string variante) =>
        (Color)Application.Current!.Resources[$"Estado{estado}{variante}"];
}

// Parámetro opcional: "Suave" para el fondo claro o "Texto" para el texto oscuro; sin parámetro, el color fuerte.
public class EstadoAColorConverter : IValueConverter
{
    public static Color Color(EstadoServicio estado) => ColoresEstado.Fuerte(estado);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not EstadoServicio estado ? null : (parameter as string) switch
        {
            "Suave" => ColoresEstado.Suave(estado),
            "Texto" => ColoresEstado.Texto(estado),
            _ => ColoresEstado.Fuerte(estado)
        };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
