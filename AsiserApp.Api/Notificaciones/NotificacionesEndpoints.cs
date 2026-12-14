using AsiserApp.Api.Auth;
using AsiserApp.Api.Domain;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using Microsoft.EntityFrameworkCore;

namespace AsiserApp.Api.Notificaciones;

// Avisos dentro de la app. Se guardan junto con el cambio que los origina, en el mismo SaveChanges.
public static class Avisos
{
    public static void Para(AppDbContext db, IEnumerable<int> usuarios, int servicioId, string titulo, string mensaje, DateTimeOffset fecha)
    {
        foreach (var usuario in usuarios.Distinct())
            db.Notificaciones.Add(new Notificacion
            {
                UsuarioId = usuario,
                ServicioId = servicioId,
                Titulo = titulo,
                Mensaje = mensaje.Length > 500 ? mensaje[..500] : mensaje,
                Fecha = fecha
            });
    }

    // Quienes gestionan servicios (Planeación, Control y superadministrador) activos, menos quien hizo el cambio.
    public static async Task ParaGestoresAsync(AppDbContext db, int excepto, int servicioId, string titulo, string mensaje, DateTimeOffset fecha, CancellationToken ct)
    {
        var gestores = await db.Usuarios
            .Where(u => u.Activo && (u.Rol == Rol.Superadministrador || u.Rol == Rol.Control || u.Rol == Rol.Planeacion) && u.Id != excepto)
            .Select(u => u.Id)
            .ToListAsync(ct);
        Para(db, gestores, servicioId, titulo, mensaje, fecha);
    }
}

public static class NotificacionesEndpoints
{
    private const int Maximo = 50;

    public static RouteGroupBuilder MapNotificacionesEndpoints(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", Listar);
        grupo.MapGet("/pendientes", Pendientes);
        grupo.MapPost("/{id:int}/leida", MarcarLeida);
        grupo.MapPost("/leidas", MarcarTodas);
        return grupo;
    }

    private static Task<List<NotificacionItem>> Listar(SesionActual sesion, AppDbContext db, CancellationToken ct) =>
        db.Notificaciones.AsNoTracking()
            .Where(n => n.UsuarioId == sesion.UsuarioId)
            .OrderByDescending(n => n.Fecha).ThenByDescending(n => n.Id)
            .Take(Maximo)
            .Select(n => new NotificacionItem(n.Id, n.Titulo, n.Mensaje, n.ServicioId, n.Fecha, n.Leida))
            .ToListAsync(ct);

    private static Task<int> Pendientes(SesionActual sesion, AppDbContext db, CancellationToken ct) =>
        db.Notificaciones.CountAsync(n => n.UsuarioId == sesion.UsuarioId && !n.Leida, ct);

    private static async Task<IResult> MarcarLeida(int id, SesionActual sesion, AppDbContext db, CancellationToken ct)
    {
        var cambiadas = await db.Notificaciones
            .Where(n => n.Id == id && n.UsuarioId == sesion.UsuarioId)
            .ExecuteUpdateAsync(n => n.SetProperty(x => x.Leida, true), ct);
        return cambiadas == 0
            ? Results.Problem(title: "No encontramos este aviso.", statusCode: StatusCodes.Status404NotFound)
            : Results.NoContent();
    }

    private static async Task<IResult> MarcarTodas(SesionActual sesion, AppDbContext db, CancellationToken ct)
    {
        await db.Notificaciones
            .Where(n => n.UsuarioId == sesion.UsuarioId && !n.Leida)
            .ExecuteUpdateAsync(n => n.SetProperty(x => x.Leida, true), ct);
        return Results.NoContent();
    }
}
