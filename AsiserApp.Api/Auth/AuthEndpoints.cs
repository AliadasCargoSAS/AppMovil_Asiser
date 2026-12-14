using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AsiserApp.Api.Domain;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Shared.Auth;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AsiserApp.Api.Auth;

public static class AuthEndpoints
{
    public const string PoliticaLimite = "auth";

    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder grupo)
    {
        grupo.MapPost("/registro", Registrar).RequireRateLimiting(PoliticaLimite);
        grupo.MapPost("/login", IniciarSesion).RequireRateLimiting(PoliticaLimite);
        grupo.MapGet("/yo", ObtenerUsuarioActual).RequireAuthorization();
        return grupo;
    }

    private static async Task<IResult> Registrar(
        RegistroRequest request,
        IValidator<RegistroRequest> validador,
        AppDbContext db,
        IPasswordHasher<Usuario> hasher,
        TokenService tokens,
        TimeProvider reloj,
        ILogger<Program> logger,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var cedula = request.Cedula.Trim();
        if (await db.Usuarios.AnyAsync(u => u.Cedula == cedula, ct))
            return Results.Problem(
                title: "Esta cédula ya está registrada.",
                detail: "Inicia sesión con tu cédula y clave.",
                statusCode: StatusCodes.Status409Conflict);

        var usuario = new Usuario
        {
            Nombres = request.Nombres.Trim(),
            Cedula = cedula,
            // El primer usuario administra la app; los demás entran como auxiliares y un administrador les cambia el rol.
            Rol = await db.Usuarios.AnyAsync(ct) ? Rol.Operativo : Rol.Superadministrador,
            CreadoUtc = reloj.GetUtcNow().UtcDateTime,
            UltimoIngresoUtc = reloj.GetUtcNow().UtcDateTime
        };
        usuario.ClaveHash = hasher.HashPassword(usuario, request.Clave);

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Usuario {UsuarioId} registrado", usuario.Id);
        return Results.Created($"/api/v1/auth/yo", CrearRespuesta(usuario, tokens));
    }

    private static async Task<IResult> IniciarSesion(
        LoginRequest request,
        IValidator<LoginRequest> validador,
        AppDbContext db,
        IPasswordHasher<Usuario> hasher,
        TokenService tokens,
        TimeProvider reloj,
        ILogger<Program> logger,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var cedula = request.Cedula.Trim();
        var usuario = await db.Usuarios.SingleOrDefaultAsync(u => u.Cedula == cedula, ct);

        // Mismo mensaje si no existe la cédula o la clave es incorrecta, para no revelar qué cédulas existen.
        var resultado = usuario is null
            ? PasswordVerificationResult.Failed
            : hasher.VerifyHashedPassword(usuario, usuario.ClaveHash, request.Clave);

        if (usuario is null || resultado == PasswordVerificationResult.Failed)
            return Results.Problem(
                title: "Cédula o clave incorrecta.",
                statusCode: StatusCodes.Status401Unauthorized);

        if (!usuario.Activo)
            return Results.Problem(
                title: "Tu usuario está inactivo.",
                detail: "Comunícate con el administrador.",
                statusCode: StatusCodes.Status403Forbidden);

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
            usuario.ClaveHash = hasher.HashPassword(usuario, request.Clave);

        usuario.UltimoIngresoUtc = reloj.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Usuario {UsuarioId} inició sesión", usuario.Id);
        return Results.Ok(CrearRespuesta(usuario, tokens));
    }

    private static async Task<IResult> ObtenerUsuarioActual(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        if (!int.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
            return Results.Unauthorized();

        var usuario = await db.Usuarios.AsNoTracking()
            .Where(u => u.Id == id && u.Activo)
            .Select(u => new UsuarioResponse(u.Id, u.Nombres, u.Cedula, u.Rol))
            .SingleOrDefaultAsync(ct);

        return usuario is null ? Results.NotFound() : Results.Ok(usuario);
    }

    private static AuthResponse CrearRespuesta(Usuario usuario, TokenService tokens)
    {
        var (token, expira) = tokens.Crear(usuario);
        return new AuthResponse(token, expira, new UsuarioResponse(usuario.Id, usuario.Nombres, usuario.Cedula, usuario.Rol));
    }
}
