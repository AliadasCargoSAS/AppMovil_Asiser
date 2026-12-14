using AsiserApp.Shared.Servicios;

namespace AsiserApp.Shared.Recargos;

// Una fila del módulo de recargos completos: un recargo o un taxi de una persona en un servicio.
// Sigue las columnas de la plantilla "Registro Horas Extra": fecha, concepto, cédula, nombre, cargo, regional,
// hora de inicio y fin, ciudad, actividades, fotos y cliente.
// Clase: el recargo (null si la fila es un taxi). Medio: el transporte (null si la fila es un recargo).
// InicioMarcado: la persona marcó su propio inicio; si es false se tomó el inicio del servicio.
// HorasLaboradas / HorasDiurnas / HorasNocturnas: horas de la persona en el servicio (diurnas = en horario de hora extra).
// ValorHora / ValorHoraExtra: salario ÷ horas al mes, y ese valor más el porcentaje de hora extra.
public record RecargoCompleto(
    int ServicioId,
    string OrdenServicio,
    string Cliente,
    string Ciudad,
    int UsuarioId,
    string Cedula,
    string Nombres,
    string? Cargo,
    string? Regional,
    ClaseRecargo? Clase,
    MedioTransporte? Medio,
    DateTimeOffset Inicio,
    DateTimeOffset? Fin,
    decimal Horas,
    decimal? Valor,
    EstadoServicio Estado,
    string? Actividades,
    int Fotos,
    bool InicioMarcado,
    decimal HorasLaboradas = 0,
    decimal HorasDiurnas = 0,
    decimal HorasNocturnas = 0,
    decimal? ValorHora = null,
    decimal? ValorHoraExtra = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string Concepto => Clase?.Nombre() ?? $"Transporte · {Medio?.Nombre()}";

    [System.Text.Json.Serialization.JsonIgnore]
    public bool Aprobado => Estado == EstadoServicio.Aprobado;
}
