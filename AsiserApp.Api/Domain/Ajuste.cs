namespace AsiserApp.Api.Domain;

// Ajustes de la operación que se cambian desde la app (por ejemplo las reglas de recargo), guardados como JSON por clave.
public class Ajuste
{
    public string Clave { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public int? ActualizadoPorId { get; set; }
    public DateTimeOffset ActualizadoEn { get; set; }
}
