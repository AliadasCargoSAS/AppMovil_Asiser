using System.Collections.ObjectModel;
using System.Globalization;
using AsiserApp.Models;
using AsiserApp.Services;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

// Muestra el servicio en su etapa actual y ofrece solo las acciones que le tocan a cada rol.
public partial class ServicioDetalleViewModel(
    IServiciosApi api,
    IAuthService auth,
    IDispositivoService dispositivo,
    INavigationService navegacion,
    IDialogService dialogos) : BaseViewModel, IQueryAttributable
{
    private static readonly CultureInfo Colombia = new("es-CO");
    private int _id;
    private EventoServicio? _cierre;

    [ObservableProperty] private ServicioDetalle? servicio;
    [ObservableProperty] private string? error;
    [ObservableProperty] private EstadoServicio estado = EstadoServicio.Planeado;

    [ObservableProperty] private int etapaIndice;
    [ObservableProperty] private string etapaTitulo = string.Empty;
    [ObservableProperty] private string subtitulo = string.Empty;
    [ObservableProperty] private bool mostrarEtapas = true;
    [ObservableProperty] private string programado = string.Empty;
    [ObservableProperty] private string registrado = string.Empty;
    [ObservableProperty] private string auxiliaresTexto = string.Empty;
    [ObservableProperty] private string asignadosTitulo = string.Empty;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneDiferencia))]
    private string? diferencia;
    [ObservableProperty] private string? inicioReal;
    [ObservableProperty] private string? finReal;
    [ObservableProperty] private string? recargo;
    [ObservableProperty] private IReadOnlyList<string> recargoPorAuxiliar = [];
    [ObservableProperty] private bool tieneCierre;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneAccion))]
    private bool puedeConfirmar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneAccion))]
    private bool puedeAprobar;

    [ObservableProperty] private bool puedeAsignar;
    [ObservableProperty] private bool puedeCorregir;
    [ObservableProperty] private bool puedeFallido;
    [ObservableProperty] private bool puedeTransporte;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneAccion), nameof(TieneAvance))]
    private bool puedeIniciar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneAccion), nameof(TieneAvance))]
    private bool puedeCerrar;

    [ObservableProperty] private bool puedeCancelar;
    [ObservableProperty] private bool puedeReabrir;
    [ObservableProperty] private string textoIniciar = "Iniciar servicio";

    // " · Inició 7:42 am" para mostrar a qué hora inició cada auxiliar, desde que el servicio está en curso.
    private static string InicioDe(AuxiliarResumen a, ServicioDetalle s) =>
        s.Estado is EstadoServicio.Planeado or EstadoServicio.Asignado or EstadoServicio.Cancelado ? string.Empty
        : a.Inicio is { } inicio ? $" · Inició {inicio.ToLocalTime():h:mm tt}" : " · Sin iniciar";
    [ObservableProperty] private bool puedeEliminar;

    // Paneles en línea para modificar la programación y corregir el cierre.
    [ObservableProperty] private bool mostrarAsignacion;
    [ObservableProperty] private bool mostrarCorreccion;

    // Qué sigue en el servicio cuando la acción no le toca a quien lo está viendo.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneGuia))]
    private string? guia;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OpcionesTexto), nameof(OpcionesDiferencia), nameof(HayOpcionesDiferencia))]
    private IReadOnlyList<AuxiliarOpcion> opciones = [];

    // Programación en edición.
    [ObservableProperty] private DateTime fechaInicio = DateTime.Today;
    [ObservableProperty] private TimeSpan horaInicio;
    [ObservableProperty] private DateTime fechaFin = DateTime.Today;
    [ObservableProperty] private TimeSpan horaFin;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OpcionesTexto), nameof(OpcionesDiferencia), nameof(HayOpcionesDiferencia))]
    private string requeridos = "1";
    [ObservableProperty] private string? errorProgramacion;

    // Cierre en corrección.
    [ObservableProperty] private string actividades = string.Empty;
    [ObservableProperty] private string comentarios = string.Empty;
    [ObservableProperty] private DateTime fechaInicioReal = DateTime.Today;
    [ObservableProperty] private TimeSpan horaInicioReal;
    [ObservableProperty] private DateTime fechaFinReal = DateTime.Today;
    [ObservableProperty] private TimeSpan horaFinReal;
    [ObservableProperty] private bool generaRecargo;
    [ObservableProperty] private string? errorCorreccion;

    public bool TieneAvance => PuedeIniciar || PuedeCerrar;
    public bool TieneAccion => TieneAvance || PuedeConfirmar || PuedeAprobar;
    public bool TieneGuia => !string.IsNullOrEmpty(Guia);
    public bool TieneDiferencia => Diferencia is not null;
    public bool TieneTransportes => Transportes.Count > 0;
    public bool MostrarTransportes => TieneTransportes || PuedeTransporte;

    private int ElegidosEnPanel => Opciones.Count(o => o.Seleccionado);
    public string OpcionesTexto => int.TryParse(Requeridos, out var n) && n > 0 ? $"{ElegidosEnPanel} de {n} seleccionados" : $"{ElegidosEnPanel} seleccionados";
    public string? OpcionesDiferencia => int.TryParse(Requeridos, out var n) && n > 0 ? ServicioReglas.DiferenciaAsignados(n, ElegidosEnPanel) : null;
    public bool HayOpcionesDiferencia => OpcionesDiferencia is not null;

    public ObservableCollection<EventoItem> Eventos { get; } = [];
    public ObservableCollection<FotoItem> Fotos { get; } = [];

    // Registro fotográfico: visible cuando el servicio tiene fotos; cada una se abre en pantalla completa.
    [ObservableProperty] private bool tieneFotos;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayFotoAmpliada))]
    private FotoItem? fotoAmpliada;
    public bool HayFotoAmpliada => FotoAmpliada is not null;

    // Mapa con los puntos donde se capturó la ubicación en cada etapa.
    [ObservableProperty] private HtmlWebViewSource? mapa;
    [ObservableProperty] private bool tieneMapa;
    [ObservableProperty] private string mapaResumen = string.Empty;
    public ObservableCollection<TransporteItem> Transportes { get; } = [];

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var id))
            _id = Convert.ToInt32(id);
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        Error = null;

        var resultado = await api.ObtenerAsync(_id);
        var usuario = await auth.ObtenerSesionAsync();
        IsBusy = false;

        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        await MostrarAsync(resultado.Valor!, usuario);
    }

    private async Task MostrarAsync(ServicioDetalle s, UsuarioResponse? usuario)
    {
        Servicio = s;
        Estado = s.Estado;
        Subtitulo = $"Servicio #{s.Id} · {s.Cliente}";

        // Línea de 5 etapas: al aprobar quedan todas con check.
        EtapaIndice = s.Estado switch
        {
            EstadoServicio.Planeado => 0,
            EstadoServicio.Asignado => 1,
            EstadoServicio.EnCurso => 2,
            EstadoServicio.Cerrado => 3,
            EstadoServicio.Aprobado => 5,
            _ => 0
        };
        EtapaTitulo = s.Estado switch
        {
            EstadoServicio.Planeado => "Etapa 1 de 5: Planeado (borrador), falta confirmar la programación",
            EstadoServicio.Asignado => "Etapa 2 de 5: Asignado, falta iniciarlo",
            EstadoServicio.EnCurso => "Etapa 3 de 5: En curso, falta cerrarlo",
            EstadoServicio.Cerrado => "Etapa 4 de 5: Por aprobar, coordinación revisa el cierre",
            EstadoServicio.Aprobado => "Servicio aprobado",
            EstadoServicio.Fallido => "Servicio fallido: se viajó pero no se pudo hacer",
            _ => "Servicio cancelado"
        };

        MostrarEtapas = s.Estado is not (EstadoServicio.Cancelado or EstadoServicio.Fallido);
        Programado = $"{s.InicioProgramado.ToLocalTime():d MMM, h:mm tt} a {s.FinProgramado.ToLocalTime():d MMM, h:mm tt}";
        Registrado = $"{s.CreadoPor}, {s.CreadoEn.ToLocalTime():d MMM yyyy, h:mm tt}";

        AuxiliaresTexto = s.Auxiliares.Count == 0 ? "Sin auxiliar asignado"
            : string.Join("\n", s.Auxiliares.Select(a => (a.ExperticiaTexto is null ? a.Nombres : $"{a.Nombres} ({a.ExperticiaTexto})") + InicioDe(a, s)));
        AsignadosTitulo = $"Asignados: {s.Auxiliares.Count} de {s.AuxiliaresRequeridos} requeridos";
        // El aviso de faltantes es para quien asigna; al auxiliar no le sirve.
        Diferencia = usuario?.Rol.Tiene(Permiso.GestionarServicios) == true && s.Estado is EstadoServicio.Planeado or EstadoServicio.Asignado
            ? ServicioReglas.DiferenciaAsignados(s.AuxiliaresRequeridos, s.Auxiliares.Count) : null;

        TieneCierre = s.Estado is EstadoServicio.Cerrado or EstadoServicio.Aprobado;
        InicioReal = $"{s.InicioReal?.ToLocalTime():d MMM, h:mm tt}";
        FinReal = $"{s.FinReal?.ToLocalTime():d MMM, h:mm tt}";
        Recargo = s.Recargo is { } r
            ? (r.Valor is { } valor ? $"{r.Clase.Nombre()} · {valor.ToString("C0", Colombia)}" : $"{r.Clase.Nombre()} · {r.Horas:0.##} h según el salario de cada auxiliar")
            : s.GeneraRecargo == true ? "Marcado con recargo, pero en este horario no aplica ninguno" : "Sin recargo";
        RecargoPorAuxiliar = s.Recargo?.PorAuxiliar
            .Select(a => a.Clase is null ? $"{a.Nombres}: sin recargo en su horario"
                : $"{a.Nombres}: {(a.Clase is { } c ? $"{c.Nombre()} {a.Horas:0.##} h · " : "")}{(a.Valor is { } v ? v.ToString("C0", Colombia) : "sin salario registrado")}")
            .ToList() ?? [];

        var rol = usuario?.Rol ?? default;
        var esMio = usuario is not null && s.Auxiliares.Any(a => a.Id == usuario.Id);
        var gestiona = rol.Tiene(Permiso.GestionarServicios);
        var responsable = esMio || gestiona;

        PuedeAsignar = gestiona && s.Estado is EstadoServicio.Planeado or EstadoServicio.Asignado;
        PuedeConfirmar = gestiona && s.Estado == EstadoServicio.Planeado;
        PuedeAprobar = gestiona && s.Estado == EstadoServicio.Cerrado;
        PuedeCorregir = PuedeAprobar;
        PuedeCancelar = gestiona && !s.Estado.Terminado();
        PuedeEliminar = rol.Tiene(Permiso.Eliminar);
        PuedeReabrir = rol.Tiene(Permiso.ReabrirServicios) && s.Estado.Terminado();
        var miInicio = s.Auxiliares.FirstOrDefault(a => a.Id == usuario?.Id)?.Inicio;
        // Cada auxiliar marca su inicio: el que llega después de que otro lo inició también registra su hora.
        var faltaMiInicio = esMio && s.Estado == EstadoServicio.EnCurso && miInicio is null;
        PuedeIniciar = (responsable && s.Estado == EstadoServicio.Asignado)
            || (rol == Rol.Superadministrador && s.Estado == EstadoServicio.Planeado)
            || faltaMiInicio;
        TextoIniciar = faltaMiInicio ? "Marcar mi inicio" : "Iniciar servicio";
        PuedeFallido = responsable && s.Estado is EstadoServicio.Asignado or EstadoServicio.EnCurso;
        PuedeTransporte = responsable && s.Estado is EstadoServicio.Asignado or EstadoServicio.EnCurso or EstadoServicio.Cerrado or EstadoServicio.Fallido;
        PuedeCerrar = responsable && s.Estado == EstadoServicio.EnCurso;
        MostrarAsignacion = false;
        MostrarCorreccion = false;
        Guia = s.Estado switch
        {
            EstadoServicio.Planeado when gestiona => "Está en borrador: el auxiliar no lo ve. Confirma la programación para avisarle.",
            EstadoServicio.Asignado when !esMio => $"Puedes iniciarlo tú o esperar a que lo haga el auxiliar. Se capturará la ubicación de quien lo inicie.",
            EstadoServicio.EnCurso when faltaMiInicio => "Otro auxiliar ya inició el servicio. Cuando llegues, marca tu inicio para registrar tu hora.",
            EstadoServicio.EnCurso when s.Auxiliares.Count == 0 => "Al terminar, cierra el servicio. Se capturará tu ubicación.",
            EstadoServicio.EnCurso when !esMio => "Puedes cerrarlo tú o esperar a que lo haga el auxiliar. Se capturará la ubicación de quien lo cierre.",
            EstadoServicio.Asignado => "Cuando llegues al lugar, inicia el servicio. Si tomas taxi o carro de plataforma, registra el transporte.",
            EstadoServicio.EnCurso => "Al terminar, cierra el servicio. Se capturará tu ubicación.",
            EstadoServicio.Cerrado when gestiona => "Revisa el cierre. Si encuentras errores, corrígelos y luego aprueba.",
            EstadoServicio.Cerrado => "Planeación está revisando el cierre.",
            _ => null
        };

        Eventos.Clear();
        for (var i = 0; i < s.Eventos.Count; i++)
            Eventos.Add(new EventoItem(s.Eventos[i], i == s.Eventos.Count - 1));

        Transportes.Clear();
        foreach (var t in s.Transportes)
        {
            var foto = await api.DescargarTransporteAsync(s.Id, t.Id);
            Transportes.Add(new TransporteItem(t, foto.Valor));
        }
        OnPropertyChanged(nameof(TieneTransportes));
        OnPropertyChanged(nameof(MostrarTransportes));

        // Solo el lugar donde se cerró el servicio y se enviaron las fotos.
        _cierre = s.Eventos.FirstOrDefault(e => e.Etapa == EstadoServicio.Cerrado && e.Ubicacion is not null);
        TieneMapa = _cierre is not null;
        Mapa = _cierre is null ? null : new HtmlWebViewSource { Html = MapaHtml.Crear([_cierre]) };
        MapaResumen = _cierre is null ? string.Empty : $"Cerrado por {_cierre.Usuario} el {_cierre.Fecha.ToLocalTime():d MMM, h:mm tt}.";

        Fotos.Clear();
        foreach (var foto in s.Fotos)
        {
            var descarga = await api.DescargarFotoAsync(s.Id, foto);
            if (descarga.Exito)
                Fotos.Add(new FotoItem(descarga.Valor!, Fotos.Count));
        }
        TieneFotos = Fotos.Count > 0;
    }

    [RelayCommand]
    private void AmpliarFoto(FotoItem foto) => FotoAmpliada = foto;

    [RelayCommand]
    private void CerrarFoto() => FotoAmpliada = null;

    // Abre en la app de mapas el lugar donde se cerró el servicio.
    [RelayCommand]
    private Task AbrirMapaAsync() =>
        _cierre is null ? Task.CompletedTask : dispositivo.AbrirMapaAsync(_cierre.Ubicacion!, "Lugar de cierre del servicio");

    [RelayCommand]
    private Task VolverAsync() => navegacion.VolverAsync();

    [RelayCommand]
    private Task RefrescarAsync() => RefrescarConAsync(CargarAsync);

    [RelayCommand]
    private async Task AlternarAsignacionAsync()
    {
        if (MostrarAsignacion)
        {
            MostrarAsignacion = false;
            return;
        }

        if (Servicio is not { } actual) return;
        var lista = await api.ObtenerAuxiliaresAsync(actual.InicioProgramado, actual.FinProgramado, _id);
        if (!lista.Exito || Servicio is not { } s)
        {
            Error = lista.Error;
            return;
        }

        var actuales = s.Auxiliares.Select(a => a.Id).ToHashSet();
        Opciones = lista.Valor!.Select(a => new AuxiliarOpcion(a, actuales.Contains(a.Id))).ToList();
        foreach (var opcion in Opciones)
            opcion.PropertyChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(OpcionesTexto));
                OnPropertyChanged(nameof(OpcionesDiferencia));
                OnPropertyChanged(nameof(HayOpcionesDiferencia));
            };

        var inicio = s.InicioProgramado.ToLocalTime();
        var fin = s.FinProgramado.ToLocalTime();
        FechaInicio = inicio.Date;
        HoraInicio = inicio.TimeOfDay;
        FechaFin = fin.Date;
        HoraFin = fin.TimeOfDay;
        Requeridos = s.AuxiliaresRequeridos.ToString();
        ErrorProgramacion = null;
        MostrarAsignacion = true;
    }

    // Si cambian el horario en el panel, se vuelve a revisar quién queda ocupado (con una pausa corta para no consultar en cada ajuste).
    private CancellationTokenSource? _pausaDisponibilidad;

    partial void OnFechaInicioChanged(DateTime value) => _ = RevisarOcupadosAsync();
    partial void OnHoraInicioChanged(TimeSpan value) => _ = RevisarOcupadosAsync();
    partial void OnFechaFinChanged(DateTime value) => _ = RevisarOcupadosAsync();
    partial void OnHoraFinChanged(TimeSpan value) => _ = RevisarOcupadosAsync();

    private async Task RevisarOcupadosAsync()
    {
        if (!MostrarAsignacion || Opciones.Count == 0) return;

        _pausaDisponibilidad?.Cancel();
        var pausa = _pausaDisponibilidad = new CancellationTokenSource();
        try
        {
            await Task.Delay(400, pausa.Token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        var inicio = new DateTimeOffset(FechaInicio.Date + HoraInicio);
        var fin = new DateTimeOffset(FechaFin.Date + HoraFin);
        if (fin <= inicio) return;

        var consulta = await api.ObtenerAuxiliaresAsync(inicio, fin, _id);
        if (consulta.Exito && !pausa.IsCancellationRequested)
            Opciones.AplicarOcupados(consulta.Valor!);
    }

    [RelayCommand]
    private async Task GuardarAsignacionAsync()
    {
        var inicio = new DateTimeOffset(FechaInicio.Date + HoraInicio);
        var fin = new DateTimeOffset(FechaFin.Date + HoraFin);
        var n = int.TryParse(Requeridos, out var leidos) ? leidos : 0;
        ErrorProgramacion = ServicioReglas.ValidarHorario(inicio, fin) ?? ServicioReglas.ValidarRequeridos(n);
        if (ErrorProgramacion is not null) return;

        var ids = Opciones.Where(o => o.Seleccionado).Select(o => o.Id).ToList();
        if (Estado == EstadoServicio.Asignado && ids.Count == 0 &&
            !await dialogos.ConfirmarAsync("Quitar auxiliares", "Sin auxiliares el servicio vuelve a borrador y deberás confirmarlo de nuevo.", "Continuar", "Volver"))
            return;

        await AplicarAsync(api.ProgramarAsync(_id, new ProgramacionRequest(inicio, fin, n, ids)));
    }

    [RelayCommand]
    private async Task ConfirmarAsync()
    {
        if (Servicio is not { } s) return;
        if (s.Auxiliares.Count == 0)
        {
            Error = "Asigna al menos un auxiliar para confirmar la programación.";
            return;
        }

        var aviso = Diferencia is null
            ? "Los auxiliares asignados recibirán un aviso. Se capturará tu ubicación."
            : $"{Diferencia} Puedes confirmar así y completar la asignación después. Los asignados recibirán un aviso y se capturará tu ubicación.";
        if (!await dialogos.ConfirmarAsync("Confirmar programación", aviso, "Confirmar", "Volver"))
            return;

        Error = null;
        var ubicacion = await dispositivo.ObtenerUbicacionAsync();
        if (!ubicacion.Exito)
        {
            Error = ubicacion.Error;
            return;
        }

        await AplicarAsync(api.ConfirmarAsync(_id, ubicacion.Valor!));
    }

    // Queda registrado dónde estaba quien inició el servicio.
    [RelayCommand]
    private async Task IniciarAsync()
    {
        Error = null;
        var ubicacion = await dispositivo.ObtenerUbicacionAsync();
        if (!ubicacion.Exito)
        {
            Error = ubicacion.Error;
            return;
        }

        await AplicarAsync(api.IniciarAsync(_id, ubicacion.Valor!));
    }

    // Se viajó a hacer el servicio pero no se pudo hacer.
    [RelayCommand]
    private async Task FallidoAsync()
    {
        var motivo = await dialogos.PedirTextoAsync("Servicio fallido", "¿Por qué no se pudo hacer el servicio? Se capturará tu ubicación.", "Marcar fallido", ServicioReglas.MotivoMaxLongitud);
        if (string.IsNullOrWhiteSpace(motivo)) return;

        Error = null;
        var ubicacion = await dispositivo.ObtenerUbicacionAsync();
        if (!ubicacion.Exito)
        {
            Error = ubicacion.Error;
            return;
        }

        await AplicarAsync(api.FallidoAsync(_id, new FallidoRequest(motivo.Trim(), ubicacion.Valor!)));
    }

    // Evidencia de taxi o carro de plataforma: medio, valor y foto del recibo o pantallazo.
    [RelayCommand]
    private async Task AgregarTransporteAsync()
    {
        var medios = Enum.GetValues<MedioTransporte>();
        var elegido = await dialogos.ElegirAsync("¿En qué te transportaste?", medios.Select(m => m.Nombre()).ToArray());
        if (elegido is null) return;
        var medio = medios.First(m => m.Nombre() == elegido);

        var texto = await dialogos.PedirTextoAsync("Valor del transporte", "Escribe el valor pagado, sin puntos.", "Siguiente", 9);
        if (string.IsNullOrWhiteSpace(texto)) return;
        if (!decimal.TryParse(texto.Replace(".", "").Replace(",", "").Replace("$", "").Trim(), out var valor) || valor <= 0)
        {
            Error = "Escribe un valor válido para el transporte.";
            return;
        }

        var foto = await dispositivo.ObtenerFotoAsync();
        if (foto is null) return;

        await AplicarAsync(api.SubirTransporteAsync(_id, medio, valor, foto));
    }


    [RelayCommand]
    private Task CerrarAsync() => navegacion.IrAAsync($"{Rutas.CerrarServicio}?id={_id}");

    [RelayCommand]
    private void AlternarCorreccion()
    {
        if (MostrarCorreccion || Servicio is not { } s)
        {
            MostrarCorreccion = false;
            return;
        }

        Actividades = s.Actividades ?? string.Empty;
        Comentarios = s.Comentarios ?? string.Empty;
        var inicio = (s.InicioReal ?? s.InicioProgramado).ToLocalTime();
        var fin = (s.FinReal ?? s.FinProgramado).ToLocalTime();
        FechaInicioReal = inicio.Date;
        HoraInicioReal = new TimeSpan(inicio.Hour, inicio.Minute, 0);
        FechaFinReal = fin.Date;
        HoraFinReal = new TimeSpan(fin.Hour, fin.Minute, 0);
        GeneraRecargo = s.GeneraRecargo == true;
        ErrorCorreccion = null;
        MostrarCorreccion = true;
    }

    [RelayCommand]
    private async Task GuardarCorreccionAsync()
    {
        var inicio = new DateTimeOffset(FechaInicioReal.Date + HoraInicioReal);
        var fin = new DateTimeOffset(FechaFinReal.Date + HoraFinReal);
        ErrorCorreccion = ServicioReglas.ValidarTexto(Actividades, "las actividades desempeñadas")
            ?? ServicioReglas.ValidarTexto(Comentarios, "los comentarios")
            ?? ServicioReglas.ValidarHorario(inicio, fin);
        if (ErrorCorreccion is not null) return;

        await AplicarAsync(api.CorregirCierreAsync(_id, new CorregirCierreRequest(Actividades.Trim(), Comentarios.Trim(), inicio, fin, GeneraRecargo)));
    }

    [RelayCommand]
    private async Task AprobarAsync()
    {
        if (!await dialogos.ConfirmarAsync("Aprobar servicio", "Después de aprobarlo ya no se podrá corregir el cierre.", "Aprobar", "Volver"))
            return;

        await AplicarAsync(api.AprobarAsync(_id));
    }

    // Superadministrador: cerrado o aprobado vuelve a "En curso" para cerrarlo otra vez; fallido o cancelado vuelve a programado.
    [RelayCommand]
    private async Task ReabrirAsync()
    {
        var motivo = await dialogos.PedirTextoAsync("Reabrir servicio",
            "El servicio vuelve a quedar abierto para corregirlo y cerrarlo de nuevo. Queda en el historial. Escribe el motivo.",
            "Reabrir", ServicioReglas.MotivoMaxLongitud);
        if (string.IsNullOrWhiteSpace(motivo)) return;

        await AplicarAsync(api.ReabrirAsync(_id, motivo.Trim()));
    }

    [RelayCommand]
    private async Task CancelarAsync()
    {
        var motivo = await dialogos.PedirTextoAsync("Cancelar servicio", "Esta acción no se puede deshacer. Escribe el motivo.", "Cancelar servicio", ServicioReglas.MotivoMaxLongitud);
        if (string.IsNullOrWhiteSpace(motivo)) return;

        await AplicarAsync(api.CancelarAsync(_id, motivo.Trim()));
    }

    [RelayCommand]
    private async Task EliminarAsync()
    {
        if (!await dialogos.ConfirmarAsync("Eliminar servicio", $"¿Eliminar el servicio #{_id} con su historial, fotos y transportes? Esta acción no se puede deshacer.", "Eliminar", "Volver"))
            return;

        Error = null;
        var resultado = await api.EliminarAsync(_id);
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        await navegacion.VolverAsync();
    }

    [RelayCommand]
    private Task VerUbicacionAsync(EventoItem evento) =>
        evento.Ubicacion is null ? Task.CompletedTask : dispositivo.AbrirMapaAsync(evento.Ubicacion, evento.Titulo);

    private async Task AplicarAsync(Task<Resultado<ServicioDetalle>> accion)
    {
        Error = null;
        var resultado = await accion;
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        await MostrarAsync(resultado.Valor!, await auth.ObtenerSesionAsync());
    }
}
