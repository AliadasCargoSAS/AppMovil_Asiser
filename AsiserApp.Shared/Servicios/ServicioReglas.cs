namespace AsiserApp.Shared.Servicios;

// Reglas compartidas por la API y la app para que ambas validen igual.
public static class ServicioReglas
{
    public const int OrdenServicioMaxLongitud = 50;
    public const int TextoMaxLongitud = 2000;
    public const int MotivoMaxLongitud = 300;
    public const int NombreCatalogoMaxLongitud = 120;
    public const int NitMaxLongitud = 20;
    public const long FotoMaxBytes = 10 * 1024 * 1024;
    public const int FotosMaximas = 2;
    public const int TransportesMaximos = 10;
    public const int AuxiliaresMaximos = 50;
    public const decimal TransporteMaxValor = 5_000_000m;

    public static string? ValidarOrdenServicio(string? orden)
    {
        if (string.IsNullOrWhiteSpace(orden)) return "Escribe la orden de servicio.";
        return orden.Trim().Length > OrdenServicioMaxLongitud ? $"La orden de servicio admite máximo {OrdenServicioMaxLongitud} caracteres." : null;
    }

    public static string? ValidarHorario(DateTimeOffset inicio, DateTimeOffset fin) =>
        fin <= inicio ? "La fecha y hora de fin debe ser posterior a la de inicio." : null;

    public static string? ValidarRequeridos(int requeridos) =>
        requeridos is < 1 or > AuxiliaresMaximos ? $"Indica cuántos auxiliares se requieren (entre 1 y {AuxiliaresMaximos})." : null;

    public static string? ValidarTexto(string? texto, string nombre)
    {
        if (string.IsNullOrWhiteSpace(texto)) return $"Escribe {nombre}.";
        return texto.Trim().Length > TextoMaxLongitud ? $"Máximo {TextoMaxLongitud} caracteres." : null;
    }

    public static string? ValidarNit(string? nit)
    {
        if (string.IsNullOrWhiteSpace(nit)) return "Escribe el NIT.";
        var limpio = nit.Trim();
        if (limpio.Length > NitMaxLongitud) return $"El NIT admite máximo {NitMaxLongitud} caracteres.";
        return limpio.All(c => char.IsDigit(c) || c == '-') ? null : "El NIT solo admite números y guion.";
    }

    public static string? ValidarNombreCatalogo(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return "Escribe el nombre.";
        return nombre.Trim().Length > NombreCatalogoMaxLongitud ? $"Máximo {NombreCatalogoMaxLongitud} caracteres." : null;
    }

    public static bool UbicacionValida(Ubicacion? ubicacion) =>
        ubicacion is { Latitud: >= -90 and <= 90, Longitud: >= -180 and <= 180 };

    // Texto para avisar cuando lo asignado no coincide con lo requerido. Null si coincide.
    public static string? DiferenciaAsignados(int requeridos, int asignados) => (requeridos - asignados) switch
    {
        0 => null,
        1 => "Falta 1 auxiliar por asignar.",
        > 1 and var n => $"Faltan {n} auxiliares por asignar.",
        -1 => "Hay 1 auxiliar más de los requeridos.",
        var n => $"Hay {-n} auxiliares más de los requeridos."
    };

    public static bool Terminado(this EstadoServicio estado) =>
        estado is EstadoServicio.Cerrado or EstadoServicio.Cancelado or EstadoServicio.Fallido or EstadoServicio.Aprobado;

    public static string Nombre(this EstadoServicio estado) => estado switch
    {
        EstadoServicio.Planeado => "Planeado",
        EstadoServicio.Asignado => "Asignado",
        EstadoServicio.EnCurso => "En curso",
        EstadoServicio.Cerrado => "Por aprobar",
        EstadoServicio.Fallido => "Fallido",
        EstadoServicio.Aprobado => "Aprobado",
        _ => "Cancelado"
    };

    public static string Nombre(this ClaseRecargo clase) => clase switch
    {
        ClaseRecargo.HoraExtra => "Hora extra",
        ClaseRecargo.Nocturno => "Nocturno",
        ClaseRecargo.Dominical => "Dominical",
        _ => "Festivo"
    };

    public static string Nombre(this MedioTransporte medio) => medio switch
    {
        MedioTransporte.Taxi => "Taxi",
        MedioTransporte.Uber => "Uber",
        MedioTransporte.InDriver => "InDriver",
        MedioTransporte.Didi => "DiDi",
        _ => "Otro"
    };
}
