using System.Globalization;
using AsiserApp.Shared.Servicios;

namespace AsiserApp.Web.Services;

// Todo se muestra en hora de Colombia (UTC-5, sin horario de verano), sin importar la zona del computador.
public static class Formato
{
    private static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);
    private static readonly CultureInfo Es = new("es-CO");

    public static DateTimeOffset EnColombia(this DateTimeOffset fecha) => fecha.ToOffset(Colombia);
    public static DateTimeOffset AhoraColombia => DateTimeOffset.UtcNow.ToOffset(Colombia);

    public static string Fecha(DateTimeOffset f) => f.EnColombia().ToString("ddd d MMM yyyy", Es);
    public static string Hora(DateTimeOffset f) => f.EnColombia().ToString("h:mm tt", Es);
    public static string FechaHora(DateTimeOffset f) => f.EnColombia().ToString("ddd d MMM, h:mm tt", Es);
    public static string FechaHora(DateTimeOffset? f) => f is { } v ? FechaHora(v) : "—";

    public static string Horario(DateTimeOffset inicio, DateTimeOffset fin) =>
        inicio.EnColombia().Date == fin.EnColombia().Date
            ? $"{FechaHora(inicio)} a {Hora(fin)}"
            : $"{FechaHora(inicio)} a {FechaHora(fin)}";

    public static string Moneda(decimal? valor) => valor is { } v ? v.ToString("C0", Es) : "—";

    // Clase CSS del estado: el color va siempre acompañado del nombre del estado.
    public static string ClaseEstado(EstadoServicio estado) => estado switch
    {
        EstadoServicio.Planeado => "estado-planeado",
        EstadoServicio.Asignado => "estado-asignado",
        EstadoServicio.EnCurso => "estado-curso",
        EstadoServicio.Cerrado => "estado-por-aprobar",
        EstadoServicio.Aprobado => "estado-aprobado",
        EstadoServicio.Fallido => "estado-fallido",
        _ => "estado-cancelado"
    };
}
