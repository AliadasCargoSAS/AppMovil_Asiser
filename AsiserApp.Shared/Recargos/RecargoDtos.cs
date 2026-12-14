using AsiserApp.Shared.Servicios;

namespace AsiserApp.Shared.Recargos;

// Un recargo de un auxiliar en un servicio cerrado. Solo suman los aprobados; los cerrados quedan como por aprobar.
// Valor null: hora extra registrada mientras no hay tarifa definida.
public record RecargoMovimiento(
    int ServicioId,
    int UsuarioId,
    string Auxiliar,
    string? Sede,
    string Cliente,
    string OrdenServicio,
    DateTimeOffset Fecha,
    EstadoServicio Estado,
    ClaseRecargo Clase,
    decimal Horas,
    decimal? Valor)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Aprobado => Estado == EstadoServicio.Aprobado;
}

// Los recargos se agrupan por quincena: del 1 al 15 y del 16 al último día del mes.
public readonly record struct Quincena(DateOnly Desde, DateOnly Hasta)
{
    private static readonly System.Globalization.CultureInfo Colombia = new("es-CO");

    public static Quincena De(DateOnly fecha) => fecha.Day <= 15
        ? new(new(fecha.Year, fecha.Month, 1), new(fecha.Year, fecha.Month, 15))
        : new(new(fecha.Year, fecha.Month, 16), new(fecha.Year, fecha.Month, DateTime.DaysInMonth(fecha.Year, fecha.Month)));

    public Quincena Anterior() => De(Desde.AddDays(-1));
    public Quincena Siguiente() => De(Hasta.AddDays(1));

    // "1 – 15 de noviembre de 2026"
    public string Texto => $"{Desde.Day} – {Hasta.Day} de {Desde.ToString("MMMM 'de' yyyy", Colombia)}";
}

// Reglas de recargo vigentes. Las edita Control desde la app; aplican a los servicios que se cierren o aprueben desde ese momento.
// Horas en hora de Colombia. Un rango cuyo fin es menor que el inicio cruza la medianoche (ej. 23:00 a 04:00).
public record ReglasRecargo(
    TimeOnly InicioExtraManana,
    TimeOnly FinExtraManana,
    TimeOnly InicioExtraTarde,
    TimeOnly FinExtraTarde,
    TimeOnly InicioNocturno,
    TimeOnly FinNocturno,
    decimal ValorNocturno,
    decimal ValorDominical,
    decimal ValorFestivo,
    decimal HorasMes,
    decimal PorcentajeHoraExtra,
    string? ActualizadoPor = null,
    DateTimeOffset? ActualizadoEn = null);

public static class ReglasRecargoLimites
{
    public const decimal ValorMaximo = 10_000_000m;
    public const decimal HorasMesMaximo = 400m;
    public const decimal PorcentajeMaximo = 300m;

    // Devuelve el primer error, o null si las reglas son válidas.
    public static string? Validar(ReglasRecargo r)
    {
        if (r.ValorNocturno is <= 0 or > ValorMaximo) return "Escribe un valor válido para el nocturno.";
        if (r.ValorDominical is <= 0 or > ValorMaximo) return "Escribe un valor válido para el dominical.";
        if (r.ValorFestivo is <= 0 or > ValorMaximo) return "Escribe un valor válido para el festivo.";
        if (r.HorasMes is <= 0 or > HorasMesMaximo) return $"Las horas al mes deben estar entre 1 y {HorasMesMaximo:0}.";
        if (r.PorcentajeHoraExtra is <= 0 or > PorcentajeMaximo) return $"El porcentaje de hora extra debe estar entre 1 y {PorcentajeMaximo:0}.";
        if (r.InicioNocturno == r.FinNocturno) return "El horario nocturno debe tener inicio y fin distintos.";
        if (r.InicioExtraManana == r.FinExtraManana || r.InicioExtraTarde == r.FinExtraTarde) return "Cada horario de horas extra debe tener inicio y fin distintos.";
        return null;
    }
}
