using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AsiserApp.Models;

public sealed class ServicioItem(ServicioResumen servicio)
{
    public int Id => servicio.Id;
    public EstadoServicio Estado => servicio.Estado;
    public string Cliente => servicio.Cliente;
    public string Detalle => $"{servicio.Ciudad} · Orden {servicio.OrdenServicio}";
    public string OrdenServicio => servicio.OrdenServicio;

    // Acciones rápidas en la tarjeta de la lista de servicios; en el calendario quedan apagadas.
    public bool PuedeCancelar { get; init; }
    public bool PuedeEliminar { get; init; }
    public bool TieneAcciones => PuedeCancelar || PuedeEliminar;

    public string TextoBusqueda => Busqueda.Normalizar(
        $"#{servicio.Id} {servicio.Id} {servicio.Cliente} {servicio.Ciudad} {servicio.OrdenServicio} {string.Join(' ', servicio.Auxiliares)} {servicio.Estado.Nombre()}");

    // Al pasar el cursor por el nombre del auxiliar en el calendario.
    public string InfoCursor =>
        $"{servicio.Cliente}\nOrden de servicio: {servicio.OrdenServicio}\n{HorarioCursor}\n{Auxiliares}\nEstado: {servicio.Estado.Nombre()}";

    // Inicio y fin; si termina otro día, el fin lleva también la fecha.
    private string HorarioCursor
    {
        get
        {
            var inicio = servicio.InicioProgramado.ToLocalTime();
            var fin = servicio.FinProgramado.ToLocalTime();
            var textoFin = fin.Date == inicio.Date ? $"{fin:h:mm tt}" : $"{fin:ddd d MMM, h:mm tt}";
            return $"Inicio: {inicio:h:mm tt}\nFin: {textoFin}";
        }
    }

    // Aviso cuando lo asignado no coincide con lo requerido.
    public string? Diferencia => servicio.Estado is EstadoServicio.Planeado or EstadoServicio.Asignado
        ? ServicioReglas.DiferenciaAsignados(servicio.AuxiliaresRequeridos, servicio.Auxiliares.Count) : null;
    public bool TieneDiferencia => Diferencia is not null;
    public string Horario => $"{servicio.InicioProgramado.ToLocalTime():ddd d MMM, h:mm tt}";
    public string HoraCliente => $"{servicio.InicioProgramado.ToLocalTime():h:mm tt} · {servicio.Cliente}";
    public string AsignadoEtapa => $"{Asignado} · {servicio.Estado.Nombre()}";
    public string Auxiliares => servicio.Auxiliares.Count == 0 ? "Sin auxiliar asignado" : string.Join(", ", servicio.Auxiliares);

    // Texto corto para la celda del calendario: el primer auxiliar y cuántos más van.
    public string Asignado => servicio.Auxiliares.Count switch
    {
        0 => "Sin asignar",
        1 => servicio.Auxiliares[0],
        var total => $"{servicio.Auxiliares[0]} +{total - 1}"
    };
}

public partial class DiaCalendario(DateTime fecha, bool esDelMes, IReadOnlyList<ServicioItem> servicios) : ObservableObject
{
    private const int ServiciosEnCelda = 3;

    public DateTime Fecha { get; } = fecha;
    public string Numero { get; } = fecha.Day.ToString();
    public bool EsDelMes { get; } = esDelMes;
    public bool EsHoy { get; } = fecha.Date == DateTime.Today;
    public bool TieneServicios { get; } = servicios.Count > 0;
    public string NombreDia { get; } = fecha.ToString("ddd").TrimEnd('.');
    public IReadOnlyList<ServicioItem> Todos { get; } = servicios;
    public IReadOnlyList<ServicioItem> Visibles { get; } = servicios.Take(ServiciosEnCelda).ToList();
    public bool TieneMas { get; } = servicios.Count > ServiciosEnCelda;
    public string MasTexto { get; } = $"+{servicios.Count - ServiciosEnCelda} más";

    [ObservableProperty]
    private bool seleccionado;
}

public partial class FiltroEstado(string nombre, EstadoServicio? estado) : ObservableObject
{
    public string Nombre { get; } = nombre;
    public EstadoServicio? Estado { get; } = estado;

