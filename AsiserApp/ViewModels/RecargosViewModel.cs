using System.Collections.ObjectModel;
using AsiserApp.Models;
using AsiserApp.Services;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Recargos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

// Recargos por quincena, junto a Servicios. Coordinación ve el total de cada auxiliar y entra a su detalle;
// el auxiliar ve directamente lo suyo. Solo suma lo aprobado; lo que está por aprobar se muestra aparte.
public partial class RecargosViewModel(IServiciosApi api, IAuthService auth, INavigationService navegacion) : SeccionViewModel
{
    private List<AuxiliarRecargoItem> _auxiliares = [];

    /// <summary>Lo asigna la pantalla principal para cambiar entre Servicios y Recargos.</summary>
    public Func<Seccion, Task>? CambiarModulo { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodoTexto), nameof(PuedeAvanzar))]
    private Quincena periodo = Quincena.De(DateOnly.FromDateTime(DateTime.Now));

    public string PeriodoTexto => Periodo.Texto;

    // No se navega a quincenas que aún no empiezan.
    public bool PuedeAvanzar => Periodo.Hasta < DateOnly.FromDateTime(DateTime.Now);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VerLista), nameof(VerDetalle), nameof(PuedeVolver))]
    private bool esGestor;

    // Auxiliar abierto en el detalle; para el auxiliar es siempre él mismo.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VerLista), nameof(VerDetalle), nameof(PuedeVolver))]
    private AuxiliarRecargoItem? seleccionado;

    public bool VerLista => EsGestor && Seleccionado is null;
    public bool VerDetalle => !VerLista;
    public bool PuedeVolver => EsGestor && Seleccionado is not null;

    [ObservableProperty] private string buscar = string.Empty;
    [ObservableProperty] private string totalTexto = Moneda.Texto(0);
    [ObservableProperty] private string totalAyuda = string.Empty;
    [ObservableProperty] private string? pendientesTexto;
    [ObservableProperty] private string tituloDetalle = string.Empty;
    [ObservableProperty] private string vacioMensaje = string.Empty;

    public ObservableCollection<AuxiliarRecargoItem> Auxiliares { get; } = [];
    public ObservableCollection<MovimientoRecargoItem> Movimientos { get; } = [];

    public override async Task CargarAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        Error = null;

        var usuario = await auth.ObtenerSesionAsync();
        EsGestor = usuario?.Rol.Tiene(Permiso.VerTodosLosServicios) == true;
        var resultado = await api.ListarRecargosAsync(Periodo);
        IsBusy = false;

        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        _auxiliares = resultado.Valor!
            .GroupBy(m => m.UsuarioId)
            .Select(g => new AuxiliarRecargoItem(g.Key, g.ToList()))
            .OrderByDescending(a => a.Total).ThenBy(a => a.Nombres)
            .ToList();

        // Al cambiar de quincena se conserva el auxiliar abierto si tiene recargos; el auxiliar solo recibe lo suyo.
        var abierto = Seleccionado?.UsuarioId;
        Seleccionado = !EsGestor ? _auxiliares.FirstOrDefault()
            : abierto is null ? null : _auxiliares.FirstOrDefault(a => a.UsuarioId == abierto);

        Aplicar();
    }

    private void Aplicar()
    {
        var consulta = Busqueda.Normalizar(Buscar);
        Auxiliares.Clear();
        foreach (var auxiliar in _auxiliares.Where(a => Busqueda.Coincide(consulta, a.TextoBusqueda)))
            Auxiliares.Add(auxiliar);

        List<AuxiliarRecargoItem> enPantalla = Seleccionado is { } uno ? [uno] : EsGestor ? _auxiliares : [];
        var movimientos = enPantalla.SelectMany(a => a.Movimientos).ToList();
        var aprobados = movimientos.Count(m => m.Aprobado);
        var pendientes = movimientos.Count - aprobados;

        TotalTexto = Moneda.Texto(enPantalla.Sum(a => a.Total));
        TotalAyuda = EsGestor && Seleccionado is null
            ? $"{AuxiliarRecargoItem.Cantidad(enPantalla.Count, "auxiliar", "auxiliares")} · {AuxiliarRecargoItem.Cantidad(aprobados, "recargo aprobado", "recargos aprobados")}"
            : AuxiliarRecargoItem.Cantidad(aprobados, "recargo aprobado", "recargos aprobados");
        PendientesTexto = pendientes == 0 ? null
            : $"{AuxiliarRecargoItem.Cantidad(pendientes, "servicio", "servicios")} por aprobar. Se suman cuando coordinación los apruebe.";

        TituloDetalle = EsGestor ? Seleccionado?.Nombres ?? string.Empty : "Tus recargos aprobados";
        Movimientos.Clear();
        foreach (var movimiento in (Seleccionado?.Movimientos ?? []).OrderByDescending(m => m.Fecha))
            Movimientos.Add(new MovimientoRecargoItem(movimiento));

        VacioMensaje = EsGestor
            ? "Ningún auxiliar tiene recargos en esta quincena."
            : "No tienes recargos en esta quincena. Aparecen cuando cierras un servicio con recargo.";
    }

    partial void OnBuscarChanged(string value) => Aplicar();

    [RelayCommand]
    private void LimpiarBusqueda() => Buscar = string.Empty;

    [RelayCommand]
    private Task AnteriorAsync()
    {
        Periodo = Periodo.Anterior();
        return CargarAsync();
    }

    [RelayCommand]
    private Task SiguienteAsync()
    {
        if (!PuedeAvanzar) return Task.CompletedTask;
        Periodo = Periodo.Siguiente();
        return CargarAsync();
    }

    [RelayCommand]
    private void VerAuxiliar(AuxiliarRecargoItem auxiliar)
    {
        Seleccionado = auxiliar;
        Aplicar();
    }

    [RelayCommand]
    private void VolverATodos()
    {
        Seleccionado = null;
        Aplicar();
    }

    [RelayCommand]
    private Task AbrirServicioAsync(MovimientoRecargoItem movimiento) =>
        navegacion.IrAAsync($"{Rutas.Servicio}?id={movimiento.ServicioId}");

    [RelayCommand]
    private Task VerServiciosAsync() => CambiarModulo?.Invoke(Seccion.Servicios) ?? Task.CompletedTask;
}
