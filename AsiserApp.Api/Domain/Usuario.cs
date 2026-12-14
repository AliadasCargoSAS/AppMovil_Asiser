using AsiserApp.Shared.Auth;

namespace AsiserApp.Api.Domain;

public class Usuario
{
    public int Id { get; set; }
    public string Nombres { get; set; } = string.Empty;
    public string Cedula { get; set; } = string.Empty;
    public string ClaveHash { get; set; } = string.Empty;
    public Rol Rol { get; set; } = Rol.Operativo;
    public bool Activo { get; set; } = true;
    public DateTime CreadoUtc { get; set; }
    public DateTime? UltimoIngresoUtc { get; set; }

    // Datos laborales del auxiliar.
    public DateOnly? FechaIngreso { get; set; }
    public decimal? Salario { get; set; }
    public int? SedeId { get; set; }
    public ItemCatalogo? Sede { get; set; }
    public string? Area { get; set; }
    public string? Cargo { get; set; }
    public string? Ciudad { get; set; }
}
