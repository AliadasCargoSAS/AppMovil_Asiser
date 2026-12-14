using System.Collections.ObjectModel;
using AsiserApp.Models;
using AsiserApp.Services;
using AsiserApp.Shared.Servicios;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

public enum VistaCalendario
{
    Mes,
    Asignacion,
    Semana
}

public partial class CalendarioViewModel(IServiciosApi api, INavigationService navegacion, IDialogService dialogos) : SeccionViewModel
{
    private const int CeldasDelMes = 42;
    private const int DiasDeSemana = 7;

    private DateTime _mes = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _seleccion = DateTime.Today;
    private List<ServicioResumen> _servicios = [];

    [ObservableProperty]
    private string mesTitulo = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<DiaCalendario> dias = [];

    [ObservableProperty]
    private string diaTitulo = string.Empty;

    [ObservableProperty]
    private bool puedeRegistrar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VerMes), nameof(VerAsignacion), nameof(VerSemana))]
    // Al entrar se muestra la vista de Asignación (servicios dentro de cada día).
    private VistaCalendario vista = VistaCalendario.Asignacion;

    [ObservableProperty]
    private IReadOnlyList<DiaCalendario> semana = [];

    [ObservableProperty]
    private string totalMes = "0";

    [ObservableProperty]
    private string enCursoMes = "0";

    [ObservableProperty]
    private string sinAsignarMes = "0";

    public bool VerMes => Vista == VistaCalendario.Mes;
    public bool VerAsignacion => Vista == VistaCalendario.Asignacion;
    public bool VerSemana => Vista == VistaCalendario.Semana;

    public ObservableCollection<ServicioItem> DelDia { get; } = [];

    /// <summary>Lo asigna la pantalla principal, que es la que cambia de sección.</summary>
    public Func<DateTime, Task>? RegistrarEnDia { get; set; }

    public override async Task CargarAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        Error = null;

        var inicio = PrimeraCelda();
        Construir();

        var resultado = await api.ListarAsync(new DateTimeOffset(inicio), new DateTimeOffset(inicio.AddDays(CeldasDelMes)), null);
        IsBusy = false;

        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        _servicios = resultado.Valor!.Items.ToList();
        Construir();
    }

    [RelayCommand]
    private Task AnteriorAsync() => VerSemana ? CambiarSemanaAsync(-DiasDeSemana) : CambiarMesAsync(-1);

    [RelayCommand]
    private Task SiguienteAsync() => VerSemana ? CambiarSemanaAsync(DiasDeSemana) : CambiarMesAsync(1);

    [RelayCommand]
    private void SeleccionarDia(DiaCalendario dia)
    {
        _seleccion = dia.Fecha;
        foreach (var celda in Dias)
            celda.Seleccionado = celda.Fecha == _seleccion;
        MostrarDia();
    }

    [RelayCommand]
    private void CambiarVista(VistaCalendario nueva)
    {
        Vista = nueva;
        Construir();
    }

    [RelayCommand]
    private Task RegistrarAsync() => RegistrarEnDia?.Invoke(_seleccion) ?? Task.CompletedTask;

    [RelayCommand]
    private Task AbrirServicioAsync(ServicioItem servicio) =>
        navegacion.IrAAsync($"{Rutas.Servicio}?id={servicio.Id}");

    // En el PC la información sale al pasar el mouse; en el celular no hay mouse, así que se muestra al tocar.
    [RelayCommand]
    private async Task VerInfoServicioAsync(ServicioItem servicio)
    {
        if (DeviceInfo.Idiom == DeviceIdiom.Desktop
            || await dialogos.ConfirmarAsync($"Servicio #{servicio.Id}", servicio.InfoCursor, "Ver servicio", "Cerrar"))
            await AbrirServicioAsync(servicio);
    }

    private Task CambiarMesAsync(int meses)
    {
        _mes = _mes.AddMonths(meses);
        _seleccion = _mes.Year == DateTime.Today.Year && _mes.Month == DateTime.Today.Month ? DateTime.Today : _mes;
        _servicios = [];
        return CargarAsync();
    }

    // Las celdas cargadas cubren el mes completo por semanas enteras, así que al cruzar de mes basta con cargar el nuevo.
    private Task CambiarSemanaAsync(int dias)
    {
        _seleccion = _seleccion.AddDays(dias);
        var mes = new DateTime(_seleccion.Year, _seleccion.Month, 1);
        if (mes != _mes)
        {
            _mes = mes;
            _servicios = [];
            return CargarAsync();
        }

        Construir();
        return Task.CompletedTask;
    }

    // La semana empieza el lunes, como se usa en Colombia.
    private static DateTime LunesDe(DateTime fecha) => fecha.AddDays(-(((int)fecha.DayOfWeek + 6) % 7));

    private DateTime PrimeraCelda() => LunesDe(_mes);

    private static string TituloSemana(DateTime lunes)
    {
        var domingo = lunes.AddDays(DiasDeSemana - 1);
        return lunes.Month == domingo.Month
            ? $"{lunes.Day} – {domingo:d 'de' MMMM}"
            : $"{lunes:d MMM} – {domingo:d MMM}";
    }

    private void Construir()
    {
        var lunes = LunesDe(_seleccion);
        var titulo = VerSemana ? TituloSemana(lunes) : _mes.ToString("MMMM yyyy");
        MesTitulo = char.ToUpper(titulo[0]) + titulo[1..];

        var porDia = _servicios.ToLookup(s => s.InicioProgramado.ToLocalTime().Date);
        var inicio = PrimeraCelda();
        Dias = Enumerable.Range(0, CeldasDelMes)
            .Select(i => inicio.AddDays(i))
            .Select(fecha => new DiaCalendario(
                fecha,
                fecha.Month == _mes.Month,
                porDia[fecha].OrderBy(s => s.InicioProgramado).Select(s => new ServicioItem(s)).ToList()) { Seleccionado = fecha == _seleccion })
            .ToList();

        Semana = Dias.Where(d => d.Fecha >= lunes && d.Fecha < lunes.AddDays(DiasDeSemana)).ToList();

        var delMes = _servicios
            .Where(s => s.Estado != EstadoServicio.Cancelado && EsDelMes(s))
            .ToList();
        TotalMes = delMes.Count.ToString();
        EnCursoMes = delMes.Count(s => s.Estado == EstadoServicio.EnCurso).ToString();
        SinAsignarMes = delMes.Count(s => s.Estado == EstadoServicio.Planeado).ToString();

        MostrarDia();
    }

    private bool EsDelMes(ServicioResumen servicio)
    {
        var fecha = servicio.InicioProgramado.ToLocalTime();
        return fecha.Year == _mes.Year && fecha.Month == _mes.Month;
    }

    private void MostrarDia()
    {
        DiaTitulo = _seleccion.ToString("dddd d 'de' MMMM");
        DiaTitulo = char.ToUpper(DiaTitulo[0]) + DiaTitulo[1..];

        DelDia.Clear();
        foreach (var servicio in _servicios.Where(s => s.InicioProgramado.ToLocalTime().Date == _seleccion))
            DelDia.Add(new ServicioItem(servicio));
    }
}
