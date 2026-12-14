using AsiserApp.Api.Auth;
using AsiserApp.Api.Domain;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Api.Notificaciones;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using AsiserApp.Shared.Usuarios;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace AsiserApp.Api.Servicios;

public static class ServiciosEndpoints
{
    private const int TamanoMaximo = 500;

    public static RouteGroupBuilder MapServiciosEndpoints(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", Listar);
        grupo.MapGet("/{id:int}", Obtener);
        grupo.MapPost("/", Crear).Requiere(Permiso.RegistrarServicios);
        grupo.MapPut("/{id:int}/programacion", Programar).Requiere(Permiso.GestionarServicios);
        grupo.MapPost("/{id:int}/confirmar", Confirmar).Requiere(Permiso.GestionarServicios);
        grupo.MapDelete("/{id:int}", Eliminar).Requiere(Permiso.Eliminar);
        grupo.MapPost("/{id:int}/cancelar", Cancelar).Requiere(Permiso.GestionarServicios);
        grupo.MapPost("/{id:int}/iniciar", Iniciar).Requiere(Permiso.EjecutarServicios);
        grupo.MapPost("/{id:int}/fallido", MarcarFallido).Requiere(Permiso.EjecutarServicios);
        grupo.MapPost("/{id:int}/cerrar", Cerrar).Requiere(Permiso.EjecutarServicios);
        grupo.MapGet("/{id:int}/recargo-estimado", EstimarRecargo).Requiere(Permiso.EjecutarServicios);
        grupo.MapPut("/{id:int}/cierre", CorregirCierre).Requiere(Permiso.GestionarServicios);
        grupo.MapPost("/{id:int}/aprobar", Aprobar).Requiere(Permiso.GestionarServicios);
        grupo.MapPost("/{id:int}/reabrir", Reabrir).Requiere(Permiso.ReabrirServicios);
        grupo.MapPost("/{id:int}/fotos", SubirFoto).Requiere(Permiso.EjecutarServicios).DisableAntiforgery();
        grupo.MapGet("/{id:int}/fotos/{fotoId:int}", ObtenerFoto);
        grupo.MapDelete("/{id:int}/fotos/{fotoId:int}", EliminarFoto).Requiere(Permiso.EjecutarServicios);
        grupo.MapPost("/{id:int}/transportes", SubirTransporte).Requiere(Permiso.EjecutarServicios).DisableAntiforgery();
        grupo.MapGet("/{id:int}/transportes/{transporteId:int}/foto", ObtenerFotoTransporte);
        return grupo;
    }

    private static async Task<PaginaResponse<ServicioResumen>> Listar(
        SesionActual sesion, AppDbContext db, CancellationToken ct,
        DateTimeOffset? desde = null, DateTimeOffset? hasta = null, EstadoServicio? estado = null,
        int pagina = 1, int tamano = 50)
    {
        var consulta = Visibles(db, sesion).AsNoTracking();
        if (desde is not null) consulta = consulta.Where(s => s.InicioProgramado >= desde);
        if (hasta is not null) consulta = consulta.Where(s => s.InicioProgramado < hasta);
        if (estado is not null) consulta = consulta.Where(s => s.Estado == estado);

        tamano = Math.Clamp(tamano, 1, TamanoMaximo);
        var total = await consulta.CountAsync(ct);
        var items = await consulta
            .OrderBy(s => s.InicioProgramado)
            .Skip((Math.Max(pagina, 1) - 1) * tamano)
            .Take(tamano)
            .Select(s => new ServicioResumen(
                s.Id, s.Estado, s.Cliente.Nombre, s.Ciudad.Nombre, s.OrdenServicio, s.InicioProgramado, s.FinProgramado,
                s.AuxiliaresRequeridos, s.Auxiliares.Select(a => a.Usuario.Nombres).ToList()))
            .ToListAsync(ct);

        return new PaginaResponse<ServicioResumen>(items, total);
    }

    private static async Task<IResult> Obtener(int id, SesionActual sesion, AppDbContext db, CancellationToken ct)
    {
        var detalle = await ConsultarDetalle(Visibles(db, sesion).Where(s => s.Id == id), ct);
        return detalle is null ? NoEncontrado() : Results.Ok(detalle);
    }

