using System.Text.Json.Serialization;
using AsiserApp.Shared.Auth;

namespace AsiserApp.Shared.Usuarios;

// Fecha de ingreso, salario y sede son obligatorios para auxiliares (experticia y recargos) y opcionales para los demás.
public record UsuarioDetalle(
    int Id, string Nombres, string Cedula, Rol Rol, bool Activo, DateOnly? FechaIngreso, decimal? Salario, int? SedeId, string? Sede,
    string? Area, string? Cargo, string? Ciudad)
{
    [JsonIgnore]
    public string RolTexto => Rol.Nombre();

    [JsonIgnore]
    public bool CedulaProvisional => AuthReglas.EsCedulaProvisional(Cedula);

    [JsonIgnore]
    public string? ExperticiaTexto => UsuarioReglas.ExperticiaDe(FechaIngreso, DateOnly.FromDateTime(DateTime.Now))?.Nombre();

    [JsonIgnore]
    public string Linea => string.Join(" · ", new[] { CedulaProvisional ? "Sin cédula" : $"C.C. {Cedula}", Cargo, Sede }.Where(t => !string.IsNullOrWhiteSpace(t)));
}

public record CrearUsuarioRequest(
    string Nombres, string Cedula, string Clave, Rol Rol, DateOnly? FechaIngreso, decimal? Salario, int? SedeId,
    string? Area = null, string? Cargo = null, string? Ciudad = null);

// Clave vacía o nula: se conserva la actual. Cédula nula: no cambia (solo el administrador puede cambiarla).
public record ActualizarUsuarioRequest(
    string Nombres, Rol Rol, bool Activo, string? Clave, DateOnly? FechaIngreso, decimal? Salario, int? SedeId,
    string? Area = null, string? Cargo = null, string? Ciudad = null, string? Cedula = null);

public record PaginaResponse<T>(IReadOnlyList<T> Items, int Total);

public enum Experticia
{
    Principiante = 1,
    Competente = 2,
    Experto = 3
}

public static class UsuarioReglas
{
    public const decimal SalarioMaximo = 100_000_000m;
    public const int TextoCortoMaxLongitud = 80;

    // Hasta 1 año: principiante; entre 1 y 2 años: competente; después de 2 años: experto.
    public static Experticia? ExperticiaDe(DateOnly? ingreso, DateOnly hoy)
    {
        if (ingreso is not { } fecha) return null;
        if (fecha.AddYears(1) >= hoy) return Experticia.Principiante;
        return fecha.AddYears(2) >= hoy ? Experticia.Competente : Experticia.Experto;
    }

    public static string Nombre(this Experticia experticia) => experticia switch
    {
        Experticia.Principiante => "Principiante",
        Experticia.Competente => "Competente",
        _ => "Experto"
    };

    // Devuelve el error del campo que falte, o null si los datos laborales están completos.
    public static string? ValidarFechaIngreso(DateOnly? fecha, DateOnly hoy)
    {
        if (fecha is null) return "Indica la fecha de ingreso.";
        return fecha > hoy ? "La fecha de ingreso no puede ser futura." : null;
    }

    public static string? ValidarSalario(decimal? salario)
    {
        if (salario is null) return "Escribe el salario.";
        return salario is <= 0 or > SalarioMaximo ? "Escribe un salario válido." : null;
    }

    public static string? ValidarSede(int? sedeId) => sedeId is null or <= 0 ? "Selecciona la sede de trabajo." : null;
}
