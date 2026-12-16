using System.Text.Json;
using AsiserApp.Shared.Auth;
using Microsoft.JSInterop;

namespace AsiserApp.Web.Services;

// Sesión del navegador: el token JWT y el usuario, guardados en localStorage.
// El token vence a las 12 horas (Jwt:HorasVigencia); al vencer o si la API responde 401 se cierra la sesión.
public sealed class Sesion(IJSRuntime js)
{
    private const string Clave = "asiser.sesion";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string? Token { get; private set; }
    public DateTime ExpiraUtc { get; private set; }
    public UsuarioResponse? Usuario { get; private set; }

    public bool Activa => Token is not null && Usuario is not null && ExpiraUtc > DateTime.UtcNow;
    public Rol Rol => Usuario?.Rol ?? 0;
    public bool Puede(Permiso permiso) => Activa && Rol.Tiene(permiso);

    public event Action? Cambio;

    public async Task CargarAsync()
    {
        try
        {
            var texto = await js.InvokeAsync<string?>("localStorage.getItem", Clave);
            if (texto is null) return;
            var guardada = JsonSerializer.Deserialize<AuthResponse>(texto, Json);
            if (guardada is null || guardada.ExpiraUtc.ToUniversalTime() <= DateTime.UtcNow)
            {
                await js.InvokeVoidAsync("localStorage.removeItem", Clave);
                return;
            }
            Aplicar(guardada);
        }
        catch (Exception ex) when (ex is JSException or JsonException)
        {
            // Almacenamiento bloqueado o dato dañado: se pide iniciar sesión de nuevo.
        }
    }

    public async Task IniciarAsync(AuthResponse auth)
    {
        Aplicar(auth);
        try { await js.InvokeVoidAsync("localStorage.setItem", Clave, JsonSerializer.Serialize(auth, Json)); }
        catch (JSException) { /* Sin almacenamiento la sesión dura hasta recargar la página. */ }
        Cambio?.Invoke();
    }

    public async Task CerrarAsync()
    {
        Token = null;
        Usuario = null;
        try { await js.InvokeVoidAsync("localStorage.removeItem", Clave); }
        catch (JSException) { }
        Cambio?.Invoke();
    }

    private void Aplicar(AuthResponse auth)
    {
        Token = auth.Token;
        ExpiraUtc = auth.ExpiraUtc.ToUniversalTime();
        Usuario = auth.Usuario;
    }
}
