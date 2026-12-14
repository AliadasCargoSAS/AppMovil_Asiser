using System.Collections.ObjectModel;
using AsiserApp.Models;
using AsiserApp.Services;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using AsiserApp.Shared.Usuarios;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

// Trae todo el personal una vez y filtra en el celular: la búsqueda y los filtros responden al instante.
public partial class UsuariosViewModel(IUsuariosApi api, INavigationService navegacion) : SeccionViewModel
{
    private const int Todos = 0;
    private const int EstadoActivos = 1, EstadoInactivos = 2, EstadoSinCedula = 3;
    private const int SinFechaIngreso = 4;

    private List<UsuarioDetalle> _todos = [];
    private bool _armando;

    [ObservableProperty] private string buscar = string.Empty;
    [ObservableProperty] private string totalTexto = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBotonFiltros))]
    private bool mostrarFiltros;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoBotonFiltros), nameof(HayFiltros))]
    private int filtrosActivos;

    // Opciones de cada filtro; la primera siempre es "Todos".
    public IReadOnlyList<CatalogoItem> Estados { get; } =
        [new(Todos, "Todos"), new(EstadoActivos, "Activos"), new(EstadoInactivos, "Inactivos"), new(EstadoSinCedula, "Sin cédula real")];

    public IReadOnlyList<CatalogoItem> Experticias { get; } =
        [new(Todos, "Todas"), new((int)Experticia.Principiante, "Principiante"), new((int)Experticia.Competente, "Competente"),
         new((int)Experticia.Experto, "Experto"), new(SinFechaIngreso, "Sin fecha de ingreso")];

    [ObservableProperty] private IReadOnlyList<CatalogoItem> sedes = [];
    [ObservableProperty] private IReadOnlyList<CatalogoItem> areas = [];
    [ObservableProperty] private IReadOnlyList<CatalogoItem> cargos = [];
    [ObservableProperty] private IReadOnlyList<CatalogoItem> ciudades = [];

    [ObservableProperty] private CatalogoItem? estado;
    [ObservableProperty] private CatalogoItem? experticiaElegida;
    [ObservableProperty] private CatalogoItem? sede;
    [ObservableProperty] private CatalogoItem? area;
    [ObservableProperty] private CatalogoItem? cargo;
    [ObservableProperty] private CatalogoItem? ciudad;

    public IReadOnlyList<FiltroUsuario> Filtros { get; } =
    [
        new("Todos", null) { Seleccionado = true },
        new("Superadmin", Rol.Superadministrador),
        new("Control", Rol.Control),
        new("Planeación", Rol.Planeacion),
        new("Operativos", Rol.Operativo)
    ];

    public ObservableCollection<UsuarioDetalle> Items { get; } = [];

    public string TextoBotonFiltros => (MostrarFiltros ? "Ocultar filtros" : "Más filtros") + (FiltrosActivos > 0 ? $" ({FiltrosActivos})" : "");
    public bool HayFiltros => FiltrosActivos > 0;

    public override async Task CargarAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        Error = null;

        var resultado = await api.ListarAsync(null, null, null);
        IsBusy = false;

        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        _todos = [.. resultado.Valor!.Items];
        ArmarOpciones();
        Aplicar();
    }

    // Sede, área, cargo y ciudad salen de los datos reales; se conserva lo que estaba elegido.
    private void ArmarOpciones()
    {
        _armando = true;
        Estado = Mantener(Estados, Estado);
        ExperticiaElegida = Mantener(Experticias, ExperticiaElegida);
        Sedes = Distintos(u => u.Sede, "Todas");
        Areas = Distintos(u => u.Area, "Todas");
        Cargos = Distintos(u => u.Cargo, "Todos");
        Ciudades = Distintos(u => u.Ciudad, "Todas");
        Sede = Mantener(Sedes, Sede);
        Area = Mantener(Areas, Area);
        Cargo = Mantener(Cargos, Cargo);
        Ciudad = Mantener(Ciudades, Ciudad);
        _armando = false;
    }

    private IReadOnlyList<CatalogoItem> Distintos(Func<UsuarioDetalle, string?> campo, string todos) =>
    [
        new(Todos, todos),
        .. _todos.Select(campo).Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim())
            .Distinct(StringComparer.CurrentCultureIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase)
            .Select((v, i) => new CatalogoItem(i + 1, v))
    ];

    private static CatalogoItem Mantener(IReadOnlyList<CatalogoItem> opciones, CatalogoItem? actual) =>
        opciones.FirstOrDefault(o => actual is not null && o.Nombre == actual.Nombre) ?? opciones[0];

    private void Aplicar()
    {
        if (_armando) return;

        var rol = Filtros.First(f => f.Seleccionado).Rol;
        var consulta = Busqueda.Normalizar(Buscar);
        var hoy = DateOnly.FromDateTime(DateTime.Now);

        // Lo que pasa todos los filtros menos el de rol, para mostrar cuántos hay de cada rol.
        var coinciden = _todos.Where(u =>
            Busqueda.Coincide(consulta, Busqueda.Normalizar($"{u.Nombres} {u.Cedula} {u.Cargo} {u.Area} {u.Sede} {u.Ciudad}")) &&
            CumpleEstado(u) &&
            CumpleExperticia(u, hoy) &&
            Igual(Sede, u.Sede) && Igual(Area, u.Area) && Igual(Cargo, u.Cargo) && Igual(Ciudad, u.Ciudad)).ToList();

        foreach (var filtro in Filtros)
            filtro.Texto = $"{filtro.Nombre} ({(filtro.Rol is null ? coinciden.Count : coinciden.Count(u => u.Rol == filtro.Rol))})";

        var visibles = rol is null ? coinciden : coinciden.Where(u => u.Rol == rol).ToList();
        Items.Clear();
        foreach (var usuario in visibles)
            Items.Add(usuario);

        FiltrosActivos = new[] { Estado, ExperticiaElegida, Sede, Area, Cargo, Ciudad }.Count(f => f is { Id: not Todos });
        TotalTexto = visibles.Count == _todos.Count
            ? (_todos.Count == 1 ? "1 usuario" : $"{_todos.Count} usuarios")
            : $"{visibles.Count} de {_todos.Count} usuarios";
    }

    private bool CumpleEstado(UsuarioDetalle u) => Estado?.Id switch
    {
        EstadoActivos => u.Activo,
        EstadoInactivos => !u.Activo,
        EstadoSinCedula => u.CedulaProvisional,
        _ => true
    };

    private bool CumpleExperticia(UsuarioDetalle u, DateOnly hoy)
    {
        if (ExperticiaElegida is null or { Id: Todos }) return true;
        var nivel = UsuarioReglas.ExperticiaDe(u.FechaIngreso, hoy);
        return ExperticiaElegida.Id == SinFechaIngreso ? nivel is null : nivel is { } n && (int)n == ExperticiaElegida.Id;
    }

    private static bool Igual(CatalogoItem? filtro, string? valor) =>
        filtro is null or { Id: Todos } || string.Equals(filtro.Nombre, valor?.Trim(), StringComparison.CurrentCultureIgnoreCase);

    partial void OnBuscarChanged(string value) => Aplicar();
    partial void OnEstadoChanged(CatalogoItem? value) => Aplicar();
    partial void OnExperticiaElegidaChanged(CatalogoItem? value) => Aplicar();
    partial void OnSedeChanged(CatalogoItem? value) => Aplicar();
    partial void OnAreaChanged(CatalogoItem? value) => Aplicar();
    partial void OnCargoChanged(CatalogoItem? value) => Aplicar();
    partial void OnCiudadChanged(CatalogoItem? value) => Aplicar();

    [RelayCommand]
    private void BuscarUsuarios() => Aplicar();

    [RelayCommand]
    private void LimpiarBusqueda() => Buscar = string.Empty;

    [RelayCommand]
    private void AlternarFiltros() => MostrarFiltros = !MostrarFiltros;

    /// <summary>Lo asigna la pantalla principal para cambiar entre Usuarios y Clientes.</summary>
    public Func<Seccion, Task>? CambiarModulo { get; set; }

    [RelayCommand]
    private Task VerClientesAsync() => CambiarModulo?.Invoke(Seccion.Clientes) ?? Task.CompletedTask;

    [RelayCommand]
    private void LimpiarFiltros()
    {
        _armando = true;
        Estado = Estados[0];
        ExperticiaElegida = Experticias[0];
        Sede = Sedes.FirstOrDefault();
        Area = Areas.FirstOrDefault();
        Cargo = Cargos.FirstOrDefault();
        Ciudad = Ciudades.FirstOrDefault();
        _armando = false;
        Aplicar();
    }

    [RelayCommand]
    private void Filtrar(FiltroUsuario filtro)
    {
        foreach (var opcion in Filtros)
            opcion.Seleccionado = opcion == filtro;
        Aplicar();
    }

    [RelayCommand]
    private Task NuevoAsync() => navegacion.IrAAsync(Rutas.Usuario);

    [RelayCommand]
    private Task AbrirAsync(UsuarioDetalle usuario) => navegacion.IrAAsync($"{Rutas.Usuario}?id={usuario.Id}");
}

