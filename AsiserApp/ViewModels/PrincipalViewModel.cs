using AsiserApp.Services;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

public enum Seccion
{
    Usuarios,
    Clientes,
    Registro,
    Calendario,
    Servicios,
    Recargos,
    Perfil
}

// Sección de la barra inferior: carga sus datos cada vez que se muestra.
public abstract partial class SeccionViewModel : BaseViewModel
{
    [ObservableProperty]
    private string? error;

    public abstract Task CargarAsync();

    [RelayCommand]
    private Task ReintentarAsync() => CargarAsync();

    [RelayCommand]
    private Task RefrescarAsync() => RefrescarConAsync(CargarAsync);
}

public partial class PrincipalViewModel(
    IAuthService auth,
    IServiciosApi api,
    INavigationService navegacion,
    CalendarioViewModel calendario,
    ServiciosViewModel servicios,
    RegistroServicioViewModel registro,
    UsuariosViewModel usuarios,
    ClientesViewModel clientes,
    RecargosViewModel recargos,
    PerfilViewModel perfil,
    VigilanteAvisos vigilante) : BaseViewModel
{
    private bool _suscrito;
    private CancellationTokenSource? _ocultarFlotante;

    // Aviso flotante: aparece arriba cuando llega uno nuevo y se oculta solo.
    [ObservableProperty] private bool flotanteVisible;
    [ObservableProperty] private string flotanteTitulo = string.Empty;
    [ObservableProperty] private string flotanteMensaje = string.Empty;
    [ObservableProperty] private Models.AvisoEstilo flotanteEstilo = Models.AvisoEstilo.De(string.Empty);
    private NotificacionItem? _flotante;

    public CalendarioViewModel Calendario { get; } = calendario;
    public ServiciosViewModel Servicios { get; } = servicios;
    public RegistroServicioViewModel Registro { get; } = registro;
    public UsuariosViewModel Usuarios { get; } = usuarios;
    public ClientesViewModel Clientes { get; } = clientes;
    public RecargosViewModel Recargos { get; } = recargos;
    public PerfilViewModel Perfil { get; } = perfil;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsUsuarios), nameof(EsClientes), nameof(EsDirectorio), nameof(EsRegistro), nameof(EsCalendario), nameof(EsServicios), nameof(EsListaServicios), nameof(EsRecargos), nameof(EsPerfil))]
    private Seccion seccion = Seccion.Calendario;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ServiciosALaIzquierda), nameof(ServiciosALaDerecha))]
    private bool puedeRegistrar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ServiciosALaIzquierda), nameof(ServiciosALaDerecha))]
    private bool puedeGestionarUsuarios;

    // Sin opciones de gestión, Servicios equilibra la barra quedando al lado izquierdo del calendario.
    public bool ServiciosALaIzquierda => !PuedeRegistrar && !PuedeGestionarUsuarios;
    public bool ServiciosALaDerecha => !ServiciosALaIzquierda;

    // Avisos sin leer para la campana del encabezado.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayAvisos), nameof(AvisosTexto))]
    private int avisosPendientes;

    public bool HayAvisos => AvisosPendientes > 0;
    public string AvisosTexto => AvisosPendientes > 9 ? "9+" : AvisosPendientes.ToString();

    public bool EsUsuarios => Seccion == Seccion.Usuarios;
    public bool EsClientes => Seccion == Seccion.Clientes;

    // Usuarios y Clientes comparten el botón de la barra; se cambia entre ellos con las pestañas del encabezado.
    public bool EsDirectorio => EsUsuarios || EsClientes;
    public bool EsRegistro => Seccion == Seccion.Registro;
    public bool EsCalendario => Seccion == Seccion.Calendario;
    // Servicios y Recargos comparten el botón de la barra, igual que Usuarios y Clientes.
    public bool EsServicios => EsListaServicios || EsRecargos;
    public bool EsListaServicios => Seccion == Seccion.Servicios;
    public bool EsRecargos => Seccion == Seccion.Recargos;
    public bool EsPerfil => Seccion == Seccion.Perfil;

    [RelayCommand]
    private async Task CargarAsync()
    {
        var usuario = await auth.ActualizarSesionAsync();
        if (usuario is null)
        {
            await navegacion.IrAAsync(Rutas.Login, false);
            return;
        }

        PuedeRegistrar = usuario.Rol.Tiene(Permiso.RegistrarServicios);
        PuedeGestionarUsuarios = usuario.Rol.Tiene(Permiso.GestionarUsuarios);
        Calendario.PuedeRegistrar = PuedeRegistrar;
        Calendario.RegistrarEnDia = RegistrarEnDiaAsync;
        Usuarios.CambiarModulo = IrAsync;
        Clientes.CambiarModulo = IrAsync;
        Servicios.CambiarModulo = IrAsync;
        Recargos.CambiarModulo = IrAsync;

        // Si cambió el rol y esta sección ya no aplica, se vuelve al calendario.
        if ((EsDirectorio && !PuedeGestionarUsuarios) || (EsRegistro && !PuedeRegistrar))
            Seccion = Seccion.Calendario;

        if (!_suscrito)
        {
            _suscrito = true;
            vigilante.NuevoAviso += MostrarFlotante;
            vigilante.Pendientes += n => AvisosPendientes = n;
            AvisoPendiente.Llego += () => MainThread.BeginInvokeOnMainThread(() => _ = AbrirPendienteAsync());
        }
        vigilante.Iniciar();

        await Task.WhenAll(SeccionActual().CargarAsync(), ContarAvisosAsync());
        await AbrirPendienteAsync();
    }

    // Se tocó una notificación del teléfono: se marca leída y se abre su servicio.
    private async Task AbrirPendienteAsync()
    {
        if (AvisoPendiente.Abrir is not { } pendiente || await auth.ObtenerSesionAsync() is null) return;
        AvisoPendiente.Abrir = null;
        await api.MarcarAvisoAsync(pendiente.AvisoId);
        if (pendiente.ServicioId is { } id)
            await navegacion.IrAAsync($"{Rutas.Servicio}?id={id}");
        else
            await navegacion.IrAAsync(Rutas.Avisos);
    }

    private void MostrarFlotante(NotificacionItem aviso)
    {
        _flotante = aviso;
        FlotanteTitulo = aviso.Titulo;
        FlotanteMensaje = aviso.Mensaje;
        FlotanteEstilo = Models.AvisoEstilo.De(aviso.Titulo);
        FlotanteVisible = true;

        _ocultarFlotante?.Cancel();
        var espera = _ocultarFlotante = new CancellationTokenSource();
        _ = Task.Delay(TimeSpan.FromSeconds(6), espera.Token).ContinueWith(t =>
        {
            if (!t.IsCanceled) MainThread.BeginInvokeOnMainThread(() => FlotanteVisible = false);
        }, TaskScheduler.Default);
    }

    [RelayCommand]
    private void CerrarFlotante()
    {
        _ocultarFlotante?.Cancel();
        FlotanteVisible = false;
    }

    [RelayCommand]
    private async Task AbrirFlotanteAsync()
    {
        CerrarFlotante();
        if (_flotante is not { } aviso) return;
        await api.MarcarAvisoAsync(aviso.Id);
        await (aviso.ServicioId is { } id ? navegacion.IrAAsync($"{Rutas.Servicio}?id={id}") : navegacion.IrAAsync(Rutas.Avisos));
    }

    [RelayCommand]
    private async Task IrAsync(Seccion destino)
    {
        if (destino == Seccion) return;
        Seccion = destino;
        await Task.WhenAll(SeccionActual().CargarAsync(), ContarAvisosAsync());
    }

    [RelayCommand]
    private Task AbrirAvisosAsync() => navegacion.IrAAsync(Rutas.Avisos);

    private async Task ContarAvisosAsync()
    {
        var resultado = await api.ContarAvisosAsync();
        if (resultado.Exito) AvisosPendientes = resultado.Valor;
    }

    private Task RegistrarEnDiaAsync(DateTime dia)
    {
        Registro.UsarFecha(dia);
        return IrAsync(Seccion.Registro);
    }

    private SeccionViewModel SeccionActual() => Seccion switch
    {
        Seccion.Usuarios => Usuarios,
        Seccion.Clientes => Clientes,
        Seccion.Registro => Registro,
        Seccion.Servicios => Servicios,
        Seccion.Recargos => Recargos,
        Seccion.Perfil => Perfil,
        _ => Calendario
    };
}
