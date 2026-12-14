using AsiserApp.Api.Auth;
using AsiserApp.Api.Domain;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Api.Servicios;
using AsiserApp.Shared.Recargos;
using AsiserApp.Shared.Servicios;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using static AsiserApp.Api.Informes.InformesEndpoints;

namespace AsiserApp.Api.Recargos;

// Módulo de recargos completos (por ahora solo el superadministrador): cada recargo y cada taxi por persona,
// con las columnas de la plantilla "Registro Horas Extra". Toma los servicios cerrados o aprobados que iniciaron
// en el periodo (fechas inclusivas, hora de Colombia).
public static class RecargosCompletosEndpoints
{
    public static RouteGroupBuilder MapRecargosCompletosEndpoints(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", Listar);
        grupo.MapGet("/excel", Excel);
        return grupo;
    }

    private static async Task<IResult> Listar(AppDbContext db, CalculoRecargo calculo, DateOnly desde, DateOnly hasta, CancellationToken ct)
    {
        if (Periodo(desde, hasta) is not var (inicio, fin)) return PeriodoInvalido();
        return Results.Ok(await ConsultarAsync(db, calculo, inicio, fin, ct));
    }

    private static async Task<IResult> Excel(SesionActual sesion, AppDbContext db, CalculoRecargo calculo, ILogger<Program> logger, DateOnly desde, DateOnly hasta, CancellationToken ct)
    {
        if (Periodo(desde, hasta) is not var (inicio, fin)) return PeriodoInvalido();
        var filas = await ConsultarAsync(db, calculo, inicio, fin, ct);

        using var libro = new XLWorkbook();

        // Hoja 1: igual a la plantilla, más los datos que la app ya conoce (servicio, horas, valor y estado).
        var hoja = libro.Worksheets.Add("Recargos completos");
        string[] titulos =
        [
            "Fecha", "Concepto", "Número de Cédula", "Nombres Completos", "Cargo Asignado", "Regional Asignada",
            "Hora de Inicio", "Hora de Finalización", "Ciudad", "Actividad Desarrollada", "Fotos en la app", "Cliente",
            "Servicio N.º", "Orden de servicio", "Horas laboradas", "Horas extra diurnas", "Horas nocturnas",
            "Horas del recargo", "Valor hora ordinaria", "Valor hora extra diurna", "Valor", "Estado", "Inicio"
        ];
        Encabezado(hoja, titulos);
        var fila = 2;
        foreach (var r in filas)
        {
            var c = 1;
            hoja.Cell(fila, c).Value = r.Inicio.ToOffset(Colombia).Date;
            hoja.Cell(fila, c++).Style.NumberFormat.Format = "dd/mm/yyyy";
            hoja.Cell(fila, c++).Value = r.Concepto;
            hoja.Cell(fila, c++).Value = r.Cedula;
            hoja.Cell(fila, c++).Value = r.Nombres;
            hoja.Cell(fila, c++).Value = r.Cargo ?? "";
            hoja.Cell(fila, c++).Value = r.Regional ?? "";
            Hora(hoja.Cell(fila, c++), r.Inicio);
            Hora(hoja.Cell(fila, c++), r.Fin);
            hoja.Cell(fila, c++).Value = r.Ciudad;
            hoja.Cell(fila, c++).Value = r.Actividades ?? "";
            hoja.Cell(fila, c++).Value = r.Fotos;
            hoja.Cell(fila, c++).Value = r.Cliente;
            hoja.Cell(fila, c++).Value = r.ServicioId;
            hoja.Cell(fila, c++).Value = r.OrdenServicio;
            if (r.Clase is not null)
            {
                hoja.Cell(fila, c).Value = r.HorasLaboradas;
                hoja.Cell(fila, c + 1).Value = r.HorasDiurnas;
                hoja.Cell(fila, c + 2).Value = r.HorasNocturnas;
                hoja.Cell(fila, c + 3).Value = r.Horas;
                if (r.ValorHora is not null) Moneda(hoja.Cell(fila, c + 4), r.ValorHora);
                if (r.ValorHoraExtra is not null) Moneda(hoja.Cell(fila, c + 5), r.ValorHoraExtra);
            }
            c += 6;
            if (r.Valor is null) hoja.Cell(fila, c++).Value = "Sin salario";
            else Moneda(hoja.Cell(fila, c++), r.Valor);
            hoja.Cell(fila, c++).Value = r.Aprobado ? "Aprobado" : "Por aprobar";
            hoja.Cell(fila, c++).Value = r.Clase is null ? "" : r.InicioMarcado ? "Marcado por la persona" : "Inicio del servicio";
            fila++;
        }
        Terminar(hoja, titulos.Length, anchoMaximo: 50);

        // Hoja 2: totales por persona y concepto.
        var resumen = libro.Worksheets.Add("Resumen por persona");
        string[] titulosResumen =
        [
            "Número de Cédula", "Nombres Completos", "Cargo Asignado", "Regional Asignada",
            "Horas laboradas", "Horas extra diurnas", "Horas nocturnas",
            "Horas extra", "Horas extra (h)", "Nocturnos", "Dominicales", "Festivos", "Taxis / plataforma",
            "Total aprobado", "Total por aprobar"
        ];
        Encabezado(resumen, titulosResumen);
        fila = 2;
        foreach (var p in filas.GroupBy(r => r.UsuarioId).Select(g => g.ToList()).OrderBy(g => g[0].Nombres))
        {
            var c = 1;
            resumen.Cell(fila, c++).Value = p[0].Cedula;
            resumen.Cell(fila, c++).Value = p[0].Nombres;
            resumen.Cell(fila, c++).Value = p[0].Cargo ?? "";
            resumen.Cell(fila, c++).Value = p[0].Regional ?? "";
            resumen.Cell(fila, c++).Value = p.Sum(r => r.HorasLaboradas);
            resumen.Cell(fila, c++).Value = p.Sum(r => r.HorasDiurnas);
            resumen.Cell(fila, c++).Value = p.Sum(r => r.HorasNocturnas);
            resumen.Cell(fila, c++).Value = p.Count(r => r.Clase == ClaseRecargo.HoraExtra);
            resumen.Cell(fila, c++).Value = p.Where(r => r.Clase == ClaseRecargo.HoraExtra).Sum(r => r.Horas);
            resumen.Cell(fila, c++).Value = p.Count(r => r.Clase == ClaseRecargo.Nocturno);
            resumen.Cell(fila, c++).Value = p.Count(r => r.Clase == ClaseRecargo.Dominical);
            resumen.Cell(fila, c++).Value = p.Count(r => r.Clase == ClaseRecargo.Festivo);
            Moneda(resumen.Cell(fila, c++), p.Where(r => r.Medio is not null).Sum(r => r.Valor ?? 0));
            Moneda(resumen.Cell(fila, c++), p.Where(r => r.Aprobado).Sum(r => r.Valor ?? 0));
            Moneda(resumen.Cell(fila, c++), p.Where(r => !r.Aprobado).Sum(r => r.Valor ?? 0));
            fila++;
        }
        if (fila > 2)
        {
            resumen.Cell(fila, 2).Value = "Total";
            foreach (var col in new[] { 5, 6, 7 })
            {
                var letra = XLHelper.GetColumnLetterFromNumber(col);
                resumen.Cell(fila, col).FormulaA1 = $"SUM({letra}2:{letra}{fila - 1})";
            }
            foreach (var col in new[] { 13, 14, 15 })
            {
                var letra = XLHelper.GetColumnLetterFromNumber(col);
                resumen.Cell(fila, col).FormulaA1 = $"SUM({letra}2:{letra}{fila - 1})";
                resumen.Cell(fila, col).Style.NumberFormat.Format = FormatoMoneda;
            }
            resumen.Row(fila).Style.Font.Bold = true;
        }
        Terminar(resumen, titulosResumen.Length);

        logger.LogInformation("Recargos completos {Desde}–{Hasta} descargados por {UsuarioId}", desde, hasta, sesion.UsuarioId);
        return Archivo(libro, $"Recargos_completos_{desde:yyyy-MM-dd}_a_{hasta:yyyy-MM-dd}.xlsx");
    }