public partial class UsuarioEditarViewModel(IUsuariosApi api, IServiciosApi servicios, IAuthService auth, INavigationService navegacion, IDialogService dialogos) : BaseViewModel, IQueryAttributable
{
    private int? _id;
    private bool _cargado;

    [ObservableProperty] private string tituloPagina = "Nuevo usuario";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsEdicion))]
    private bool esNuevo = true;
    [ObservableProperty] private string nombres = string.Empty;
    [ObservableProperty] private string cedula = string.Empty;
    [ObservableProperty] private string clave = string.Empty;
    [ObservableProperty] private bool activo = true;
    [ObservableProperty] private string ayudaClave = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PermisosRol), nameof(EsAuxiliar), nameof(PideNomina))]
    private CatalogoItem? rolElegido;

    // Datos laborales: obligatorios para auxiliares, opcionales para los demás.
    private bool _tieneIngreso;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ExperticiaTexto))]
    private DateTime fechaIngreso = DateTime.Today;
    [ObservableProperty] private string area = string.Empty;
    [ObservableProperty] private string cargo = string.Empty;
    [ObservableProperty] private string ciudad = string.Empty;

    // El administrador puede corregir la cédula, por ejemplo la provisional del personal cargado sin ella.
    [ObservableProperty] private bool puedeEditarCedula = true;
    [ObservableProperty] private string ayudaCedula = string.Empty;
    [ObservableProperty] private string salario = string.Empty;
    [ObservableProperty] private CatalogoItem? sede;
    [ObservableProperty] private IReadOnlyList<CatalogoItem> sedes = [];
    [ObservableProperty] private string? errorFechaIngreso;
    [ObservableProperty] private string? errorSalario;
    [ObservableProperty] private string? errorSede;

    [ObservableProperty] private string? errorNombres;
    [ObservableProperty] private string? errorCedula;
    [ObservableProperty] private string? errorClave;
    [ObservableProperty] private string? errorRol;
    [ObservableProperty] private string? error;
    [ObservableProperty] private IReadOnlyList<CatalogoItem> roles = [];
    [ObservableProperty] private bool puedeEliminar;

    // Se puede ver a alguien de nivel superior, pero no modificarlo.
    [ObservableProperty] private string avisoSoloLectura = string.Empty;

    // Fecha de ingreso y salario: solo Control y el superadministrador los ven y editan.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PideNomina), nameof(AyudaLaboral))]
    private bool puedeEditarNomina;

    public bool PideNomina => PuedeEditarNomina && EsAuxiliar;
    public string AyudaLaboral => PuedeEditarNomina
        ? "Para operativos son obligatorios la fecha de ingreso, el salario y la sede."
        : "Para operativos es obligatoria la sede. La fecha de ingreso y el salario los registra Control.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SoloLectura))]
    private bool editable = true;

    public bool SoloLectura => !Editable;
    public bool EsEdicion => !EsNuevo;

    public IReadOnlyList<string> PermisosRol => RolElegido is null ? [] : Permisos.Descripciones((Rol)RolElegido.Id);
    public bool EsAuxiliar => RolElegido?.Id == (int)Rol.Operativo;
    public string ExperticiaTexto => UsuarioReglas.ExperticiaDe(DateOnly.FromDateTime(FechaIngreso), Hoy) is { } e
        ? $"Experticia: {e.Nombre()}" : string.Empty;

    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Now);

    partial void OnFechaIngresoChanged(DateTime value) => _tieneIngreso = true;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var id))
            _id = Convert.ToInt32(id);
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        if (_cargado) return;
        _cargado = true;

        var miRol = (await auth.ObtenerSesionAsync())?.Rol ?? Rol.Operativo;
        var esAdministrador = miRol == Rol.Superadministrador;
        PuedeEditarNomina = miRol.Tiene(Permiso.EditarNomina);

        var catalogos = await servicios.ObtenerCatalogosAsync();
        if (catalogos.Exito)
            Sedes = catalogos.Valor!.Sedes;
        else
            Error = catalogos.Error;

        if (_id is null)
        {
            Roles = RolesDisponibles(miRol);
            RolElegido = Roles.First(r => r.Id == (int)Rol.Operativo);
            AyudaClave = "Clave inicial que la persona usará para ingresar.";
            return;
        }

        EsNuevo = false;
        TituloPagina = "Editar usuario";
        AyudaClave = "Déjala vacía para conservar la clave actual.";

        var resultado = await api.ObtenerAsync(_id.Value);
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            _cargado = false;
            return;
        }

        var usuario = resultado.Valor!;
        Nombres = usuario.Nombres;
        Cedula = usuario.Cedula;
        Activo = usuario.Activo;
        Area = usuario.Area ?? string.Empty;
        Cargo = usuario.Cargo ?? string.Empty;
        Ciudad = usuario.Ciudad ?? string.Empty;
        PuedeEditarCedula = esAdministrador;
        AyudaCedula = usuario.CedulaProvisional
            ? "Esta persona se cargó sin cédula. Escribe la real: será su usuario y su clave inicial, y ya podrás activarla."
            : esAdministrador
                ? "Si cambias la cédula y dejas la clave vacía, la clave pasa a ser la nueva cédula."
                : "Solo el superadministrador puede cambiar la cédula.";
        if (usuario.CedulaProvisional) Cedula = string.Empty;
        if (usuario.FechaIngreso is { } ingreso) FechaIngreso = ingreso.ToDateTime(TimeOnly.MinValue);
        _tieneIngreso = usuario.FechaIngreso is not null;
        Salario = usuario.Salario is { } valor ? valor.ToString("0") : string.Empty;
        Sede = Sedes.FirstOrDefault(s => s.Id == usuario.SedeId);
        Editable = miRol.PuedeAdministrar(usuario.Rol);
        AvisoSoloLectura = $"No puedes editar usuarios con rol {usuario.Rol.Nombre()}.";
        PuedeEliminar = miRol.Tiene(Permiso.Eliminar);
        Roles = Editable ? RolesDisponibles(miRol) : RolesDisponibles(Rol.Superadministrador);
        RolElegido = Roles.First(r => r.Id == (int)usuario.Rol);
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        ErrorNombres = AuthReglas.ValidarNombres(Nombres);
        var cambiaCedula = EsNuevo || (PuedeEditarCedula && !string.IsNullOrWhiteSpace(Cedula));
        ErrorCedula = cambiaCedula ? AuthReglas.ValidarCedula(Cedula.Trim()) : null;
        ErrorClave = EsNuevo || !string.IsNullOrEmpty(Clave) ? AuthReglas.ValidarClave(Clave) : null;
        ErrorRol = RolElegido is null ? "Selecciona un rol." : null;
        decimal? salario = decimal.TryParse(Salario.Replace(".", "").Replace(",", "").Replace("$", "").Trim(), out var s) ? s : null;
        var ingreso = DateOnly.FromDateTime(FechaIngreso);
        ErrorFechaIngreso = PideNomina ? UsuarioReglas.ValidarFechaIngreso(ingreso, Hoy) : null;
        ErrorSalario = PideNomina ? UsuarioReglas.ValidarSalario(salario) : null;
        ErrorSede = EsAuxiliar ? UsuarioReglas.ValidarSede(Sede?.Id) : null;
        Error = null;
        if (ErrorNombres is not null || ErrorCedula is not null || ErrorClave is not null || ErrorRol is not null
            || ErrorFechaIngreso is not null || ErrorSalario is not null || ErrorSede is not null)
            return;

        var rol = (Rol)RolElegido!.Id;
        // Sin permiso de nómina la API conserva lo que ya tenía.
        DateOnly? fecha = PuedeEditarNomina && (EsAuxiliar || _tieneIngreso) ? ingreso : null;
        if (!PuedeEditarNomina) salario = null;
        var resultado = EsNuevo
            ? await api.CrearAsync(new CrearUsuarioRequest(Nombres.Trim(), Cedula.Trim(), Clave, rol, fecha, salario, Sede?.Id, Area, Cargo, Ciudad))
            : await api.ActualizarAsync(_id!.Value, new ActualizarUsuarioRequest(Nombres.Trim(), rol, Activo, Clave, fecha, salario, Sede?.Id,
                Area, Cargo, Ciudad, cambiaCedula ? Cedula.Trim() : null));

        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        await navegacion.VolverAsync();
    }

    [RelayCommand]
    private async Task EliminarAsync()
    {
        if (!await dialogos.ConfirmarAsync("Eliminar usuario", $"¿Eliminar a {Nombres}? Esta acción no se puede deshacer.", "Eliminar", "Cancelar"))
            return;

        Error = null;
        var resultado = await api.EliminarAsync(_id!.Value);
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        await navegacion.VolverAsync();
    }

    [RelayCommand]
    private async Task NuevaSedeAsync()
    {
        var nombre = await dialogos.PedirTextoAsync("Nueva sede", "Escribe el nombre de la sede de trabajo.", "Crear", ServicioReglas.NombreCatalogoMaxLongitud);
        if (string.IsNullOrWhiteSpace(nombre)) return;

        var resultado = await api.CrearSedeAsync(nombre.Trim());
        if (!resultado.Exito)
        {
            ErrorSede = resultado.Error;
            return;
        }

        Sedes = [.. Sedes, resultado.Valor!];
        Sede = resultado.Valor;
        ErrorSede = null;
    }

    [RelayCommand]
    private Task VolverAsync() => navegacion.VolverAsync();

    private static List<CatalogoItem> RolesDisponibles(Rol miRol) => Permisos.Orden
        .Where(r => miRol.PuedeAdministrar(r))
        .Select(r => new CatalogoItem((int)r, r.Nombre()))
        .ToList();
}
