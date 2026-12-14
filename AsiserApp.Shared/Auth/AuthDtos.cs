namespace AsiserApp.Shared.Auth;

public sealed record LoginRequest(string Cedula, string Clave);

public sealed record RegistroRequest(string Nombres, string Cedula, string Clave);

public sealed record AuthResponse(
    string Token,
    DateTime ExpiraUtc,
    UsuarioResponse Usuario);

public sealed record UsuarioResponse(int Id, string Nombres, string Cedula, Rol Rol);