    [ObservableProperty]
    private bool seleccionado;
}

public partial class FiltroUsuario(string nombre, Rol? rol) : ObservableObject
{
    public string Nombre { get; } = nombre;
    public Rol? Rol { get; } = rol;

    [ObservableProperty]
    private string texto = nombre;

    [ObservableProperty]
    private bool seleccionado;
}

// Búsqueda sin importar tildes ni mayúsculas: "jose" encuentra "José".
public static class Busqueda
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
        var descompuesto = texto.Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        var limpio = new System.Text.StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                limpio.Append(c);
        return limpio.ToString();
    }

    // Cada palabra escrita debe aparecer en alguno de los campos.
    public static bool Coincide(string consultaNormalizada, string textoNormalizado) =>
        consultaNormalizada.Length == 0 ||
        consultaNormalizada.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(textoNormalizado.Contains);
}

public static class OpcionesAuxiliar
{
    // Pone en cada opción si está ocupada en el horario consultado, sin perder lo seleccionado.
    public static void AplicarOcupados(this IEnumerable<AuxiliarOpcion> opciones, IEnumerable<AuxiliarResumen> consulta)
    {
        var ocupados = consulta.ToDictionary(a => a.Id, a => a.Ocupado);
        foreach (var opcion in opciones)
            opcion.Ocupado = ocupados.GetValueOrDefault(opcion.Id);
    }
}

public partial class AuxiliarOpcion(AuxiliarResumen auxiliar, bool seleccionado) : ObservableObject
{
    public int Id { get; } = auxiliar.Id;
    public string Nombres { get; } = auxiliar.Nombres;
    public string Perfil { get; } = string.Join(" · ", new[] { auxiliar.ExperticiaTexto, auxiliar.Sede }.Where(t => !string.IsNullOrEmpty(t)));
    public bool TienePerfil => !string.IsNullOrEmpty(Perfil);
    public string TextoBusqueda { get; } = Busqueda.Normalizar($"{auxiliar.Nombres} {auxiliar.Sede} {auxiliar.ExperticiaTexto}");

    [ObservableProperty]
    private bool seleccionado = seleccionado;

    // Con qué servicio se cruza en el horario elegido; null si está libre. Se actualiza al cambiar el horario.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstaOcupado), nameof(PuedeAgregarse))]
    private string? ocupado = auxiliar.Ocupado;

    public bool EstaOcupado => !string.IsNullOrEmpty(Ocupado);
    public bool PuedeAgregarse => !EstaOcupado;

    // Un auxiliar ocupado se puede quitar, pero no agregar.
    [RelayCommand]
    private void Alternar()
    {
        if (!Seleccionado && EstaOcupado) return;
        Seleccionado = !Seleccionado;
    }
}

public sealed class EventoItem(EventoServicio evento, bool esUltimo)
{
    public bool TieneSiguiente => !esUltimo;
    public Ubicacion? Ubicacion => evento.Ubicacion;
    public bool TieneUbicacion => evento.Ubicacion is not null;
    public EstadoServicio Etapa => evento.Etapa;
    public string Titulo => evento.Etapa.Nombre();
    public string Detalle => $"{evento.Usuario} · {evento.Fecha.ToLocalTime():d MMM, h:mm tt}";
    public string? Nota => evento.Nota;
    public bool TieneNota => !string.IsNullOrEmpty(evento.Nota);
}

// Indice: columna en la cuadrícula de dos fotos.
// Id: el de la API, para poder quitar la foto mientras el servicio está en curso.
public sealed record FotoItem(byte[] Contenido, int Indice = 0, int? Id = null);

public sealed class TransporteItem(TransporteServicio transporte, byte[]? foto)
{
    private static readonly System.Globalization.CultureInfo Colombia = new("es-CO");

    public byte[]? Foto { get; } = foto;
    public bool TieneFoto => Foto is not null;
    public string Titulo => $"{transporte.Medio.Nombre()} · {transporte.Valor.ToString("C0", Colombia)}";
    public string Detalle => $"{transporte.Usuario} · {transporte.Fecha.ToLocalTime():d MMM, h:mm tt}";
}
