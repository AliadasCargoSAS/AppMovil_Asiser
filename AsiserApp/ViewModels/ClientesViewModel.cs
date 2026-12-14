using System.Collections.ObjectModel;
using AsiserApp.Models;
using AsiserApp.Services;
using AsiserApp.Shared.Servicios;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

// Módulo de clientes, junto a Usuarios: lista con buscador, crear, editar y activar o desactivar.
// No se borran porque los servicios los referencian; desactivado deja de salir al registrar servicios.
public partial class ClientesViewModel(IServiciosApi api) : SeccionViewModel
{
    private List<ClienteDetalle> _todos = [];

    /// <summary>Lo asigna la pantalla principal para cambiar entre Usuarios y Clientes.</summary>
    public Func<Seccion, Task>? CambiarModulo { get; set; }

    [ObservableProperty] private string buscar = string.Empty;
    [ObservableProperty] private string totalTexto = string.Empty;

    public IReadOnlyList<FiltroUsuario> Filtros { get; } =
    [
        new("Activos", null) { Seleccionado = true },
        new("Inactivos", null),
        new("Todos", null)
    ];

    public ObservableCollection<ClienteDetalle> Items { get; } = [];

    // Formulario en la misma pantalla: nuevo o edición del cliente tocado.
    private int? _editandoId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarBotonNuevo))]
    private bool mostrarFormulario;

    [ObservableProperty] private string tituloFormulario = "Nuevo cliente";
    [ObservableProperty] private bool esEdicion;
    [ObservableProperty] private string nit = string.Empty;
    [ObservableProperty] private string nombre = string.Empty;
    [ObservableProperty] private bool activo = true;
    [ObservableProperty] private string? errorNit;
    [ObservableProperty] private string? errorNombre;
    [ObservableProperty] private string? errorFormulario;
    [ObservableProperty] private string ayudaServicios = string.Empty;

    public bool MostrarBotonNuevo => !MostrarFormulario;

    public override async Task CargarAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        Error = null;

        var resultado = await api.ListarClientesAsync();
        IsBusy = false;

        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        _todos = resultado.Valor!;
        Aplicar();
    }

    private void Aplicar()
    {
        var consulta = Busqueda.Normalizar(Buscar);
        var coinciden = _todos.Where(c => Busqueda.Coincide(consulta, Busqueda.Normalizar($"{c.Nombre} {c.Nit}"))).ToList();

        Filtros[0].Texto = $"Activos ({coinciden.Count(c => c.Activo)})";
        Filtros[1].Texto = $"Inactivos ({coinciden.Count(c => !c.Activo)})";
        Filtros[2].Texto = $"Todos ({coinciden.Count})";

        var visibles = Filtros[0].Seleccionado ? coinciden.Where(c => c.Activo)
            : Filtros[1].Seleccionado ? coinciden.Where(c => !c.Activo)
            : coinciden;

        Items.Clear();
        foreach (var cliente in visibles)
            Items.Add(cliente);

        TotalTexto = _todos.Count == 1 ? "1 cliente registrado" : $"{_todos.Count} clientes registrados";
    }

    partial void OnBuscarChanged(string value) => Aplicar();

    [RelayCommand]
    private void BuscarClientes() => Aplicar();

    [RelayCommand]
    private void LimpiarBusqueda() => Buscar = string.Empty;

    [RelayCommand]
    private void Filtrar(FiltroUsuario filtro)
    {
        foreach (var opcion in Filtros)
            opcion.Seleccionado = opcion == filtro;
        Aplicar();
    }

    [RelayCommand]
    private Task VerUsuariosAsync() => CambiarModulo?.Invoke(Seccion.Usuarios) ?? Task.CompletedTask;

    [RelayCommand]
    private void Nuevo()
    {
        _editandoId = null;
        TituloFormulario = "Nuevo cliente";
        EsEdicion = false;
        Nit = string.Empty;
        Nombre = string.Empty;
        Activo = true;
        AyudaServicios = string.Empty;
        LimpiarErrores();
        MostrarFormulario = true;
    }

    [RelayCommand]
    private void Editar(ClienteDetalle cliente)
    {
        _editandoId = cliente.Id;
        TituloFormulario = "Editar cliente";
        EsEdicion = true;
        Nit = cliente.Nit ?? string.Empty;
        Nombre = cliente.Nombre;
        Activo = cliente.Activo;
        AyudaServicios = cliente.Servicios switch
        {
            0 => "Aún no tiene servicios.",
            1 => "Tiene 1 servicio registrado.",
            var n => $"Tiene {n} servicios registrados."
        };
        LimpiarErrores();
        MostrarFormulario = true;
    }

    [RelayCommand]
    private void CerrarFormulario() => MostrarFormulario = false;

    [RelayCommand]
    private async Task GuardarAsync()
    {
        ErrorNit = ServicioReglas.ValidarNit(Nit);
        ErrorNombre = ServicioReglas.ValidarNombreCatalogo(Nombre);
        ErrorFormulario = null;
        if (ErrorNit is not null || ErrorNombre is not null || IsBusy) return;

        IsBusy = true;
        string? error;
        if (_editandoId is { } id)
            error = (await api.ActualizarClienteAsync(id, new ActualizarClienteRequest(Nit.Trim(), Nombre.Trim(), Activo))).Error;
        else
            error = (await api.CrearClienteAsync(new CrearClienteRequest(Nit.Trim(), Nombre.Trim()))).Error;
        IsBusy = false;

        if (error is not null)
        {
            ErrorFormulario = error;
            return;
        }

        MostrarFormulario = false;
        await CargarAsync();
    }

    private void LimpiarErrores()
    {
        ErrorNit = null;
        ErrorNombre = null;
        ErrorFormulario = null;
    }
}
