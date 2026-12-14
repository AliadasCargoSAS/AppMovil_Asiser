using System.ComponentModel.DataAnnotations;

namespace AsiserApp.Api.Auth;

public sealed class JwtOptions
{
    public const string Seccion = "Jwt";

    [Required] public string Emisor { get; init; } = string.Empty;
    [Required] public string Audiencia { get; init; } = string.Empty;

    /// <summary>Clave de firma HMAC. Mínimo 32 caracteres; nunca en el código ni en appsettings.json.</summary>
    [Required, MinLength(32)] public string Clave { get; init; } = string.Empty;

    [Range(1, 168)] public int HorasVigencia { get; init; } = 12;
}
