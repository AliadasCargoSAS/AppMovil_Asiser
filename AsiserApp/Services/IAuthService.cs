using AsiserApp.Shared.Auth;

namespace AsiserApp.Services;

public interface IAuthService
{
    Task<Resultado<UsuarioResponse>> IniciarSesionAsync(string cedula, string clave, CancellationToken ct = default);
    Task<Resultado<UsuarioResponse>> RegistrarAsync(string nombres, string cedula, string clave, CancellationToken ct = default);

    /// <summary>Devuelve el usuario guardado si su sesión sigue vigente; si no, null.</summary>
    Task<UsuarioResponse?> ObtenerSesionAsync();

    /// <summary>Trae del servidor el rol vigente; sin conexión devuelve la sesión guardada y si el usuario ya no es válido, null.</summary>
    Task<UsuarioResponse?> ActualizarSesionAsync(CancellationToken ct = default);

    Task CerrarSesionAsync();
}
