using System.Collections.ObjectModel;
using AsiserApp.Models;
using AsiserApp.Services;
using AsiserApp.Shared.Recargos;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;

namespace AsiserApp.ViewModels;

// Recargos completos (solo superadministrador): cada recargo y cada taxi por persona en el periodo,
// con filtros por concepto y búsqueda, y descarga en Excel con las columnas de la plantilla de horas extra.
public partial class RecargosCompletosViewModel(IServiciosApi api, INavigationService navegacion, ILogger<RecargosCompletosViewModel> logger) : BaseViewModel
{
    private List<RecargoCompleto> _todos = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodoTexto))]
    private DateTime desde = Quincena.De(DateOnly.FromDateTime(DateTime.Today)).Desde.ToDateTime(TimeOnly.MinValue);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PeriodoTexto))]
    private DateTime hasta = Quincena.De(DateOnly.FromDateTime(DateTime.Today)).Hasta.ToDateTime(TimeOnly.MinValue);

    [ObservableProperty] private string? error;
    [ObservableProperty] private string? listo;
    [ObservableProperty] private string buscar = string.Empty;
    [ObservableProperty] private string totalTexto = Moneda.Texto(0);
    [ObservableProperty] private string totalAyuda = string.Empty;
    [ObservableProperty] private string? pendientesTexto;

    public string PeriodoTexto => $"Del {Desde:d 'de' MMMM} al {Hasta:d 'de' MMMM 'de' yyyy}";

    public IReadOnlyList<FiltroConcepto> Filtros { get; } = FiltroConcepto.Todos();
    public ObservableCollection<RecargoCompletoItem> Filas { get; } = [];

    [RelayCommand]
    private async Task CargarAsync()
    {
        if (IsBusy) return;
        Error = null;
        if (Hasta < Desde)
        {
            Error = "La fecha final debe ser igual o posterior a la inicial.";
            return;
        }

        IsBusy = true;
        var resultado = await api.ListarRecargosCompletosAsync(DateOnly.FromDateTime(Desde), DateOnly.FromDateTime(Hasta));
        IsBusy = false;
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        _todos = resultado.Valor!;
        Aplicar();
    }

    [RelayCommand]
    private Task RefrescarAsync() => RefrescarConAsync(CargarAsync);

    private void Aplicar()
    {
        var consulta = Busqueda.Normalizar(Buscar);
        var filtro = Filtros.First(f => f.Seleccionado).Coincide;
        var filas = _todos
            .Select(r => new RecargoCompletoItem(r))
            .Where(i => (filtro is null || filtro(i.Datos)) && Busqueda.Coincide(consulta, i.TextoBusqueda))
            .ToList();

        Filas.Clear();
        foreach (var fila in filas) Filas.Add(fila);

        var aprobados = filas.Where(f => f.Datos.Aprobado).ToList();
        var pendientes = filas.Count - aprobados.Count;
        TotalTexto = Moneda.Texto(aprobados.Sum(f => f.Datos.Valor ?? 0));
        var personas = filas.Select(f => f.Datos.UsuarioId).Distinct().Count();
        TotalAyuda = $"Aprobado · {Cantidad(filas.Count, "registro", "registros")} de {Cantidad(personas, "persona", "personas")}";
        PendientesTexto = pendientes == 0 ? null
            : $"{Cantidad(pendientes, "registro", "registros")} por aprobar, por {Moneda.Texto(filas.Where(f => f.PorAprobar).Sum(f => f.Datos.Valor ?? 0))}. No se suman al total.";
    }

    private static string Cantidad(int n, string uno, string varios) => $"{n} {(n == 1 ? uno : varios)}";

    partial void OnBuscarChanged(string value) => Aplicar();

    [RelayCommand]
    private void LimpiarBusqueda() => Buscar = string.Empty;

    [RelayCommand]
    private void Filtrar(FiltroConcepto filtro)
    {
        foreach (var f in Filtros) f.Seleccionado = f == filtro;
        Aplicar();
    }

    [RelayCommand]
    private Task QuincenaActualAsync() => UsarAsync(Quincena.De(DateOnly.FromDateTime(DateTime.Today)));

    [RelayCommand]
    private Task QuincenaAnteriorAsync() => UsarAsync(Quincena.De(DateOnly.FromDateTime(DateTime.Today)).Anterior());

    [RelayCommand]
    private Task MesActualAsync()
    {
        var hoy = DateTime.Today;
        Desde = new DateTime(hoy.Year, hoy.Month, 1);
        Hasta = Desde.AddMonths(1).AddDays(-1);
        return CargarAsync();
    }

    // Nómina sube el archivo cada mes: atajo al mes que acaba de cerrar.
    [RelayCommand]
    private Task MesAnteriorAsync()
    {
        var hoy = DateTime.Today;
        Desde = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-1);
        Hasta = Desde.AddMonths(1).AddDays(-1);
        return CargarAsync();
    }

    private Task UsarAsync(Quincena q)
    {
        Desde = q.Desde.ToDateTime(TimeOnly.MinValue);
        Hasta = q.Hasta.ToDateTime(TimeOnly.MinValue);
        return CargarAsync();
    }

    [RelayCommand]
    private Task AbrirServicioAsync(RecargoCompletoItem fila) =>
        navegacion.IrAAsync($"{Rutas.Servicio}?id={fila.ServicioId}");

    [RelayCommand]
    private Task VolverAsync() => navegacion.VolverAsync();

    [RelayCommand]
    private async Task DescargarAsync()
    {
        Error = null;
        Listo = null;
        if (Hasta < Desde)
        {
            Error = "La fecha final debe ser igual o posterior a la inicial.";
            return;
        }

        var desde = DateOnly.FromDateTime(Desde);
        var hasta = DateOnly.FromDateTime(Hasta);
        IsBusy = true;
        var resultado = await api.DescargarRecargosCompletosAsync(desde, hasta);
        IsBusy = false;
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        var archivo = Path.Combine(FileSystem.CacheDirectory, $"Recargos_completos_{desde:yyyy-MM-dd}_a_{hasta:yyyy-MM-dd}.xlsx");
        await File.WriteAllBytesAsync(archivo, resultado.Valor!);
        try
        {
            await Launcher.Default.OpenAsync(new OpenFileRequest("Recargos completos", new ReadOnlyFile(archivo)));
        }
        catch (Exception ex)
        {
            // Sin app para abrirlo, se ofrece compartirlo (correo, WhatsApp, Drive…).
            logger.LogWarning(ex, "No se pudo abrir el Excel de recargos completos; se comparte");
            await Share.Default.RequestAsync(new ShareFileRequest("Recargos completos", new ShareFile(archivo)));
        }

        Listo = "Excel de recargos completos descargado.";
    }
}
