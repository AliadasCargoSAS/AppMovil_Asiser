using AsiserApp.Shared.Recargos;
using AsiserApp.Shared.Servicios;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AsiserApp.Models;

// Una fila del módulo de recargos completos: un recargo o un taxi de una persona.
public sealed class RecargoCompletoItem(RecargoCompleto r)
{
    public RecargoCompleto Datos => r;
    public int ServicioId => r.ServicioId;
    public string Nombres => r.Nombres;
    public string Concepto => r.Concepto;
    public bool PorAprobar => !r.Aprobado;
    public bool EsTransporte => r.Medio is not null;

    public string Persona => string.Join(" · ", new[] { $"C.C. {r.Cedula}", r.Cargo, r.Regional }.Where(t => !string.IsNullOrWhiteSpace(t)));

    public string Horario => r.Fin is { } fin
        ? $"{r.Inicio.ToLocalTime():ddd d MMM, h:mm tt} a {fin.ToLocalTime():h:mm tt}"
        : $"{r.Inicio.ToLocalTime():ddd d MMM, h:mm tt}";

    public string Servicio => $"#{r.ServicioId} · {r.Cliente} · {r.Ciudad}";

    public string Detalle => EsTransporte ? Concepto
        : $"{Concepto} · {r.HorasLaboradas:0.##} h laboradas ({r.HorasDiurnas:0.##} diurnas extra, {r.HorasNocturnas:0.##} nocturnas)"
          + (r.InicioMarcado ? "" : " · sin inicio propio");

    public string Valor => r.Valor is { } v ? Moneda.Texto(v) : "Sin salario";

    public string TextoBusqueda => Busqueda.Normalizar(
        $"{r.Nombres} {r.Cedula} {r.Cargo} {r.Regional} {r.Cliente} {r.Ciudad} {r.OrdenServicio} {r.ServicioId} {Concepto}");
}

// Chip para filtrar por concepto. Coincide null = todos.
public partial class FiltroConcepto(string texto, Func<RecargoCompleto, bool>? coincide) : ObservableObject
{
    public string Texto { get; } = texto;
    public Func<RecargoCompleto, bool>? Coincide { get; } = coincide;

    [ObservableProperty]
    private bool seleccionado;

    public static IReadOnlyList<FiltroConcepto> Todos() =>
    [
        new("Todos", null) { Seleccionado = true },
        new("Hora extra", r => r.Clase == ClaseRecargo.HoraExtra),
        new("Nocturno", r => r.Clase == ClaseRecargo.Nocturno),
        new("Dominical", r => r.Clase == ClaseRecargo.Dominical),
        new("Festivo", r => r.Clase == ClaseRecargo.Festivo),
        new("Taxis", r => r.Medio is not null),
        new("Por aprobar", r => !r.Aprobado)
    ];
}
