using AsiserApp.Models;
using AsiserApp.Services;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

// Formulario por pasos. Coordinación planea el servicio, lo guarda en borrador o confirma y avisa a los auxiliares.
// El auxiliar registra su propio servicio cuando coordinación no lo ha hecho: queda asignado a él.
public partial class RegistroServicioViewModel(
    IServiciosApi api,
    IAuthService auth,
    IDispositivoService dispositivo,
    INavigationService navegacion) : SeccionViewModel
{
    private const int UltimoPaso = 3;
    private static readonly string[] Titulos = ["Datos del servicio", "Programación", "Auxiliares", "Confirmar"];
    private static readonly string[] Descripciones =
    [
        "Para quién es el servicio y con qué documento se identifica.",
        "Cuándo empieza y cuándo debe terminar.",
        "Elige quiénes van. El auxiliar solo se entera cuando confirmas la programación.",
        "Revisa los datos. Puedes guardarlo en borrador o confirmarlo y avisar; al guardar se captura tu ubicación."
    ];

    private bool _cargado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsPaso0), nameof(EsPaso1), nameof(EsPaso2), nameof(EsPaso3), nameof(PasoTitulo), nameof(PasoNombre), nameof(PasoDescripcion), nameof(TextoSiguiente), nameof(PuedeVolver), nameof(PuedeGuardarBorrador))]
    private int paso;

    [ObservableProperty] private IReadOnlyList<CatalogoItem> clientes = [];
    [ObservableProperty] private IReadOnlyList<CatalogoItem> ciudades = [];
    [ObservableProperty] private IReadOnlyList<CatalogoItem> tiposDocumento = [];
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ElegidosTexto), nameof(DiferenciaTexto), nameof(HayDiferencia))]
    private IReadOnlyList<AuxiliarOpcion> auxiliares = [];

    [ObservableProperty] private CatalogoItem? cliente;
    [ObservableProperty] private CatalogoItem? ciudad;
    [ObservableProperty] private CatalogoItem? tipoDocumento;
    [ObservableProperty] private string ordenServicio = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ElegidosTexto), nameof(DiferenciaTexto), nameof(HayDiferencia))]
    private string requeridos = "1";

    // Coordinación elige auxiliares; el auxiliar se registra a sí mismo.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoSiguiente), nameof(EsAuxiliar), nameof(PuedeGuardarBorrador))]
    private bool gestiona = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DuracionTexto))]
    private DateTime fechaInicio = DateTime.Today;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DuracionTexto))]
    private TimeSpan horaInicio = new(8, 0, 0);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DuracionTexto))]
    private DateTime fechaFin = DateTime.Today;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DuracionTexto))]
    private TimeSpan horaFin = new(12, 0, 0);

    [ObservableProperty] private string? errorCliente;
    [ObservableProperty] private string? errorCiudad;
    [ObservableProperty] private string? errorTipoDocumento;
    [ObservableProperty] private string? errorOrdenServicio;
    [ObservableProperty] private string? errorHorario;
    [ObservableProperty] private string? errorRequeridos;

    [ObservableProperty] private string diligencia = string.Empty;

    [ObservableProperty] private string resumenInicio = string.Empty;
    [ObservableProperty] private string resumenFin = string.Empty;
    [ObservableProperty] private string resumenAuxiliares = string.Empty;

    public bool EsPaso0 => Paso == 0;
    public bool EsPaso1 => Paso == 1;
    public bool EsPaso2 => Paso == 2;
    public bool EsPaso3 => Paso == 3;
    public bool PuedeVolver => Paso > 0;
    public string PasoTitulo => $"Paso {Paso + 1} de {Titulos.Length}";
    public string PasoNombre => Titulos[Paso];
    public string PasoDescripcion => Gestiona ? Descripciones[Paso]
        : Paso == 2 ? "Quedarás asignado a este servicio." : Paso == 3 ? "Revisa los datos. Planeación recibirá un aviso y se capturará tu ubicación." : Descripciones[Paso];
    public bool EsAuxiliar => !Gestiona;
    public bool PuedeGuardarBorrador => Gestiona && Paso == UltimoPaso;
    public int Elegidos => Auxiliares.Count(a => a.Seleccionado);
    public string? DiferenciaTexto => int.TryParse(Requeridos, out var n) && n > 0 ? ServicioReglas.DiferenciaAsignados(n, Elegidos) : null;
    public bool HayDiferencia => Gestiona && DiferenciaTexto is not null;

    public string ElegidosTexto => int.TryParse(Requeridos, out var n) && n > 0
        ? $"{Elegidos} de {n} seleccionados"
        : Elegidos == 1 ? "1 seleccionado" : $"{Elegidos} seleccionados";

    public string DuracionTexto
    {
        get
        {
            var duracion = Fin - Inicio;
            if (duracion <= TimeSpan.Zero) return "El fin debe ser posterior al inicio";

            var partes = new List<string>();
            if (duracion.Days > 0) partes.Add($"{duracion.Days} d");
            if (duracion.Hours > 0) partes.Add($"{duracion.Hours} h");
            if (duracion.Minutes > 0) partes.Add($"{duracion.Minutes} min");
            return $"Duración: {string.Join(" ", partes)}";
        }
    }
    public string TextoSiguiente => Paso != UltimoPaso ? "Siguiente" : Gestiona ? "Confirmar y avisar" : "Registrar servicio";

    public override async Task CargarAsync()
    {
        if (_cargado)
        {
            Error = null;
            await RefrescarClientesAsync();
            return;
        }

        if (IsBusy) return;
        IsBusy = true;
        Error = null;

        var usuario = await auth.ObtenerSesionAsync();
        Gestiona = usuario?.Rol.Tiene(Permiso.GestionarServicios) == true;

        var catalogos = await api.ObtenerCatalogosAsync();
        var lista = Gestiona ? await api.ObtenerAuxiliaresAsync() : Resultado<List<AuxiliarResumen>>.Ok([]);
        IsBusy = false;

        if (!catalogos.Exito || !lista.Exito)
        {
            Error = catalogos.Error ?? lista.Error;
            return;
        }

        Clientes = catalogos.Valor!.Clientes;
        Ciudades = catalogos.Valor.Ciudades;
        TiposDocumento = catalogos.Valor.TiposDocumento;
        Auxiliares = lista.Valor!.Select(a => new AuxiliarOpcion(a, false)).ToList();
        foreach (var auxiliar in Auxiliares)
            auxiliar.PropertyChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(ElegidosTexto));
                OnPropertyChanged(nameof(DiferenciaTexto));
                OnPropertyChanged(nameof(HayDiferencia));
            };
        Diligencia = $"{DateTime.Now:d 'de' MMMM yyyy, h:mm tt}";
        _cargado = true;
    }

    /// <summary>Programa el servicio para el día elegido en el calendario.</summary>
    public void UsarFecha(DateTime dia)
    {
        FechaInicio = dia.Date;
        FechaFin = dia.Date;
    }

    // Los clientes se crean en el módulo Clientes (junto a Usuarios). Al volver aquí se traen los nuevos
    // y se quitan los desactivados, sin perder lo que ya se llenó del formulario.
    private async Task RefrescarClientesAsync()
    {
        var catalogos = await api.ObtenerCatalogosAsync();
        if (!catalogos.Exito) return;

        var elegido = Cliente?.Id;
        Clientes = catalogos.Valor!.Clientes;
        Cliente = Clientes.FirstOrDefault(c => c.Id == elegido);
    }

    [RelayCommand]
    private Task GuardarBorradorAsync() => GuardarAsync(confirmar: false);

    [RelayCommand]
    private void Volver()
    {
        if (Paso > 0) Paso--;
    }

    // Desde el resumen se puede volver a cualquier paso anterior para corregirlo.
    [RelayCommand]
    private void IrAPaso(int destino)
    {
        if (destino < Paso) Paso = destino;
    }

    [RelayCommand]
    private async Task SiguienteAsync()
    {
        if (!ValidarPaso()) return;

        if (Paso < UltimoPaso)
        {
            Paso++;
            if (Paso == 2 && Gestiona) await MarcarOcupadosAsync();
            if (Paso == UltimoPaso) ArmarResumen();
            return;
        }

        await GuardarAsync(confirmar: true);
    }

    // Con el horario ya elegido, marca quién tiene otro servicio que se cruza; esos no se pueden agregar.
    private async Task MarcarOcupadosAsync()
    {
        var consulta = await api.ObtenerAuxiliaresAsync(Inicio, Fin);
        if (!consulta.Exito)
        {
            Error = consulta.Error;
            return;
        }

        Auxiliares.AplicarOcupados(consulta.Valor!);
    }

    private bool ValidarPaso()
    {
        switch (Paso)
        {
            case 0:
                ErrorCliente = Cliente is null ? "Selecciona el cliente." : null;
                ErrorCiudad = Ciudad is null ? "Selecciona la ciudad." : null;
                ErrorTipoDocumento = TipoDocumento is null ? "Selecciona el tipo de documento." : null;
                ErrorOrdenServicio = ServicioReglas.ValidarOrdenServicio(OrdenServicio);
                return ErrorCliente is null && ErrorCiudad is null && ErrorTipoDocumento is null && ErrorOrdenServicio is null;
            case 1:
                ErrorHorario = ServicioReglas.ValidarHorario(Inicio, Fin);
                ErrorRequeridos = Gestiona ? ServicioReglas.ValidarRequeridos(int.TryParse(Requeridos, out var n) ? n : 0) : null;
                return ErrorHorario is null && ErrorRequeridos is null;
            default:
                return true;
        }
    }

    private DateTimeOffset Inicio => new(FechaInicio.Date + HoraInicio);
    private DateTimeOffset Fin => new(FechaFin.Date + HoraFin);

    private int RequeridosNumero => Gestiona && int.TryParse(Requeridos, out var n) ? n : 1;

    private void ArmarResumen()
    {
        var elegidos = Auxiliares.Where(a => a.Seleccionado).Select(a => a.Nombres).ToList();
        ResumenInicio = $"{Inicio:ddd d MMM, h:mm tt}";
        ResumenFin = $"{Fin:ddd d MMM, h:mm tt}";
        ResumenAuxiliares = !Gestiona ? "Tú"
            : elegidos.Count == 0 ? $"Sin asignar, se requieren {RequeridosNumero}"
            : $"{string.Join(", ", elegidos)} ({elegidos.Count} de {RequeridosNumero})";
    }

    private async Task GuardarAsync(bool confirmar)
    {
        Error = null;

        // Basta con un auxiliar para confirmar. Si son menos o más de los requeridos solo se advierte en pantalla, sin frenar.
        if (confirmar && Gestiona && Elegidos == 0)
        {
            Error = "Selecciona al menos un auxiliar para confirmar, o guárdalo en borrador.";
            return;
        }

        if (IsBusy) return;
        IsBusy = true;

        // Al guardar (en borrador o confirmado) queda registrado dónde y cuándo se hizo.
        var lectura = await dispositivo.ObtenerUbicacionAsync();
        if (!lectura.Exito)
        {
            IsBusy = false;
            Error = lectura.Error;
            return;
        }
        var ubicacion = lectura.Valor;

        var ids = Auxiliares.Where(a => a.Seleccionado).Select(a => a.Id).ToList();
        var resultado = await api.CrearAsync(new CrearServicioRequest(
            Cliente!.Id, Ciudad!.Id, TipoDocumento!.Id, OrdenServicio.Trim(), Inicio, Fin, RequeridosNumero, ids, confirmar, ubicacion));
        IsBusy = false;

        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        Reiniciar();
        await navegacion.IrAAsync($"{Rutas.Servicio}?id={resultado.Valor!.Id}");
    }

    private void Reiniciar()
    {
        Cliente = null;
        Ciudad = null;
        TipoDocumento = null;
        OrdenServicio = string.Empty;
        Requeridos = "1";
        FechaInicio = FechaFin = DateTime.Today;
        HoraInicio = new TimeSpan(8, 0, 0);
        HoraFin = new TimeSpan(12, 0, 0);
        Paso = 0;
        _cargado = false;
    }
}
