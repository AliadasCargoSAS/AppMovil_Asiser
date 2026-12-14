using AsiserApp.Api.Auth;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Recargos;
using AsiserApp.Shared.Servicios;
using Microsoft.EntityFrameworkCore;

namespace AsiserApp.Api.Recargos;

public static class RecargosEndpoints
{
    // Hora de Colombia: las fechas del periodo se cortan a medianoche local.
    private static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);
    private const int DiasMaximos = 62;

    public static RouteGroupBuilder MapRecargosEndpoints(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", Listar);
        grupo.MapGet("/reglas", ObtenerReglas);
        grupo.MapPut("/reglas", GuardarReglas).Requiere(Permiso.ConfigurarRecargos);
        return grupo;
    }

    // Cualquiera con sesión las puede ver; solo Control y el superadministrador las cambian.
    private static Task<ReglasRecargo> ObtenerReglas(AppDbContext db, ReglasRecargos reglas, CancellationToken ct) =>
        reglas.ObtenerAsync(db, ct);

    // Aplican a lo que se cierre o apruebe desde ahora; los servicios ya aprobados conservan su valor.
    private static async Task<IResult> GuardarReglas(
        ReglasRecargo request, SesionActual sesion, AppDbContext db, ReglasRecargos reglas, TimeProvider reloj, ILogger<ReglasRecargos> logger, CancellationToken ct)
    {
        if (ReglasRecargoLimites.Validar(request) is { } error)
            return Results.Problem(title: error, statusCode: StatusCodes.Status400BadRequest);

        await reglas.GuardarAsync(db, request, sesion.UsuarioId, reloj.GetUtcNow(), ct);
        logger.LogInformation("Reglas de recargo actualizadas por {UsuarioId}", sesion.UsuarioId);
        return Results.Ok(await reglas.ObtenerAsync(db, ct));
    }

    // Recargos de servicios cerrados o aprobados que iniciaron en el periodo (fechas inclusivas).
    // Planeación, Control y superadministrador ven a todos los operativos; el operativo solo lo suyo.
    private static async Task<IResult> Listar(SesionActual sesion, AppDbContext db, DateOnly desde, DateOnly hasta, CancellationToken ct)
    {
        if (hasta < desde || hasta.DayNumber - desde.DayNumber > DiasMaximos)
            return Results.Problem(title: $"El periodo debe ir de una fecha a otra posterior, máximo {DiasMaximos} días.", statusCode: StatusCodes.Status400BadRequest);

        var inicio = new DateTimeOffset(desde.ToDateTime(TimeOnly.MinValue), Colombia);
        var fin = new DateTimeOffset(hasta.AddDays(1).ToDateTime(TimeOnly.MinValue), Colombia);

        var consulta = db.Set<Domain.ServicioAuxiliar>().AsNoTracking()
            .Join(db.Servicios, a => a.ServicioId, s => s.Id, (a, s) => new { a, s })
            .Where(x => x.a.RecargoClase != null
                        && (x.s.Estado == EstadoServicio.Cerrado || x.s.Estado == EstadoServicio.Aprobado)
                        && x.s.InicioReal >= inicio && x.s.InicioReal < fin);

        if (!sesion.Tiene(Permiso.VerTodosLosServicios))
            consulta = consulta.Where(x => x.a.UsuarioId == sesion.UsuarioId);
        else if (sesion.SedeFiltro is { } sede)
            consulta = consulta.Where(x => x.a.Usuario.SedeId == sede);

        var items = await consulta
            .OrderBy(x => x.a.Usuario.Nombres).ThenByDescending(x => x.s.InicioReal)
            .Select(x => new RecargoMovimiento(
                x.s.Id, x.a.UsuarioId, x.a.Usuario.Nombres, x.a.Usuario.Sede != null ? x.a.Usuario.Sede.Nombre : null,
                x.s.Cliente.Nombre, x.s.OrdenServicio, x.s.InicioReal!.Value, x.s.Estado,
                x.a.RecargoClase!.Value, x.a.RecargoHoras ?? 0, x.a.RecargoValor))
            .ToListAsync(ct);

        return Results.Ok(items);
    }
}
