using System.Globalization;
using AsiserApp.Api.Domain;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Shared.Servicios;
using Microsoft.EntityFrameworkCore;

namespace AsiserApp.Api.Servicios;

// Un auxiliar no puede estar en dos servicios confirmados que se crucen de horario.
// Ocupan: asignado y en curso. El borrador (planeado) no ocupa ni se bloquea: es un plan que el auxiliar aún no ve;
// el cruce se revisa al confirmarlo. Un servicio en curso ocupa hasta que se cierre, aunque pase su hora de fin.
public static class Disponibilidad
{
    private static readonly CultureInfo Cultura = new("es-CO");
    private static readonly TimeSpan HoraColombia = TimeSpan.FromHours(-5);

    public sealed record Cruce(int UsuarioId, string Nombres, int ServicioId, string Cliente, DateTimeOffset Inicio, DateTimeOffset Fin);

    public static async Task<List<Cruce>> CrucesAsync(
        AppDbContext db, IReadOnlyCollection<int> auxiliares, DateTimeOffset inicio, DateTimeOffset fin,
        int? excluirServicioId, DateTimeOffset ahora, CancellationToken ct)
    {
        if (auxiliares.Count == 0 || fin <= inicio) return [];

        var ids = auxiliares.ToList();
        var excluir = excluirServicioId ?? 0;
        // Un servicio en curso sigue ocupando después de su hora de fin; esto se calcula aquí para no mandarlo a SQL.
        var enCursoSigueOcupando = ahora > inicio;

        // JOIN explícito: MariaDB no soporta CROSS APPLY, que es lo que EF genera con SelectMany sobre la colección.
        var filas = await (
                from a in db.Set<ServicioAuxiliar>().AsNoTracking()
                join s in db.Servicios.AsNoTracking() on a.ServicioId equals s.Id
                where ids.Contains(a.UsuarioId)
                    && s.Id != excluir
                    && (s.Estado == EstadoServicio.Asignado || s.Estado == EstadoServicio.EnCurso)
                    && s.InicioProgramado < fin
                    && (s.FinProgramado > inicio || (s.Estado == EstadoServicio.EnCurso && enCursoSigueOcupando))
                select new
                {
                    a.UsuarioId,
                    a.Usuario.Nombres,
                    ServicioId = s.Id,
                    Cliente = s.Cliente.Nombre,
                    s.InicioProgramado,
                    s.FinProgramado
                })
            .ToListAsync(ct);

        return filas
            .Select(f => new Cruce(f.UsuarioId, f.Nombres, f.ServicioId, f.Cliente, f.InicioProgramado, f.FinProgramado))
            .OrderBy(c => c.Inicio)
            .ToList();
    }

    // "ocupado en el servicio #12 (Cliente), 8:00 a. m. a 12:00 p. m."
    public static string Describir(Cruce cruce) =>
        $"en el servicio #{cruce.ServicioId} ({cruce.Cliente}), {Rango(cruce.Inicio, cruce.Fin)}";

    public static string Mensaje(IReadOnlyList<Cruce> cruces)
    {
        var primero = cruces[0];
        var otros = cruces.Select(c => c.UsuarioId).Distinct().Count() - 1;
        var extra = otros switch
        {
            0 => string.Empty,
            1 => " Hay 1 auxiliar más con cruce de horario.",
            _ => $" Hay {otros} auxiliares más con cruce de horario."
        };
        return $"{primero.Nombres} ya está {Describir(primero)}.{extra} Elige otro auxiliar u otro horario.";
    }

    private static string Rango(DateTimeOffset inicio, DateTimeOffset fin)
    {
        var desde = inicio.ToOffset(HoraColombia);
        var hasta = fin.ToOffset(HoraColombia);
        var textoFin = hasta.Date == desde.Date ? hasta.ToString("h:mm tt", Cultura) : hasta.ToString("ddd d MMM, h:mm tt", Cultura);
        return $"{desde.ToString("ddd d MMM, h:mm tt", Cultura)} a {textoFin}";
    }
}