    // Recargos de cada persona (desde su propio inicio) y taxis registrados en los mismos servicios.
    private static async Task<List<RecargoCompleto>> ConsultarAsync(AppDbContext db, CalculoRecargo calculo, DateTimeOffset inicio, DateTimeOffset fin, CancellationToken ct)
    {
        var recargos = await db.Set<ServicioAuxiliar>().AsNoTracking()
            .Join(db.Servicios, a => a.ServicioId, s => s.Id, (a, s) => new { a, s })
            .Where(x => x.a.RecargoClase != null
                        && (x.s.Estado == EstadoServicio.Cerrado || x.s.Estado == EstadoServicio.Aprobado)
                        && x.s.InicioReal >= inicio && x.s.InicioReal < fin)
            .Select(x => new
            {
                x.s.Id, x.s.OrdenServicio, Cliente = x.s.Cliente.Nombre, Ciudad = x.s.Ciudad.Nombre,
                x.a.UsuarioId, x.a.Usuario.Cedula, x.a.Usuario.Nombres, x.a.Usuario.Cargo, x.a.Usuario.Salario,
                Regional = x.a.Usuario.Sede != null ? x.a.Usuario.Sede.Nombre : null,
                Clase = x.a.RecargoClase!.Value, Horas = x.a.RecargoHoras ?? 0, Valor = x.a.RecargoValor,
                InicioServicio = x.s.InicioReal!.Value, InicioPropio = x.a.InicioReal, x.s.FinReal,
                x.s.Estado, x.s.Actividades, Fotos = x.s.Fotos.Count
            })
            .ToListAsync(ct);

        var transportes = await db.ServicioTransportes.AsNoTracking()
            .Join(db.Servicios, t => t.ServicioId, s => s.Id, (t, s) => new { t, s })
            .Where(x => (x.s.Estado == EstadoServicio.Cerrado || x.s.Estado == EstadoServicio.Aprobado)
                        && x.s.InicioReal >= inicio && x.s.InicioReal < fin)
            .Select(x => new
            {
                x.s.Id, x.s.OrdenServicio, Cliente = x.s.Cliente.Nombre, Ciudad = x.s.Ciudad.Nombre,
                x.t.UsuarioId, x.t.Usuario.Cedula, x.t.Usuario.Nombres, x.t.Usuario.Cargo,
                Regional = x.t.Usuario.Sede != null ? x.t.Usuario.Sede.Nombre : null,
                x.t.Medio, x.t.Valor, x.t.Fecha, x.s.Estado, x.s.Actividades, Fotos = x.s.Fotos.Count
            })
            .ToListAsync(ct);

        return recargos
            .Select(r =>
            {
                var desde = r.InicioPropio is { } p && p > r.InicioServicio ? p : r.InicioServicio;
                var horas = r.FinReal is { } f ? calculo.Desglosar(desde, f) : new DesgloseHoras(0, 0, 0);
                var valorHora = calculo.ValorHora(r.Salario);
                return new RecargoCompleto(
                    r.Id, r.OrdenServicio, r.Cliente, r.Ciudad, r.UsuarioId, r.Cedula, r.Nombres, r.Cargo, r.Regional,
                    r.Clase, null, desde, r.FinReal,
                    r.Horas, r.Valor, r.Estado, r.Actividades, r.Fotos, r.InicioPropio is not null,
                    horas.Laboradas, horas.ExtraDiurnas, horas.Nocturnas, valorHora?.Ordinaria, valorHora?.ExtraDiurna);
            })
            .Concat(transportes.Select(t => new RecargoCompleto(
                t.Id, t.OrdenServicio, t.Cliente, t.Ciudad, t.UsuarioId, t.Cedula, t.Nombres, t.Cargo, t.Regional,
                null, t.Medio, t.Fecha, null, 0, t.Valor, t.Estado, t.Actividades, t.Fotos, false)))
            .OrderByDescending(r => r.Inicio).ThenBy(r => r.Nombres)
            .ToList();
    }

    private static void Hora(IXLCell celda, DateTimeOffset? fecha)
    {
        if (fecha is not { } f) return;
        celda.Value = f.ToOffset(Colombia).DateTime;
        celda.Style.NumberFormat.Format = "dd/mm h:mm AM/PM";
    }
}
