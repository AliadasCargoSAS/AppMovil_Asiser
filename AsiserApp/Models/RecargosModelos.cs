using System.Globalization;
using AsiserApp.Shared.Recargos;
using AsiserApp.Shared.Servicios;

namespace AsiserApp.Models;

public static class Moneda
{
    private static readonly CultureInfo Colombia = new("es-CO");

    public static string Texto(decimal valor) => valor.ToString("C0", Colombia);
}

// Un recargo de un servicio, para la lista de detalle.
public sealed class MovimientoRecargoItem(RecargoMovimiento movimiento)
{
    public int ServicioId => movimiento.ServicioId;
    public string Cliente => movimiento.Cliente;
    public string Detalle => $"Orden {movimiento.OrdenServicio} · #{movimiento.ServicioId}";
    public string Fecha => $"{movimiento.Fecha.ToLocalTime():ddd d MMM, h:mm tt}";
    public string Clase => movimiento.Clase == ClaseRecargo.HoraExtra
        ? $"{movimiento.Clase.Nombre()} · {movimiento.Horas:0.##} h"
        : movimiento.Clase.Nombre();
    public string Valor => movimiento.Valor is { } v ? Moneda.Texto(v) : "Sin salario";
    public bool PorAprobar => !movimiento.Aprobado;
}

// Resumen de un auxiliar en el periodo: solo suma lo aprobado; lo que está por aprobar va aparte.
public sealed class AuxiliarRecargoItem
{
    public AuxiliarRecargoItem(int usuarioId, IReadOnlyList<RecargoMovimiento> movimientos)
    {
        UsuarioId = usuarioId;
        Nombres = movimientos[0].Auxiliar;
        Movimientos = movimientos;

        var aprobados = movimientos.Where(m => m.Aprobado).ToList();
        var pendientes = movimientos.Count - aprobados.Count;
        Total = aprobados.Sum(m => m.Valor ?? 0);
        TotalTexto = Moneda.Texto(Total);
        Resumen = $"{movimientos[0].Sede ?? "Sin sede"} · {Cantidad(aprobados.Count, "aprobado", "aprobados")}";
        Pendientes = pendientes == 0 ? null : $"{pendientes} por aprobar";
        SinValor = aprobados.Any(m => m.Valor is null) ? "Tiene horas extra sin salario registrado" : null;
    }

    public int UsuarioId { get; }
    public string Nombres { get; }
    public IReadOnlyList<RecargoMovimiento> Movimientos { get; }
    public decimal Total { get; }
    public string TotalTexto { get; }
    public string Resumen { get; }
    public string? Pendientes { get; }
    public bool TienePendientes => Pendientes is not null;
    public string? SinValor { get; }
    public bool TieneSinValor => SinValor is not null;
    public string TextoBusqueda => Busqueda.Normalizar($"{Nombres} {Movimientos[0].Sede}");

    public static string Cantidad(int n, string uno, string varios) => n == 1 ? $"1 {uno}" : $"{n} {varios}";
}
