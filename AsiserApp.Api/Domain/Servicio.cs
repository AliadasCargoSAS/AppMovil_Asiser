using AsiserApp.Shared.Servicios;

namespace AsiserApp.Api.Domain;

public class Servicio
{
    public int Id { get; set; }
    public EstadoServicio Estado { get; set; } = EstadoServicio.Planeado;

    public int ClienteId { get; set; }
    public ItemCatalogo Cliente { get; set; } = null!;
    public int CiudadId { get; set; }
    public ItemCatalogo Ciudad { get; set; } = null!;
    public int TipoDocumentoId { get; set; }
    public ItemCatalogo TipoDocumento { get; set; } = null!;
    public string OrdenServicio { get; set; } = string.Empty;
    public int AuxiliaresRequeridos { get; set; } = 1;

    public DateTimeOffset InicioProgramado { get; set; }
    public DateTimeOffset FinProgramado { get; set; }
    public DateTimeOffset? InicioReal { get; set; }
    public DateTimeOffset? FinReal { get; set; }

    public string? Actividades { get; set; }
    public string? Comentarios { get; set; }
    public bool? GeneraRecargo { get; set; }
    // Recargo calculado al cerrar a partir de las horas reales. RecargoValor es lo que recibe cada auxiliar (también va en ServicioAuxiliar).
    public ClaseRecargo? RecargoClase { get; set; }
    public decimal? RecargoHoras { get; set; }
    public decimal? RecargoValor { get; set; }

    public int CreadoPorId { get; set; }
    public Usuario CreadoPor { get; set; } = null!;
    public DateTimeOffset CreadoEn { get; set; }

    // Evita que dos personas cambien de etapa el mismo servicio a la vez.
    public Guid Version { get; set; } = Guid.NewGuid();

    public List<ServicioAuxiliar> Auxiliares { get; set; } = [];
    public List<ServicioEvento> Eventos { get; set; } = [];
    public List<ServicioFoto> Fotos { get; set; } = [];
    public List<ServicioTransporte> Transportes { get; set; } = [];
}

public class ServicioAuxiliar
{
    public int ServicioId { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    // Recargo de esta persona, calculado desde su propio inicio hasta el cierre del servicio.
    public ClaseRecargo? RecargoClase { get; set; }
    public decimal? RecargoHoras { get; set; }
    public decimal? RecargoValor { get; set; }
    // Hora en que este auxiliar inició el servicio. Cada uno marca el suyo al llegar; la ubicación queda en el evento.
    public DateTimeOffset? InicioReal { get; set; }
}

// Historial de etapas: quién, cuándo y desde dónde.
public class ServicioEvento
{
    public int Id { get; set; }
    public int ServicioId { get; set; }
    public EstadoServicio Etapa { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public DateTimeOffset Fecha { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string? Nota { get; set; }
}

public class ServicioFoto
{
    public int Id { get; set; }
    public int ServicioId { get; set; }
    public string Archivo { get; set; } = string.Empty;
    public string TipoContenido { get; set; } = string.Empty;
    public int SubidaPorId { get; set; }
    public DateTimeOffset SubidaEn { get; set; }
}

// Evidencia del taxi o carro de plataforma que tomó el auxiliar para llegar o salir del servicio.
public class ServicioTransporte
{
    public int Id { get; set; }
    public int ServicioId { get; set; }
    public MedioTransporte Medio { get; set; }
    public decimal Valor { get; set; }
    public string Archivo { get; set; } = string.Empty;
    public string TipoContenido { get; set; } = string.Empty;
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public DateTimeOffset Fecha { get; set; }
}

public class Notificacion
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int? ServicioId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public DateTimeOffset Fecha { get; set; }
    public bool Leida { get; set; }
}

public class ItemCatalogo
{
    public int Id { get; set; }
    public TipoCatalogo Tipo { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Nit { get; set; }
    public bool Activo { get; set; } = true;
}
