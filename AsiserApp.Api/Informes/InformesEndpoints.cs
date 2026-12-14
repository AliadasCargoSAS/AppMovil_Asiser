using AsiserApp.Api.Auth;
using AsiserApp.Api.Domain;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Shared.Servicios;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

namespace AsiserApp.Api.Informes;

// Informes en Excel para Control: servicios del periodo y recargos para la liquidación de nómina.
// Fechas en hora de Colombia; el periodo es inclusivo (del día desde hasta el día hasta).
public static class InformesEndpoints
{
    internal static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);
    private const int DiasMaximos = 366;
    private const string TipoExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    internal const string FormatoMoneda = "\"$\"#,##0";
    private const string FormatoFecha = "dd/mm/yyyy hh:mm AM/PM";

    public static RouteGroupBuilder MapInformesEndpoints(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/servicios", Servicios);
        grupo.MapGet("/recargos", Recargos);
        return grupo;
    }

    private static async Task<IResult> Servicios(SesionActual sesion, AppDbContext db, ILogger<Program> logger, DateOnly desde, DateOnly hasta, CancellationToken ct)
    {
        if (Periodo(desde, hasta) is not var (inicio, fin)) return PeriodoInvalido();

        var servicios = await db.Servicios.AsNoTracking().AsSplitQuery()
            .Where(s => s.InicioProgramado >= inicio && s.InicioProgramado < fin)
            .Include(s => s.Cliente).Include(s => s.Ciudad).Include(s => s.TipoDocumento).Include(s => s.CreadoPor)
            .Include(s => s.Auxiliares).ThenInclude(a => a.Usuario).ThenInclude(u => u.Sede)
            .Include(s => s.Transportes)
            .Include(s => s.Fotos)
            .OrderBy(s => s.InicioProgramado)
            .ToListAsync(ct);

        using var libro = new XLWorkbook();
        var hoja = libro.Worksheets.Add("Servicios");
        string[] titulos =
        [
            "N.º", "Estado", "Cliente", "Ciudad", "Tipo de documento", "Orden de servicio",
            "Inicio programado", "Fin programado", "Inicio real", "Fin real", "Horas reales",
            "Auxiliares requeridos", "Auxiliares", "Inicio de cada auxiliar", "Sedes", "Registrado por",
            "Recargo", "Horas recargo", "Valor recargo (cada uno)", "Taxis / plataforma", "Fotos", "Actividades", "Comentarios"
        ];
        Encabezado(hoja, titulos);

        var fila = 2;
        foreach (var s in servicios)
        {
            var auxiliares = s.Auxiliares.OrderBy(a => a.Usuario.Nombres).ToList();
            var c = 1;
            hoja.Cell(fila, c++).Value = s.Id;
            hoja.Cell(fila, c++).Value = s.Estado.Nombre();
            hoja.Cell(fila, c++).Value = s.Cliente.Nombre;
            hoja.Cell(fila, c++).Value = s.Ciudad.Nombre;
            hoja.Cell(fila, c++).Value = s.TipoDocumento.Nombre;
            hoja.Cell(fila, c++).Value = s.OrdenServicio;
            Fecha(hoja.Cell(fila, c++), s.InicioProgramado);
            Fecha(hoja.Cell(fila, c++), s.FinProgramado);
            Fecha(hoja.Cell(fila, c++), s.InicioReal);
            Fecha(hoja.Cell(fila, c++), s.FinReal);
            if (s.InicioReal is { } ir && s.FinReal is { } fr)
                hoja.Cell(fila, c).Value = Math.Round((fr - ir).TotalHours, 2);
            c++;
            hoja.Cell(fila, c++).Value = s.AuxiliaresRequeridos;
            hoja.Cell(fila, c++).Value = string.Join(", ", auxiliares.Select(a => a.Usuario.Nombres));
            hoja.Cell(fila, c++).Value = string.Join("; ", auxiliares.Select(a =>
                $"{a.Usuario.Nombres}: {(a.InicioReal is { } ia ? ia.ToOffset(Colombia).ToString("dd/MM h:mm tt", System.Globalization.CultureInfo.GetCultureInfo("es-CO")) : "sin iniciar")}"));
            hoja.Cell(fila, c++).Value = string.Join(", ", auxiliares.Select(a => a.Usuario.Sede?.Nombre).Where(n => n != null).Distinct());
            hoja.Cell(fila, c++).Value = s.CreadoPor.Nombres;
            hoja.Cell(fila, c++).Value = s.RecargoClase?.Nombre() ?? (s.GeneraRecargo == true ? "Sin recargo aplicable" : "");
            if (s.RecargoHoras is { } horas) hoja.Cell(fila, c).Value = horas;
            c++;
            Moneda(hoja.Cell(fila, c++), s.RecargoValor);
            Moneda(hoja.Cell(fila, c++), s.Transportes.Count == 0 ? null : s.Transportes.Sum(t => t.Valor));
            hoja.Cell(fila, c++).Value = s.Fotos.Count;
            hoja.Cell(fila, c++).Value = s.Actividades ?? "";
            hoja.Cell(fila, c++).Value = s.Comentarios ?? "";
            fila++;
        }

        Terminar(hoja, titulos.Length, anchoMaximo: 50);
        logger.LogInformation("Informe de servicios {Desde}–{Hasta} descargado por {UsuarioId}", desde, hasta, sesion.UsuarioId);
        return Archivo(libro, $"Servicios_{desde:yyyy-MM-dd}_a_{hasta:yyyy-MM-dd}.xlsx");
    }

    // Para nómina: el total a pagar suma solo lo aprobado; lo que está por aprobar va en otra columna para revisarlo antes.
    private static async Task<IResult> Recargos(SesionActual sesion, AppDbContext db, ILogger<Program> logger, DateOnly desde, DateOnly hasta, CancellationToken ct)
    {
        if (Periodo(desde, hasta) is not var (inicio, fin)) return PeriodoInvalido();

        var movimientos = await db.Set<ServicioAuxiliar>().AsNoTracking()
            .Join(db.Servicios, a => a.ServicioId, s => s.Id, (a, s) => new { a, s })
            .Where(x => x.a.RecargoClase != null
                        && (x.s.Estado == EstadoServicio.Cerrado || x.s.Estado == EstadoServicio.Aprobado)
                        && x.s.InicioReal >= inicio && x.s.InicioReal < fin)
            .Select(x => new
            {
                x.a.UsuarioId,
                x.a.Usuario.Nombres,
                x.a.Usuario.Cedula,
                Sede = x.a.Usuario.Sede != null ? x.a.Usuario.Sede.Nombre : null,
                x.a.Usuario.Salario,
                ServicioId = x.s.Id,
                x.s.OrdenServicio,
                Cliente = x.s.Cliente.Nombre,
                Fecha = x.s.InicioReal!.Value,
                x.s.Estado,
                Clase = x.a.RecargoClase!.Value,
                Horas = x.a.RecargoHoras ?? 0,
                Valor = x.a.RecargoValor
            })
            .ToListAsync(ct);

        // Taxis y carros de plataforma de servicios del periodo, también para reembolsar en nómina.
        var transportes = await db.ServicioTransportes.AsNoTracking()
            .Where(t => t.Fecha >= inicio && t.Fecha < fin)
            .Select(t => new
            {
                t.UsuarioId,
                t.Usuario.Nombres,
                t.Usuario.Cedula,
                t.ServicioId,
                t.Medio,
                t.Valor,
                t.Fecha,
                Estado = db.Servicios.Where(s => s.Id == t.ServicioId).Select(s => s.Estado).First()
            })
            .ToListAsync(ct);

        using var libro = new XLWorkbook();

        // Hoja 1: un renglón por persona.
        var resumen = libro.Worksheets.Add("Resumen nómina");
        string[] titulosResumen =
        [
            "Cédula", "Nombre", "Sede", "Recargos aprobados", "Total recargos aprobados",
            "Recargos por aprobar", "Valor por aprobar", "Taxis / plataforma (servicios aprobados)", "Horas extra sin salario"
        ];
        Encabezado(resumen, titulosResumen);
        var personas = movimientos.Select(m => (m.UsuarioId, m.Nombres, m.Cedula, m.Sede))
            .Concat(transportes.Select(t => (t.UsuarioId, t.Nombres, t.Cedula, Sede: (string?)null)))
            .GroupBy(p => p.UsuarioId)
            .Select(g => g.OrderByDescending(p => p.Sede != null).First())
            .OrderBy(p => p.Nombres)
            .ToList();
        var fila = 2;
        foreach (var p in personas)
        {
            var suyos = movimientos.Where(m => m.UsuarioId == p.UsuarioId).ToList();
            var aprobados = suyos.Where(m => m.Estado == EstadoServicio.Aprobado).ToList();
            var pendientes = suyos.Where(m => m.Estado != EstadoServicio.Aprobado).ToList();
            var c = 1;
            resumen.Cell(fila, c++).Value = p.Cedula;
            resumen.Cell(fila, c++).Value = p.Nombres;
            resumen.Cell(fila, c++).Value = p.Sede ?? "";
            resumen.Cell(fila, c++).Value = aprobados.Count;
            Moneda(resumen.Cell(fila, c++), aprobados.Sum(m => m.Valor ?? 0));
            resumen.Cell(fila, c++).Value = pendientes.Count;
            Moneda(resumen.Cell(fila, c++), pendientes.Sum(m => m.Valor ?? 0));
            Moneda(resumen.Cell(fila, c++), transportes.Where(t => t.UsuarioId == p.UsuarioId && t.Estado == EstadoServicio.Aprobado).Sum(t => t.Valor));
            resumen.Cell(fila, c++).Value = suyos.Count(m => m.Valor is null);
            fila++;
        }
        if (personas.Count > 0)
        {
            resumen.Cell(fila, 2).Value = "Total";
            resumen.Cell(fila, 5).FormulaA1 = $"SUM(E2:E{fila - 1})";
            resumen.Cell(fila, 7).FormulaA1 = $"SUM(G2:G{fila - 1})";
            resumen.Cell(fila, 8).FormulaA1 = $"SUM(H2:H{fila - 1})";
            foreach (var col in new[] { 5, 7, 8 }) resumen.Cell(fila, col).Style.NumberFormat.Format = FormatoMoneda;
            resumen.Row(fila).Style.Font.Bold = true;
        }
        Terminar(resumen, titulosResumen.Length);

        // Hoja 2: cada recargo, para revisar de dónde sale el total.
        var detalle = libro.Worksheets.Add("Detalle recargos");
        string[] titulosDetalle = ["Cédula", "Nombre", "Sede", "Servicio N.º", "Orden", "Cliente", "Fecha", "Recargo", "Horas", "Valor", "Estado"];
        Encabezado(detalle, titulosDetalle);
        fila = 2;
        foreach (var m in movimientos.OrderBy(m => m.Nombres).ThenBy(m => m.Fecha))
        {
            var c = 1;
            detalle.Cell(fila, c++).Value = m.Cedula;
            detalle.Cell(fila, c++).Value = m.Nombres;
            detalle.Cell(fila, c++).Value = m.Sede ?? "";
            detalle.Cell(fila, c++).Value = m.ServicioId;
            detalle.Cell(fila, c++).Value = m.OrdenServicio;
            detalle.Cell(fila, c++).Value = m.Cliente;
            Fecha(detalle.Cell(fila, c++), m.Fecha);
            detalle.Cell(fila, c++).Value = m.Clase.Nombre();
            detalle.Cell(fila, c++).Value = m.Horas;
            if (m.Valor is null) detalle.Cell(fila, c++).Value = "Sin salario";
            else Moneda(detalle.Cell(fila, c++), m.Valor);
            detalle.Cell(fila, c++).Value = m.Estado == EstadoServicio.Aprobado ? "Aprobado" : "Por aprobar";
            fila++;
        }
        Terminar(detalle, titulosDetalle.Length);

        // Hoja 3: taxis y plataformas.
        var taxis = libro.Worksheets.Add("Taxis");
        string[] titulosTaxis = ["Cédula", "Nombre", "Servicio N.º", "Medio", "Valor", "Fecha", "Estado del servicio"];
        Encabezado(taxis, titulosTaxis);
        fila = 2;
        foreach (var t in transportes.OrderBy(t => t.Nombres).ThenBy(t => t.Fecha))
        {
            var c = 1;
            taxis.Cell(fila, c++).Value = t.Cedula;
            taxis.Cell(fila, c++).Value = t.Nombres;
            taxis.Cell(fila, c++).Value = t.ServicioId;
            taxis.Cell(fila, c++).Value = t.Medio.Nombre();
            Moneda(taxis.Cell(fila, c++), t.Valor);
            Fecha(taxis.Cell(fila, c++), t.Fecha);
            taxis.Cell(fila, c++).Value = t.Estado.Nombre();
            fila++;
        }
        Terminar(taxis, titulosTaxis.Length);

        logger.LogInformation("Informe de recargos {Desde}–{Hasta} descargado por {UsuarioId}", desde, hasta, sesion.UsuarioId);
        return Archivo(libro, $"Recargos_{desde:yyyy-MM-dd}_a_{hasta:yyyy-MM-dd}.xlsx");
    }

    internal static (DateTimeOffset Inicio, DateTimeOffset Fin)? Periodo(DateOnly desde, DateOnly hasta)
    {
        if (hasta < desde || hasta.DayNumber - desde.DayNumber > DiasMaximos) return null;
        return (new DateTimeOffset(desde.ToDateTime(TimeOnly.MinValue), Colombia),
                new DateTimeOffset(hasta.AddDays(1).ToDateTime(TimeOnly.MinValue), Colombia));
    }

    internal static IResult PeriodoInvalido() =>
        Results.Problem(title: $"El periodo debe ir de una fecha a otra posterior, máximo {DiasMaximos} días.", statusCode: StatusCodes.Status400BadRequest);

    internal static void Encabezado(IXLWorksheet hoja, string[] titulos)
    {
        for (var i = 0; i < titulos.Length; i++)
            hoja.Cell(1, i + 1).Value = titulos[i];
        var rango = hoja.Range(1, 1, 1, titulos.Length);
        rango.Style.Font.Bold = true;
        rango.Style.Font.FontColor = XLColor.White;
        rango.Style.Fill.BackgroundColor = XLColor.FromHtml("#008FC7");
        hoja.SheetView.FreezeRows(1);
    }

    internal static void Terminar(IXLWorksheet hoja, int columnas, double anchoMaximo = 40)
    {
        var ultima = Math.Max(hoja.LastRowUsed()?.RowNumber() ?? 1, 1);
        hoja.Range(1, 1, ultima, columnas).SetAutoFilter();
        hoja.Columns(1, columnas).AdjustToContents();
        foreach (var columna in hoja.Columns(1, columnas))
            if (columna.Width > anchoMaximo) columna.Width = anchoMaximo;
    }

    internal static void Fecha(IXLCell celda, DateTimeOffset? fecha)
    {
        if (fecha is not { } f) return;
        celda.Value = f.ToOffset(Colombia).DateTime;
        celda.Style.NumberFormat.Format = FormatoFecha;
    }

    internal static void Moneda(IXLCell celda, decimal? valor)
    {
        if (valor is not { } v) return;
        celda.Value = v;
        celda.Style.NumberFormat.Format = FormatoMoneda;
    }

    internal static IResult Archivo(XLWorkbook libro, string nombre)
    {
        var memoria = new MemoryStream();
        libro.SaveAs(memoria);
        return Results.File(memoria.ToArray(), TipoExcel, nombre);
    }
}
