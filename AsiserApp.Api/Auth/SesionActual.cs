using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Shared.Auth;
using Microsoft.EntityFrameworkCore;

namespace AsiserApp.Api.Auth;

// Rol leído de la base en cada petición: un cambio de rol o una desactivación aplica de inmediato, sin esperar a que venza el token.
public sealed class SesionActual
{
    public int UsuarioId { get; set; }
    public Rol Rol { get; set; }

    // Solo con el filtro regional activo (Planeacion:FiltrarPorSede): Planeación ve los servicios de los auxiliares de esta sede.
    public int? SedeFiltro { get; set; }

    public bool Tiene(Permiso permiso) => Rol.Tiene(permiso);
}

public static class SesionFiltros
{
    public static TBuilder ConSesion<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(async (contexto, siguiente) =>
        {
            var http = contexto.HttpContext;
            if (!int.TryParse(http.User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id))
                return Results.Unauthorized();

            var db = http.RequestServices.GetRequiredService<AppDbContext>();
            var usuario = await db.Usuarios.AsNoTracking()
                .Where(u => u.Id == id && u.Activo)
                .Select(u => new { u.Rol, u.SedeId })
                .SingleOrDefaultAsync(http.RequestAborted);

            if (usuario is null)
                return Results.Unauthorized();

            var sesion = http.RequestServices.GetRequiredService<SesionActual>();
            sesion.UsuarioId = id;
            sesion.Rol = usuario.Rol;
            var filtrar = http.RequestServices.GetRequiredService<IConfiguration>().GetValue<bool>("Planeacion:FiltrarPorSede");
            sesion.SedeFiltro = filtrar && usuario.Rol == Rol.Planeacion ? usuario.SedeId : null;
            return await siguiente(contexto);
        });

    public static TBuilder Requiere<TBuilder>(this TBuilder builder, Permiso permiso) where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(async (contexto, siguiente) =>
            contexto.HttpContext.RequestServices.GetRequiredService<SesionActual>().Tiene(permiso)
                ? await siguiente(contexto)
                : Results.Problem(title: "No tienes permiso para esta acción.", statusCode: StatusCodes.Status403Forbidden));
}
