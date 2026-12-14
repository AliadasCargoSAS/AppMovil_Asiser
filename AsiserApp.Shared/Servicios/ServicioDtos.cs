namespace AsiserApp.Shared.Servicios;

// Etapas del servicio. Planeado es el borrador: el auxiliar no se entera hasta que el coordinador confirma (Asignado).
// Cerrado queda pendiente de aprobación; Fallido y Cancelado quedan fuera del flujo normal.
public enum EstadoServicio
{
    Planeado = 1,
    Asignado = 2,
    EnCurso = 3,
    Cerrado = 4,
    Cancelado = 5,
    Fallido = 6,
    Aprobado = 7
}

public enum TipoCatalogo
{
    Cliente = 1,
    Ciudad = 2,
    TipoDocumento = 3,
    Sede = 5
}

// Solo se aplica un recargo por servicio.
public enum ClaseRecargo
{
    HoraExtra = 1,
    Nocturno = 2,
    Dominical = 3,
    Festivo = 4
}

public enum MedioTransporte
{
    Taxi = 1,
    Uber = 2,
    InDriver = 3,
    Didi = 4,
    Otro = 5
}

public record Ubicacion(double Latitud, double Longitud);

public record CatalogoItem(int Id, string Nombre, string? Nit = null);

public record CatalogosResponse(
    IReadOnlyList<CatalogoItem> Clientes,
    IReadOnlyList<CatalogoItem> Ciudades,
    IReadOnlyList<CatalogoItem> TiposDocumento,
    IReadOnlyList<CatalogoItem> Sedes);

public record CrearClienteRequest(string Nit, string Nombre);

// Módulo de clientes: se desactivan en vez de borrarse, porque los servicios los referencian.
public record ActualizarClienteRequest(string Nit, string Nombre, bool Activo);

public record ClienteDetalle(int Id, string? Nit, string Nombre, bool Activo, int Servicios);

public record CrearSedeRequest(string Nombre);

// Ocupado: con qué servicio se cruza en el horario consultado; null si está libre.
// Inicio: hora en que este auxiliar inició el servicio (null si todavía no lo ha iniciado).
public record AuxiliarResumen(int Id, string Nombres, DateOnly? FechaIngreso = null, string? Sede = null, string? Ocupado = null, DateTimeOffset? Inicio = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ExperticiaTexto => AsiserApp.Shared.Usuarios.UsuarioReglas.ExperticiaDe(FechaIngreso, DateOnly.FromDateTime(DateTime.Now)) is { } e
        ? AsiserApp.Shared.Usuarios.UsuarioReglas.Nombre(e) : null;
}

public record CrearServicioRequest(
    int ClienteId,
    int CiudadId,
    int TipoDocumentoId,
    string OrdenServicio,
    DateTimeOffset InicioProgramado,
    DateTimeOffset FinProgramado,
    int AuxiliaresRequeridos,
    IReadOnlyList<int> AuxiliarIds,
    bool Confirmar,
    Ubicacion? Ubicacion = null); // Obligatoria: dónde se registró, en borrador o confirmado.

// La ubicación queda en el historial: dónde se confirmó la programación y dónde se inició el servicio.
public record ConfirmarServicioRequest(Ubicacion Ubicacion);

public record IniciarServicioRequest(Ubicacion Ubicacion);

// Cambia quién y cuándo. Si la programación ya estaba confirmada, avisa a los auxiliares afectados.
public record ProgramacionRequest(
    DateTimeOffset InicioProgramado,
    DateTimeOffset FinProgramado,
    int AuxiliaresRequeridos,
    IReadOnlyList<int> AuxiliarIds);

public record CerrarServicioRequest(
    string Actividades,
    string Comentarios,
    bool GeneraRecargo,
    Ubicacion Ubicacion);

// El coordinador ajusta lo que el auxiliar registró mal antes de aprobar.
public record CorregirCierreRequest(
    string Actividades,
    string Comentarios,
    DateTimeOffset InicioReal,
    DateTimeOffset FinReal,
    bool GeneraRecargo);

public record CancelarServicioRequest(string Motivo);

public record ReabrirServicioRequest(string Motivo);

public record FallidoRequest(string Motivo, Ubicacion Ubicacion);

public record ServicioResumen(
    int Id,
    EstadoServicio Estado,
    string Cliente,
    string Ciudad,
    string OrdenServicio,
    DateTimeOffset InicioProgramado,
    DateTimeOffset FinProgramado,
    int AuxiliaresRequeridos,
    IReadOnlyList<string> Auxiliares);

public record EventoServicio(
    EstadoServicio Etapa,
    string Usuario,
    DateTimeOffset Fecha,
    Ubicacion? Ubicacion,
    string? Nota);

// Clase y Horas: el recargo de cada persona se calcula desde su propio inicio, así que puede ser distinto al de los demás.
public record RecargoAuxiliar(string Nombres, decimal? Valor, ClaseRecargo? Clase = null, decimal? Horas = null);

// Valor: lo que recibe cada auxiliar en nocturno, dominical y festivo; null en hora extra, que depende del salario de cada uno.
public record RecargoServicio(ClaseRecargo Clase, decimal Horas, decimal? Valor, IReadOnlyList<RecargoAuxiliar> PorAuxiliar);

// Vista previa del recargo mientras el servicio está en curso, como si se cerrara ahora. Solo informativa:
// el valor definitivo se calcula al cerrar y se recalcula al aprobar.
// Valor: para quien consulta (su salario en hora extra); null si es hora extra sin salario o si consulta coordinación.
public record RecargoEstimado(DateTimeOffset Desde, DateTimeOffset Hasta, ClaseRecargo? Clase, decimal Horas, decimal? Valor, bool PorSalario);

public record TransporteServicio(int Id, MedioTransporte Medio, decimal Valor, string Usuario, DateTimeOffset Fecha);

public record ServicioDetalle(
    int Id,
    EstadoServicio Estado,
    string Cliente,
    string Ciudad,
    string TipoDocumento,
    string OrdenServicio,
    DateTimeOffset InicioProgramado,
    DateTimeOffset FinProgramado,
    DateTimeOffset? InicioReal,
    DateTimeOffset? FinReal,
    string CreadoPor,
    DateTimeOffset CreadoEn,
    string? Actividades,
    string? Comentarios,
    bool? GeneraRecargo,
    RecargoServicio? Recargo,
    int AuxiliaresRequeridos,
    IReadOnlyList<AuxiliarResumen> Auxiliares,
    IReadOnlyList<EventoServicio> Eventos,
    IReadOnlyList<int> Fotos,
    IReadOnlyList<TransporteServicio> Transportes);

public record NotificacionItem(int Id, string Titulo, string Mensaje, int? ServicioId, DateTimeOffset Fecha, bool Leida);