    // Coordinación guarda en borrador (Planeado) o confirma y avisa. El auxiliar registra su propio servicio y queda asignado a él.
    private static async Task<IResult> Crear(
        CrearServicioRequest request,
        IValidator<CrearServicioRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        TimeProvider reloj,
        ILogger<Program> logger,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var disponibles = await db.Catalogos.CountAsync(c => c.Activo && (
            (c.Id == request.ClienteId && c.Tipo == TipoCatalogo.Cliente) ||
            (c.Id == request.CiudadId && c.Tipo == TipoCatalogo.Ciudad) ||
            (c.Id == request.TipoDocumentoId && c.Tipo == TipoCatalogo.TipoDocumento)), ct);
        if (disponibles != 3)
            return Conflicto("Alguna de las opciones seleccionadas ya no está disponible.");

        var gestiona = sesion.Tiene(Permiso.GestionarServicios);
        var auxiliares = gestiona ? request.AuxiliarIds.Distinct().ToList() : [sesion.UsuarioId];
        var confirmar = !gestiona || request.Confirmar;

        if (gestiona && !await SonAuxiliaresActivos(db, auxiliares, ct))
            return Conflicto("Alguno de los auxiliares ya no está disponible.");
        if (confirmar && auxiliares.Count == 0)
            return Conflicto("Asigna al menos un auxiliar para confirmar la programación.");
        if (request.Ubicacion is null)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(request.Ubicacion)] = ["Se necesita tu ubicación para registrar el servicio."]
            });

        var ahora = reloj.GetUtcNow();
        // El borrador se guarda aunque se cruce; el cruce se valida al confirmar.
        var cruces = confirmar
            ? await Disponibilidad.CrucesAsync(db, auxiliares, request.InicioProgramado, request.FinProgramado, null, ahora, ct)
            : [];
        if (cruces.Count > 0)
            return Conflicto(gestiona ? Disponibilidad.Mensaje(cruces) : $"Ya estás {Disponibilidad.Describir(cruces[0])}. Revisa el horario.");

        var servicio = new Servicio
        {
            Estado = EstadoServicio.Planeado,
            ClienteId = request.ClienteId,
            CiudadId = request.CiudadId,
            TipoDocumentoId = request.TipoDocumentoId,
            OrdenServicio = request.OrdenServicio.Trim(),
            InicioProgramado = request.InicioProgramado,
            FinProgramado = request.FinProgramado,
            AuxiliaresRequeridos = request.AuxiliaresRequeridos,
            CreadoPorId = sesion.UsuarioId,
            CreadoEn = ahora
        };
        servicio.Auxiliares.AddRange(auxiliares.Select(a => new ServicioAuxiliar { UsuarioId = a }));
        // Dónde y cuándo se registró, también en borrador.
        servicio.Eventos.Add(Evento(EstadoServicio.Planeado, sesion, ahora, request.Ubicacion, gestiona ? null : "Registrado por el auxiliar"));
        if (confirmar)
        {
            servicio.Estado = EstadoServicio.Asignado;
            servicio.Eventos.Add(Evento(EstadoServicio.Asignado, sesion, ahora, request.Ubicacion, "Programación confirmada"));
        }

        db.Servicios.Add(servicio);
        await db.SaveChangesAsync(ct);

        if (!gestiona)
            await Avisos.ParaGestoresAsync(db, sesion.UsuarioId, servicio.Id, "Servicio registrado por un auxiliar",
                $"Se registró el servicio #{servicio.Id}, orden {servicio.OrdenServicio}.", ahora, ct);
        else if (confirmar)
            AvisarProgramado(db, servicio, auxiliares.Where(a => a != sesion.UsuarioId), ahora);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Servicio {ServicioId} creado por {UsuarioId}", servicio.Id, sesion.UsuarioId);
        return Results.Created($"/api/v1/servicios/{servicio.Id}", await ConsultarDetalle(db.Servicios.Where(s => s.Id == servicio.Id), ct));
    }

    // Modifica quién y cuándo. En borrador no avisa a nadie; ya confirmado, avisa a quien entra, sale o sigue.
    private static async Task<IResult> Programar(
        int id,
        ProgramacionRequest request,
        IValidator<ProgramacionRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var servicio = await db.Servicios.Include(s => s.Auxiliares).SingleOrDefaultAsync(s => s.Id == id, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado is not (EstadoServicio.Planeado or EstadoServicio.Asignado))
            return Conflicto("La programación solo se puede cambiar antes de iniciar el servicio.");

        var auxiliares = request.AuxiliarIds.Distinct().ToList();
        if (!await SonAuxiliaresActivos(db, auxiliares, ct))
            return Conflicto("Alguno de los auxiliares ya no está disponible.");

        // Solo se valida si ya está confirmado; en borrador se revisa al confirmar.
        if (servicio.Estado == EstadoServicio.Asignado)
        {
            var cruces = await Disponibilidad.CrucesAsync(db, auxiliares, request.InicioProgramado, request.FinProgramado, id, reloj.GetUtcNow(), ct);
            if (cruces.Count > 0)
                return Conflicto(Disponibilidad.Mensaje(cruces));
        }

        var anteriores = servicio.Auxiliares.Select(a => a.UsuarioId).ToList();
        var cambioHorario = servicio.InicioProgramado != request.InicioProgramado || servicio.FinProgramado != request.FinProgramado;

        servicio.InicioProgramado = request.InicioProgramado;
        servicio.FinProgramado = request.FinProgramado;
        servicio.AuxiliaresRequeridos = request.AuxiliaresRequeridos;
        servicio.Auxiliares.RemoveAll(a => !auxiliares.Contains(a.UsuarioId));
        servicio.Auxiliares.AddRange(auxiliares.Except(anteriores).Select(a => new ServicioAuxiliar { UsuarioId = a }));

        var ahora = reloj.GetUtcNow();
        if (servicio.Estado == EstadoServicio.Asignado)
        {
            var salen = anteriores.Except(auxiliares).Where(a => a != sesion.UsuarioId);
            Avisos.Para(db, salen, id, "Te retiraron de un servicio", $"Ya no estás asignado al servicio #{id}, orden {servicio.OrdenServicio}.", ahora);
            AvisarProgramado(db, servicio, auxiliares.Except(anteriores).Where(a => a != sesion.UsuarioId), ahora);
            if (cambioHorario)
                Avisos.Para(db, auxiliares.Intersect(anteriores).Where(a => a != sesion.UsuarioId), id, "Cambió el horario de un servicio",
                    $"El servicio #{id}, orden {servicio.OrdenServicio}, ahora es el {Fecha(request.InicioProgramado)}", ahora);

            // Sin auxiliares vuelve a borrador hasta que se confirme de nuevo.
            if (auxiliares.Count == 0) servicio.Estado = EstadoServicio.Planeado;
        }

        AgregarEvento(db, servicio, Evento(servicio.Estado, sesion, ahora, nota: "Programación modificada"));
        return await GuardarYResponder(db, id, ct);
    }

    // Saca el servicio de borrador: desde aquí los auxiliares lo ven y reciben el aviso.
    private static async Task<IResult> Confirmar(
        int id,
        ConfirmarServicioRequest request,
        IValidator<ConfirmarServicioRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var servicio = await db.Servicios.Include(s => s.Auxiliares).SingleOrDefaultAsync(s => s.Id == id, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado != EstadoServicio.Planeado)
            return Conflicto("Esta programación ya fue confirmada.");
        if (servicio.Auxiliares.Count == 0)
            return Conflicto("Asigna al menos un auxiliar para confirmar la programación.");

        var ahora = reloj.GetUtcNow();
        // El borrador pudo quedar con un auxiliar que después tomó otro servicio a la misma hora.
        var cruces = await Disponibilidad.CrucesAsync(db, servicio.Auxiliares.Select(a => a.UsuarioId).ToList(),
            servicio.InicioProgramado, servicio.FinProgramado, id, ahora, ct);
        if (cruces.Count > 0)
            return Conflicto(Disponibilidad.Mensaje(cruces));

        servicio.Estado = EstadoServicio.Asignado;
        AgregarEvento(db, servicio, Evento(EstadoServicio.Asignado, sesion, ahora, request.Ubicacion, "Programación confirmada"));
        AvisarProgramado(db, servicio, servicio.Auxiliares.Select(a => a.UsuarioId).Where(a => a != sesion.UsuarioId), ahora);

        return await GuardarYResponder(db, id, ct);
    }

    // Queda registrado dónde estaba quien inició el servicio.
    private static async Task<IResult> Iniciar(
        int id,
        IniciarServicioRequest request,
        IValidator<IniciarServicioRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var servicio = await DeResponsable(db, id, sesion, ct);
        if (servicio is null) return NoEncontrado();
        var propio = await db.Set<ServicioAuxiliar>().SingleOrDefaultAsync(a => a.ServicioId == id && a.UsuarioId == sesion.UsuarioId, ct);
        var ahora = reloj.GetUtcNow();

        // Cada auxiliar marca su propio inicio: si el servicio ya está en curso, el que llega después registra su hora.
        if (servicio.Estado == EstadoServicio.EnCurso)
        {
            if (propio is null) return Conflicto("Este servicio ya está en curso.");
            if (propio.InicioReal is not null) return Conflicto("Ya iniciaste este servicio.");
            propio.InicioReal = ahora;
            AgregarEvento(db, servicio, Evento(EstadoServicio.EnCurso, sesion, ahora, request.Ubicacion, "Inició su parte del servicio"));
            return await GuardarYResponder(db, id, ct);
        }

        // El superadministrador puede iniciar sin asignar auxiliares; los demás necesitan la programación confirmada.
        // Se puede iniciar antes de la hora programada: a veces el servicio se adelanta.
        var adminSinAsignar = sesion.Rol == Rol.Superadministrador && servicio.Estado == EstadoServicio.Planeado;
        if (servicio.Estado != EstadoServicio.Asignado && !adminSinAsignar)
            return Conflicto(servicio.Estado == EstadoServicio.Planeado
                ? "Este servicio sigue en borrador. Planeación debe confirmar la programación."
                : "Este servicio no está listo para iniciar.");

        servicio.Estado = EstadoServicio.EnCurso;
        servicio.InicioReal = ahora;
        if (propio is not null) propio.InicioReal = ahora;
        AgregarEvento(db, servicio, Evento(EstadoServicio.EnCurso, sesion, ahora, request.Ubicacion));

        return await GuardarYResponder(db, id, ct);
    }

    // Se viajó a hacer el servicio pero no se pudo hacer.
    private static async Task<IResult> MarcarFallido(
        int id,
        FallidoRequest request,
        IValidator<FallidoRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var servicio = await DeResponsable(db, id, sesion, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado is not (EstadoServicio.Asignado or EstadoServicio.EnCurso))
            return Conflicto("Solo se puede marcar como fallido un servicio asignado o en curso.");

        var ahora = reloj.GetUtcNow();
        servicio.Estado = EstadoServicio.Fallido;
        servicio.FinReal = ahora;
        AgregarEvento(db, servicio, Evento(EstadoServicio.Fallido, sesion, ahora, request.Ubicacion, request.Motivo.Trim()));
        await Avisos.ParaGestoresAsync(db, sesion.UsuarioId, id, "Servicio fallido",
            $"El servicio #{id}, orden {servicio.OrdenServicio}, no se pudo hacer: {request.Motivo.Trim()}", ahora, ct);

        return await GuardarYResponder(db, id, ct);
    }

    // El auxiliar cierra y el servicio queda por aprobar. Si marca recargo, se calcula con las horas reales.
    private static async Task<IResult> Cerrar(
        int id,
        CerrarServicioRequest request,
        IValidator<CerrarServicioRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        CalculoRecargo calculo,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var servicio = await DeResponsable(db, id, sesion, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado != EstadoServicio.EnCurso)
            return Conflicto("Solo se puede cerrar un servicio en curso.");

        if (!await db.ServicioFotos.AnyAsync(f => f.ServicioId == id, ct))
            return Conflicto("Agrega al menos una foto del registro fotográfico.");

        var ahora = reloj.GetUtcNow();
        servicio.Estado = EstadoServicio.Cerrado;
        servicio.FinReal = ahora;
        servicio.Actividades = request.Actividades.Trim();
        servicio.Comentarios = request.Comentarios.Trim();
        await AplicarRecargoAsync(db, servicio, request.GeneraRecargo, calculo, ct);
        AgregarEvento(db, servicio, Evento(EstadoServicio.Cerrado, sesion, ahora, request.Ubicacion));
        await Avisos.ParaGestoresAsync(db, sesion.UsuarioId, id, "Servicio por aprobar",
            $"El servicio #{id}, orden {servicio.OrdenServicio}, se cerró y espera tu aprobación.", ahora, ct);

        return await GuardarYResponder(db, id, ct);
    }

    // Cuánto daría el recargo si el servicio se cerrara ahora. No guarda nada.
    private static async Task<IResult> EstimarRecargo(int id, SesionActual sesion, AppDbContext db, CalculoRecargo calculo, TimeProvider reloj, CancellationToken ct)
    {
        var servicio = await DeResponsable(db, id, sesion, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado != EstadoServicio.EnCurso || servicio.InicioReal is not { } inicio)
            return Conflicto("El recargo se estima mientras el servicio está en curso.");

        var salarios = await db.Set<ServicioAuxiliar>().Where(a => a.ServicioId == id)
            .Select(a => new { a.UsuarioId, a.Usuario.Salario, a.InicioReal }).ToListAsync(ct);
        var ahora = reloj.GetUtcNow();
        var propio = salarios.FirstOrDefault(a => a.UsuarioId == sesion.UsuarioId);
        // El auxiliar ve su propio recargo, contado desde su inicio; quien no está asignado ve el del servicio.
        var desde = propio is not null ? InicioDe(propio.InicioReal, inicio) : inicio;
        var resultado = calculo.Calcular(desde, ahora, propio is not null ? propio.Salario : salarios.Max(a => a.Salario));
        var valor = resultado is null ? null : propio is not null ? resultado.ValorPara(propio.Salario) : resultado.ValorFijo;

        return Results.Ok(new RecargoEstimado(desde, ahora, resultado?.Clase, resultado?.Horas ?? 0, valor,
            resultado is { ValorFijo: null }));
    }

    // Antes de aprobar, coordinación corrige lo que el auxiliar registró mal. El recargo se recalcula.
    private static async Task<IResult> CorregirCierre(
        int id,
        CorregirCierreRequest request,
        IValidator<CorregirCierreRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        CalculoRecargo calculo,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var servicio = await db.Servicios.SingleOrDefaultAsync(s => s.Id == id, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado != EstadoServicio.Cerrado)
            return Conflicto("Solo se puede corregir un servicio que está por aprobar.");

        servicio.Actividades = request.Actividades.Trim();
        servicio.Comentarios = request.Comentarios.Trim();
        servicio.InicioReal = request.InicioReal;
        servicio.FinReal = request.FinReal;
        await AplicarRecargoAsync(db, servicio, request.GeneraRecargo, calculo, ct);
        AgregarEvento(db, servicio, Evento(EstadoServicio.Cerrado, sesion, reloj.GetUtcNow(), nota: "Cierre corregido por planeación"));

        return await GuardarYResponder(db, id, ct);
    }

    // Al aprobar se recalcula el recargo con las reglas vigentes, por si cambiaron desde el cierre.
    private static async Task<IResult> Aprobar(int id, SesionActual sesion, AppDbContext db, CalculoRecargo calculo, TimeProvider reloj, CancellationToken ct)
    {
        var servicio = await db.Servicios.Include(s => s.Auxiliares).SingleOrDefaultAsync(s => s.Id == id, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado != EstadoServicio.Cerrado)
            return Conflicto("Solo se puede aprobar un servicio que está por aprobar.");

        await AplicarRecargoAsync(db, servicio, servicio.GeneraRecargo == true, calculo, ct);
        var ahora = reloj.GetUtcNow();
        servicio.Estado = EstadoServicio.Aprobado;
        AgregarEvento(db, servicio, Evento(EstadoServicio.Aprobado, sesion, ahora));
        Avisos.Para(db, servicio.Auxiliares.Select(a => a.UsuarioId).Where(a => a != sesion.UsuarioId), id,
            "Servicio aprobado", $"Planeación aprobó el servicio #{id}, orden {servicio.OrdenServicio}.", ahora);

        return await GuardarYResponder(db, id, ct);
    }

    // Superadministrador: vuelve a abrir un servicio terminado para corregirlo. Cerrado o aprobado vuelve a "En curso"
    // y se cierra otra vez (el recargo se recalcula); fallido o cancelado vuelve a programado. Queda en el historial.
    private static async Task<IResult> Reabrir(
        int id,
        ReabrirServicioRequest request,
        IValidator<ReabrirServicioRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var servicio = await db.Servicios.Include(s => s.Auxiliares).SingleOrDefaultAsync(s => s.Id == id, ct);
        if (servicio is null) return NoEncontrado();
        if (!servicio.Estado.Terminado())
            return Conflicto("Este servicio todavía está abierto.");

        var vuelveACurso = servicio.Estado is EstadoServicio.Cerrado or EstadoServicio.Aprobado || servicio.InicioReal is not null;
        servicio.Estado = vuelveACurso ? EstadoServicio.EnCurso
            : servicio.Auxiliares.Count > 0 ? EstadoServicio.Asignado : EstadoServicio.Planeado;
        servicio.FinReal = null;
        servicio.RecargoClase = null;
        servicio.RecargoHoras = null;
        servicio.RecargoValor = null;
        foreach (var auxiliar in servicio.Auxiliares)
        {
            auxiliar.RecargoClase = null;
            auxiliar.RecargoHoras = null;
            auxiliar.RecargoValor = null;
        }

        var ahora = reloj.GetUtcNow();
        AgregarEvento(db, servicio, Evento(servicio.Estado, sesion, ahora, nota: $"Reabierto: {request.Motivo.Trim()}"));
        Avisos.Para(db, servicio.Auxiliares.Select(a => a.UsuarioId).Where(a => a != sesion.UsuarioId), id, "Servicio reabierto",
            vuelveACurso
                ? $"Se reabrió el servicio #{id}, orden {servicio.OrdenServicio}, para corregir el cierre. Ciérralo de nuevo."
                : $"Se volvió a habilitar el servicio #{id}, orden {servicio.OrdenServicio}.", ahora);

        return await GuardarYResponder(db, id, ct);
    }

    private static async Task<IResult> Cancelar(
        int id,
        CancelarServicioRequest request,
        IValidator<CancelarServicioRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var servicio = await db.Servicios.Include(s => s.Auxiliares).SingleOrDefaultAsync(s => s.Id == id, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado.Terminado())
            return Conflicto("Este servicio ya terminó.");

        var ahora = reloj.GetUtcNow();
        // En borrador el auxiliar nunca se enteró, así que no se le avisa.
        if (servicio.Estado != EstadoServicio.Planeado)
            Avisos.Para(db, servicio.Auxiliares.Select(a => a.UsuarioId).Where(a => a != sesion.UsuarioId), id,
                "Servicio cancelado", $"Se canceló el servicio #{id}, orden {servicio.OrdenServicio}: {request.Motivo.Trim()}", ahora);
        servicio.Estado = EstadoServicio.Cancelado;
        AgregarEvento(db, servicio, Evento(EstadoServicio.Cancelado, sesion, ahora, nota: request.Motivo.Trim()));

        return await GuardarYResponder(db, id, ct);
    }

    // Borra el servicio con su historial, auxiliares, fotos y transportes. A diferencia de cancelar, no deja rastro.
    private static async Task<IResult> Eliminar(int id, SesionActual sesion, AppDbContext db, FotosAlmacen almacen, ILogger<Program> logger, CancellationToken ct)
    {
        var servicio = await db.Servicios.Include(s => s.Fotos).Include(s => s.Transportes).SingleOrDefaultAsync(s => s.Id == id, ct);
        if (servicio is null) return NoEncontrado();

        var archivos = servicio.Fotos.Select(f => f.Archivo).Concat(servicio.Transportes.Select(t => t.Archivo)).ToList();
        // Sin el servicio, sus avisos llevarían a una pantalla vacía.
        db.Notificaciones.RemoveRange(await db.Notificaciones.Where(n => n.ServicioId == id).ToListAsync(ct));
        db.Servicios.Remove(servicio);
        await db.SaveChangesAsync(ct);

        foreach (var archivo in archivos)
            almacen.Eliminar(archivo);

        logger.LogInformation("Servicio {ServicioId} eliminado por {UsuarioId}", id, sesion.UsuarioId);
        return Results.NoContent();
    }

    private static async Task<IResult> SubirFoto(
        int id,
        IFormFile foto,
        SesionActual sesion,
        AppDbContext db,
        FotosAlmacen almacen,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var servicio = await DeResponsable(db, id, sesion, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado != EstadoServicio.EnCurso)
            return Conflicto("Solo se pueden agregar fotos a un servicio en curso.");
        if (await db.ServicioFotos.CountAsync(f => f.ServicioId == id, ct) >= ServicioReglas.FotosMaximas)
            return Conflicto($"Se admiten máximo {ServicioReglas.FotosMaximas} fotos.");

        var imagen = await LeerImagenAsync(foto, ct);
        if (imagen.Error is not null) return Conflicto(imagen.Error);

        var registro = new ServicioFoto
        {
            ServicioId = id,
            Archivo = await almacen.GuardarAsync(imagen.Contenido!, imagen.Extension!, ct),
            TipoContenido = imagen.TipoContenido!,
            SubidaPorId = sesion.UsuarioId,
            SubidaEn = reloj.GetUtcNow()
        };
        db.ServicioFotos.Add(registro);
        await db.SaveChangesAsync(ct);

        return Results.Created($"/api/v1/servicios/{id}/fotos/{registro.Id}", registro.Id);
    }

    // Mientras está en curso se puede quitar una foto, por ejemplo al corregir un servicio reabierto.
    private static async Task<IResult> EliminarFoto(int id, int fotoId, SesionActual sesion, AppDbContext db, FotosAlmacen almacen, CancellationToken ct)
    {
        var servicio = await DeResponsable(db, id, sesion, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado != EstadoServicio.EnCurso)
            return Conflicto("Solo se pueden quitar fotos de un servicio en curso.");

        var foto = await db.ServicioFotos.SingleOrDefaultAsync(f => f.Id == fotoId && f.ServicioId == id, ct);
        if (foto is null) return NoEncontrado();

        db.ServicioFotos.Remove(foto);
        await db.SaveChangesAsync(ct);
        almacen.Eliminar(foto.Archivo);
        return Results.NoContent();
    }

    private static async Task<IResult> ObtenerFoto(int id, int fotoId, SesionActual sesion, AppDbContext db, FotosAlmacen almacen, CancellationToken ct)
    {
        var foto = await Visibles(db, sesion).AsNoTracking()
            .Where(s => s.Id == id)
            .SelectMany(s => s.Fotos)
            .SingleOrDefaultAsync(f => f.Id == fotoId, ct);

        return foto is null ? NoEncontrado() : Results.File(almacen.Ruta(foto.Archivo), foto.TipoContenido);
    }

    // Evidencia del taxi o carro de plataforma: medio, valor y foto del recibo o pantallazo.
    private static async Task<IResult> SubirTransporte(
        int id,
        IFormFile foto,
        [Microsoft.AspNetCore.Mvc.FromForm] MedioTransporte medio,
        [Microsoft.AspNetCore.Mvc.FromForm] decimal valor,
        SesionActual sesion,
        AppDbContext db,
        FotosAlmacen almacen,
        TimeProvider reloj,
        CancellationToken ct)
    {
        if (!Enum.IsDefined(medio)) return Conflicto("Selecciona el medio de transporte.");
        if (valor is <= 0 or > ServicioReglas.TransporteMaxValor) return Conflicto("Escribe un valor válido.");

        var servicio = await DeResponsable(db, id, sesion, ct);
        if (servicio is null) return NoEncontrado();
        if (servicio.Estado is not (EstadoServicio.Asignado or EstadoServicio.EnCurso or EstadoServicio.Cerrado or EstadoServicio.Fallido))
            return Conflicto("El transporte se registra mientras el servicio está asignado, en curso o por aprobar.");
        if (await db.ServicioTransportes.CountAsync(t => t.ServicioId == id, ct) >= ServicioReglas.TransportesMaximos)
            return Conflicto($"Se admiten máximo {ServicioReglas.TransportesMaximos} transportes.");

        var imagen = await LeerImagenAsync(foto, ct);
        if (imagen.Error is not null) return Conflicto(imagen.Error);

        var registro = new ServicioTransporte
        {
            ServicioId = id,
            Medio = medio,
            Valor = Math.Round(valor, 0),
            Archivo = await almacen.GuardarAsync(imagen.Contenido!, imagen.Extension!, ct),
            TipoContenido = imagen.TipoContenido!,
            UsuarioId = sesion.UsuarioId,
            Fecha = reloj.GetUtcNow()
        };
        db.ServicioTransportes.Add(registro);
        await db.SaveChangesAsync(ct);

        return Results.Ok(await ConsultarDetalle(db.Servicios.Where(s => s.Id == id), ct));
    }

    private static async Task<IResult> ObtenerFotoTransporte(int id, int transporteId, SesionActual sesion, AppDbContext db, FotosAlmacen almacen, CancellationToken ct)
    {
        var transporte = await Visibles(db, sesion).AsNoTracking()
            .Where(s => s.Id == id)
            .SelectMany(s => s.Transportes)
            .SingleOrDefaultAsync(t => t.Id == transporteId, ct);

        return transporte is null ? NoEncontrado() : Results.File(almacen.Ruta(transporte.Archivo), transporte.TipoContenido);
    }

    private static async Task<(byte[]? Contenido, string? TipoContenido, string? Extension, string? Error)> LeerImagenAsync(IFormFile foto, CancellationToken ct)
    {
        if (foto.Length is 0 or > ServicioReglas.FotoMaxBytes)
            return (null, null, null, "La foto debe pesar máximo 10 MB.");

        using var memoria = new MemoryStream();
        await foto.CopyToAsync(memoria, ct);
        var contenido = memoria.ToArray();

        return FotosAlmacen.DetectarImagen(contenido) is { } tipo
            ? (contenido, tipo.TipoContenido, tipo.Extension, null)
            : (null, null, null, "La foto debe ser JPG o PNG.");
    }

    // El servicio guarda el recargo desde el primer inicio, como resumen. Cada auxiliar tiene el suyo, contado desde su
    // propio inicio: quien llega después no cobra el tiempo que no trabajó. Nocturno, dominical y festivo son valor fijo;
    // la hora extra depende del salario de cada uno.
    private static async Task AplicarRecargoAsync(AppDbContext db, Servicio servicio, bool genera, CalculoRecargo calculo, CancellationToken ct)
    {
        var auxiliares = await db.Set<ServicioAuxiliar>().Include(a => a.Usuario).Where(a => a.ServicioId == servicio.Id).ToListAsync(ct);
        var calcula = genera && servicio.InicioReal is not null && servicio.FinReal is not null;
        var resultado = calcula ? calculo.Calcular(servicio.InicioReal!.Value, servicio.FinReal!.Value, auxiliares.Max(a => a.Usuario.Salario)) : null;
        servicio.GeneraRecargo = genera;
        servicio.RecargoClase = resultado?.Clase;
        servicio.RecargoHoras = resultado?.Horas;
        servicio.RecargoValor = resultado?.ValorFijo;

        foreach (var auxiliar in auxiliares)
        {
            var propio = calcula
                ? calculo.Calcular(InicioDe(auxiliar.InicioReal, servicio.InicioReal!.Value), servicio.FinReal!.Value, auxiliar.Usuario.Salario)
                : null;
            auxiliar.RecargoClase = propio?.Clase;
            auxiliar.RecargoHoras = propio?.Horas;
            auxiliar.RecargoValor = propio?.ValorPara(auxiliar.Usuario.Salario);
        }
    }

    // Inicio de una persona: el que marcó, pero nunca antes del inicio del servicio (Planeación puede corregir ese inicio).
    // Si no marcó, se toma el del servicio.
    private static DateTimeOffset InicioDe(DateTimeOffset? propio, DateTimeOffset servicio) =>
        propio is { } p && p > servicio ? p : servicio;

    private static void AvisarProgramado(AppDbContext db, Servicio servicio, IEnumerable<int> auxiliares, DateTimeOffset ahora) =>
        Avisos.Para(db, auxiliares, servicio.Id, "Tienes un servicio programado",
            $"Servicio #{servicio.Id}, orden {servicio.OrdenServicio}, el {Fecha(servicio.InicioProgramado)}", ahora);

    // Hora de Colombia, igual sin importar la configuración regional del servidor.
    private static string Fecha(DateTimeOffset fecha) =>
        fecha.ToOffset(TimeSpan.FromHours(-5)).ToString("d 'de' MMMM 'a las' h:mm tt", new System.Globalization.CultureInfo("es-CO"));

    // El operativo ve lo asignado a él, pero no los borradores; Planeación, Control y superadministrador ven todo.
    // Con el filtro regional activo, Planeación ve solo los servicios de su sede y los que creó.
    private static IQueryable<Servicio> Visibles(AppDbContext db, SesionActual sesion)
    {
        if (!sesion.Tiene(Permiso.VerTodosLosServicios))
            return db.Servicios.Where(s => s.Estado != EstadoServicio.Planeado && s.Auxiliares.Any(a => a.UsuarioId == sesion.UsuarioId));
        return sesion.SedeFiltro is { } sede
            ? db.Servicios.Where(s => s.CreadoPorId == sesion.UsuarioId || s.Auxiliares.Any(a => a.Usuario.SedeId == sede))
            : db.Servicios;
    }

    // Coordinación puede actuar sobre cualquier servicio; el auxiliar, solo sobre los suyos ya confirmados.
    private static Task<Servicio?> DeResponsable(AppDbContext db, int id, SesionActual sesion, CancellationToken ct) =>
        sesion.Tiene(Permiso.GestionarServicios)
            ? db.Servicios.SingleOrDefaultAsync(s => s.Id == id, ct)
            : db.Servicios.SingleOrDefaultAsync(s => s.Id == id && s.Estado != EstadoServicio.Planeado && s.Auxiliares.Any(a => a.UsuarioId == sesion.UsuarioId), ct);

    private static async Task<bool> SonAuxiliaresActivos(AppDbContext db, List<int> ids, CancellationToken ct) =>
        ids.Count == 0 || await db.Usuarios.CountAsync(u => ids.Contains(u.Id) && u.Activo && u.Rol == Rol.Operativo, ct) == ids.Count;

    private static ServicioEvento Evento(EstadoServicio etapa, SesionActual sesion, DateTimeOffset fecha, Ubicacion? ubicacion = null, string? nota = null) => new()
    {
        Etapa = etapa,
        UsuarioId = sesion.UsuarioId,
        Fecha = fecha,
        Latitud = ubicacion?.Latitud,
        Longitud = ubicacion?.Longitud,
        Nota = nota is { Length: > ServicioReglas.MotivoMaxLongitud } ? nota[..ServicioReglas.MotivoMaxLongitud] : nota
    };

    private static void AgregarEvento(AppDbContext db, Servicio servicio, ServicioEvento evento)
    {
        evento.ServicioId = servicio.Id;
        db.Add(evento);
    }

    private static async Task<IResult> GuardarYResponder(AppDbContext db, int id, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflicto("Otra persona acaba de cambiar este servicio. Actualiza e intenta de nuevo.");
        }

        return Results.Ok(await ConsultarDetalle(db.Servicios.Where(s => s.Id == id), ct));
    }

    private static async Task<ServicioDetalle?> ConsultarDetalle(IQueryable<Servicio> consulta, CancellationToken ct)
    {
        var s = await consulta.AsNoTracking().AsSplitQuery()
            .Include(x => x.Cliente).Include(x => x.Ciudad).Include(x => x.TipoDocumento).Include(x => x.CreadoPor)
            .Include(x => x.Auxiliares).ThenInclude(a => a.Usuario).ThenInclude(u => u.Sede)
            .Include(x => x.Eventos).ThenInclude(e => e.Usuario)
            .Include(x => x.Fotos)
            .Include(x => x.Transportes).ThenInclude(t => t.Usuario)
            .SingleOrDefaultAsync(ct);
        if (s is null) return null;

        var auxiliares = s.Auxiliares.OrderBy(a => a.Usuario.Nombres).ToList();
        var recargo = s.RecargoClase is { } clase
            ? new RecargoServicio(clase, s.RecargoHoras ?? 0, s.RecargoValor,
                auxiliares.Select(a => new RecargoAuxiliar(a.Usuario.Nombres, a.RecargoValor, a.RecargoClase, a.RecargoHoras)).ToList())
            : null;

        return new ServicioDetalle(
            s.Id, s.Estado, s.Cliente.Nombre, s.Ciudad.Nombre, s.TipoDocumento.Nombre, s.OrdenServicio,
            s.InicioProgramado, s.FinProgramado, s.InicioReal, s.FinReal,
            s.CreadoPor.Nombres, s.CreadoEn,
            s.Actividades, s.Comentarios, s.GeneraRecargo, recargo,
            s.AuxiliaresRequeridos,
            auxiliares.Select(a => new AuxiliarResumen(a.UsuarioId, a.Usuario.Nombres, a.Usuario.FechaIngreso, a.Usuario.Sede?.Nombre, Inicio: a.InicioReal)).ToList(),
            s.Eventos.OrderBy(e => e.Fecha).ThenBy(e => e.Id)
                .Select(e => new EventoServicio(
                    e.Etapa, e.Usuario.Nombres, e.Fecha,
                    e.Latitud == null || e.Longitud == null ? null : new Ubicacion(e.Latitud.Value, e.Longitud.Value),
                    e.Nota))
                .ToList(),
            s.Fotos.OrderBy(f => f.Id).Select(f => f.Id).ToList(),
            s.Transportes.OrderBy(t => t.Fecha).Select(t => new TransporteServicio(t.Id, t.Medio, t.Valor, t.Usuario.Nombres, t.Fecha)).ToList());
    }

    private static IResult NoEncontrado() =>
        Results.Problem(title: "No encontramos este servicio.", statusCode: StatusCodes.Status404NotFound);

    private static IResult Conflicto(string mensaje) =>
        Results.Problem(title: mensaje, statusCode: StatusCodes.Status409Conflict);
}
