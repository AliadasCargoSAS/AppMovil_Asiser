using System.Collections.ObjectModel;
using AsiserApp.Models;
using AsiserApp.Services;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.ViewModels;

// Lista de servicios filtrada por etapa, con buscador y acciones rápidas para cancelar o eliminar.
public partial class ServiciosViewModel(IServiciosApi api, IAuthService auth, INavigationService navegacion, IDialogService dialogos) : SeccionViewModel
{
    // Lo que trajo la API para la etapa elegida; el buscador filtra sobre esto sin volver a consultar.
    private List<ServicioItem> _cargados = [];

    /// <summary>Lo asigna la pantalla principal para cambiar entre Servicios y Recargos.</summary>
    public Func<Seccion, Task>? CambiarModulo { get; set; }

    [ObservableProperty] private string buscar = string.Empty;
    [ObservableProperty] private string totalTexto = string.Empty;

    public ObservableCollection<FiltroEstado> Filtros { get; } =
    [
        new("Todos", null) { Seleccionado = true },
        new(EstadoServicio.Planeado.Nombre(), EstadoServicio.Planeado),
        new(EstadoServicio.Asignado.Nombre(), EstadoServicio.Asignado),
        new(EstadoServicio.EnCurso.Nombre(), EstadoServicio.EnCurso),
        new(EstadoServicio.Cerrado.Nombre(), EstadoServicio.Cerrado),
        new(EstadoServicio.Aprobado.Nombre(), EstadoServicio.Aprobado),
        new(EstadoServicio.Fallido.Nombre(), EstadoServicio.Fallido),
        new(EstadoServicio.Cancelado.Nombre(), EstadoServicio.Cancelado)
    ];

    public ObservableCollection<ServicioItem> Items { get; } = [];

    public override async Task CargarAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        Error = null;

        var rol = (await auth.ObtenerSesionAsync())?.Rol;
        var gestiona = rol?.Tiene(Permiso.GestionarServicios) == true;
        var elimina = rol?.Tiene(Permiso.Eliminar) == true;

        // Los borradores no le llegan al auxiliar, así que ese filtro no le sirve.
        if (!gestiona && Filtros.FirstOrDefault(f => f.Estado == EstadoServicio.Planeado) is { } borrador)
        {
            Filtros.Remove(borrador);
            if (borrador.Seleccionado) Filtros[0].Seleccionado = true;
        }

        var estado = Filtros.First(f => f.Seleccionado).Estado;
        var resultado = await api.ListarAsync(null, null, estado);
        IsBusy = false;

        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        // Mismas reglas que la API: cancelar mientras no haya terminado; eliminar solo el administrador.
        _cargados = resultado.Valor!.Items
            .OrderByDescending(s => s.InicioProgramado)
            .Select(s => new ServicioItem(s) { PuedeCancelar = gestiona && !s.Estado.Terminado(), PuedeEliminar = elimina })
            .ToList();
        Aplicar();
    }

    private void Aplicar()
    {
        var consulta = Busqueda.Normalizar(Buscar);
        var visibles = _cargados.Where(s => Busqueda.Coincide(consulta, s.TextoBusqueda)).ToList();

        Items.Clear();
        foreach (var servicio in visibles)
            Items.Add(servicio);

        TotalTexto = visibles.Count == _cargados.Count
            ? (_cargados.Count == 1 ? "1 servicio" : $"{_cargados.Count} servicios")
            : $"{visibles.Count} de {_cargados.Count} servicios";
    }

    partial void OnBuscarChanged(string value) => Aplicar();

    [RelayCommand]
    private void BuscarServicios() => Aplicar();

    [RelayCommand]
    private void LimpiarBusqueda() => Buscar = string.Empty;

    [RelayCommand]
    private Task FiltrarAsync(FiltroEstado filtro)
    {
        foreach (var opcion in Filtros)
            opcion.Seleccionado = opcion == filtro;
        return CargarAsync();
    }

    [RelayCommand]
    private Task VerRecargosAsync() => CambiarModulo?.Invoke(Seccion.Recargos) ?? Task.CompletedTask;

    [RelayCommand]
    private Task AbrirAsync(ServicioItem servicio) =>
        navegacion.IrAAsync($"{Rutas.Servicio}?id={servicio.Id}");

    // Queda en el historial como cancelado y avisa a los auxiliares si ya estaba confirmado.
    [RelayCommand]
    private async Task CancelarAsync(ServicioItem servicio)
    {
        var motivo = await dialogos.PedirTextoAsync($"Cancelar servicio #{servicio.Id}",
            $"{servicio.Cliente}, orden {servicio.OrdenServicio}. Esta acción no se puede deshacer. Escribe el motivo.",
            "Cancelar servicio", ServicioReglas.MotivoMaxLongitud);
        if (string.IsNullOrWhiteSpace(motivo)) return;

        Error = null;
        var resultado = await api.CancelarAsync(servicio.Id, motivo.Trim());
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        await CargarAsync();
    }

    // Borra el servicio con todo su historial. Solo el administrador.
    [RelayCommand]
    private async Task EliminarAsync(ServicioItem servicio)
    {
        if (!await dialogos.ConfirmarAsync($"Eliminar servicio #{servicio.Id}",
                $"¿Eliminar el servicio de {servicio.Cliente}, orden {servicio.OrdenServicio}, con su historial, fotos y transportes? Esta acción no se puede deshacer.",
                "Eliminar", "Volver"))
            return;

        Error = null;
        var resultado = await api.EliminarAsync(servicio.Id);
        if (!resultado.Exito)
        {
            Error = resultado.Error;
            return;
        }

        _cargados.Remove(servicio);
        Aplicar();
    }
}
