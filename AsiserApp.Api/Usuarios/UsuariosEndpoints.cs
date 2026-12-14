using AsiserApp.Api.Auth;
using AsiserApp.Api.Domain;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Api.Servicios;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using AsiserApp.Shared.Usuarios;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AsiserApp.Api.Usuarios;

public static class UsuariosEndpoints
{
    public static RouteGroupBuilder MapUsuariosEndpoints(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/auxiliares", ListarAuxiliares).Requiere(Permiso.GestionarServicios);
        grupo.MapGet("/", Listar).Requiere(Permiso.GestionarUsuarios);
        grupo.MapGet("/{id:int}", Obtener).Requiere(Permiso.GestionarUsuarios);
        grupo.MapPost("/", Crear).Requiere(Permiso.GestionarUsuarios);
        grupo.MapPut("/{id:int}", Actualizar).Requiere(Permiso.GestionarUsuarios);
        grupo.MapDelete("/{id:int}", Eliminar).Requiere(Permiso.Eliminar);
        return grupo;
    }

    // Con desde/hasta marca quién ya tiene otro servicio en ese horario; excluir es el servicio que se está editando.
    private static async Task<List<AuxiliarResumen>> ListarAuxiliares(
        AppDbContext db, TimeProvider reloj, CancellationToken ct,
        DateTimeOffset? desde = null, DateTimeOffset? hasta = null, int? excluir = null)
    {
        var auxiliares = await db.Usuarios.AsNoTracking()
            .Where(u => u.Activo && u.Rol == Rol.Operativo)
            .OrderBy(u => u.Nombres)
            .Select(u => new AuxiliarResumen(u.Id, u.Nombres, u.FechaIngreso, u.Sede == null ? null : u.Sede.Nombre, null, null))
            .ToListAsync(ct);

        if (desde is null || hasta is null) return auxiliares;

        var cruces = await Disponibilidad.CrucesAsync(db, auxiliares.Select(a => a.Id).ToList(), desde.Value, hasta.Value, excluir, reloj.GetUtcNow(), ct);
        var porAuxiliar = cruces.GroupBy(c => c.UsuarioId).ToDictionary(g => g.Key, g => g.First());
        return auxiliares
            .Select(a => porAuxiliar.TryGetValue(a.Id, out var cruce) ? a with { Ocupado = $"Ocupado {Disponibilidad.Describir(cruce)}" } : a)
            .ToList();
    }

    private static async Task<PaginaResponse<UsuarioDetalle>> Listar(
        SesionActual sesion, AppDbContext db, CancellationToken ct, string? buscar = null, Rol? rol = null, bool? activo = null, int pagina = 1, int tamano = 50)
    {
        var consulta = db.Usuarios.AsNoTracking();
        if (rol is not null)
            consulta = consulta.Where(u => u.Rol == rol);
        if (activo is not null)
            consulta = consulta.Where(u => u.Activo == activo);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var texto = buscar.Trim();
            consulta = consulta.Where(u => u.Nombres.Contains(texto) || u.Cedula.Contains(texto));
        }

        // Hasta 500 por página: la app trae todo el personal de una vez y filtra en el celular.
        tamano = Math.Clamp(tamano, 1, 500);
        var total = await consulta.CountAsync(ct);
        var items = await consulta
            .OrderBy(u => u.Nombres)
            .Skip((Math.Max(pagina, 1) - 1) * tamano)
            .Take(tamano)
            .Select(Proyeccion)
            .ToListAsync(ct);

        return new PaginaResponse<UsuarioDetalle>(items.Select(u => ParaSesion(u, sesion)).ToList(), total);
    }

    private static async Task<IResult> Obtener(int id, SesionActual sesion, AppDbContext db, CancellationToken ct)
    {
        var usuario = await db.Usuarios.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(Proyeccion)
            .SingleOrDefaultAsync(ct);

        return usuario is null ? NoEncontrado() : Results.Ok(ParaSesion(usuario, sesion));
    }

    private static async Task<IResult> Crear(
        CrearUsuarioRequest request,
        IValidator<CrearUsuarioRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        IPasswordHasher<Usuario> hasher,
        TimeProvider reloj,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        if (!sesion.Rol.PuedeAdministrar(request.Rol))
            return SinPermisoRol(request.Rol);

        // Fecha de ingreso y salario solo los pone Control o el superadministrador.
        var nomina = sesion.Tiene(Permiso.EditarNomina);
        if (!nomina)
            request = request with { FechaIngreso = null, Salario = null };
        else if (FaltaNomina(request.Rol, request.FechaIngreso, request.Salario) is { } faltaCrear)
            return faltaCrear;

        var cedula = request.Cedula.Trim();
        if (await db.Usuarios.AnyAsync(u => u.Cedula == cedula, ct))
            return Results.Problem(title: "Esta cédula ya está registrada.", statusCode: StatusCodes.Status409Conflict);
        if (request.SedeId is not null && !await SedeValidaAsync(db, request.SedeId, ct))
            return Results.Problem(title: "La sede seleccionada ya no está disponible.", statusCode: StatusCodes.Status409Conflict);

        var usuario = new Usuario
        {
            Nombres = request.Nombres.Trim(),
            Cedula = cedula,
            Rol = request.Rol,
            // Sin cédula real no puede ingresar: queda inactivo hasta que el administrador la ponga.
            Activo = !AuthReglas.EsCedulaProvisional(cedula),
            CreadoUtc = reloj.GetUtcNow().UtcDateTime
        };
        AsignarDatos(usuario, request.FechaIngreso, request.Salario, request.SedeId, request.Area, request.Cargo, request.Ciudad);
        usuario.ClaveHash = hasher.HashPassword(usuario, request.Clave);

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);

        return Results.Created($"/api/v1/usuarios/{usuario.Id}", await DetalleAsync(db, usuario.Id, ct));
    }

    private static async Task<IResult> Actualizar(
        int id,
        ActualizarUsuarioRequest request,
        IValidator<ActualizarUsuarioRequest> validador,
        SesionActual sesion,
        AppDbContext db,
        IPasswordHasher<Usuario> hasher,
        CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var usuario = await db.Usuarios.SingleOrDefaultAsync(u => u.Id == id, ct);
        if (usuario is null) return NoEncontrado();

        // Sin esto, alguien de Planeación podría tomar una cuenta de nivel superior o subirse de rol.
        if (!sesion.Rol.PuedeAdministrar(usuario.Rol))
            return SinPermisoRol(usuario.Rol);
        if (!sesion.Rol.PuedeAdministrar(request.Rol))
            return SinPermisoRol(request.Rol);

        // Fecha de ingreso y salario solo los cambia Control o el superadministrador; para los demás se conservan.
        if (!sesion.Tiene(Permiso.EditarNomina))
            request = request with { FechaIngreso = usuario.FechaIngreso, Salario = usuario.Salario };
        else if (FaltaNomina(request.Rol, request.FechaIngreso, request.Salario) is { } faltaEditar)
            return faltaEditar;

        // Evita que alguien se deje a sí mismo sin acceso.
        if (id == sesion.UsuarioId && (!request.Activo || request.Rol != usuario.Rol))
            return Results.Problem(title: "No puedes cambiar tu propio rol ni desactivarte.", statusCode: StatusCodes.Status409Conflict);

        // Un auxiliar con servicios pendientes no puede salir de la operación sin reasignarlos.
        var dejaDeSerAuxiliar = usuario.Rol == Rol.Operativo && (!request.Activo || request.Rol != Rol.Operativo);
        if (dejaDeSerAuxiliar && await db.Servicios.AnyAsync(s =>
                (s.Estado == EstadoServicio.Asignado || s.Estado == EstadoServicio.EnCurso) &&
                s.Auxiliares.Any(a => a.UsuarioId == id), ct))
            return Results.Problem(title: "Este auxiliar tiene servicios pendientes. Reasígnalos primero.", statusCode: StatusCodes.Status409Conflict);

        if (request.SedeId is not null && request.SedeId != usuario.SedeId && !await SedeValidaAsync(db, request.SedeId, ct))
            return Results.Problem(title: "La sede seleccionada ya no está disponible.", statusCode: StatusCodes.Status409Conflict);

        // La cédula es el usuario de ingreso: solo el administrador la corrige.
        var cedulaNueva = request.Cedula?.Trim();
        var cambiaCedula = !string.IsNullOrEmpty(cedulaNueva) && cedulaNueva != usuario.Cedula;
        if (cambiaCedula)
        {
            if (sesion.Rol != Rol.Superadministrador)
                return Results.Problem(title: "Solo el superadministrador puede cambiar la cédula.", statusCode: StatusCodes.Status403Forbidden);
            if (await db.Usuarios.AnyAsync(u => u.Cedula == cedulaNueva && u.Id != id, ct))
                return Results.Problem(title: "Esta cédula ya está registrada.", statusCode: StatusCodes.Status409Conflict);
            usuario.Cedula = cedulaNueva!;
        }

        if (request.Activo && AuthReglas.EsCedulaProvisional(usuario.Cedula))
            return Results.Problem(title: "Pon la cédula real antes de activar a esta persona.", statusCode: StatusCodes.Status409Conflict);

        usuario.Nombres = request.Nombres.Trim();
        usuario.Rol = request.Rol;
        usuario.Activo = request.Activo;
        AsignarDatos(usuario, request.FechaIngreso, request.Salario, request.SedeId, request.Area, request.Cargo, request.Ciudad);
        if (!string.IsNullOrEmpty(request.Clave))
            usuario.ClaveHash = hasher.HashPassword(usuario, request.Clave);
        else if (cambiaCedula)
            // Al poner la cédula real, la clave inicial es esa misma cédula.
            usuario.ClaveHash = hasher.HashPassword(usuario, usuario.Cedula);

        await db.SaveChangesAsync(ct);
        return Results.Ok(await DetalleAsync(db, usuario.Id, ct));
    }

    // Quien ya aparece en un servicio se conserva para no perder el historial; se puede desactivar.
    private static async Task<IResult> Eliminar(int id, SesionActual sesion, AppDbContext db, CancellationToken ct)
    {
        if (id == sesion.UsuarioId)
            return Results.Problem(title: "No puedes eliminar tu propio usuario.", statusCode: StatusCodes.Status409Conflict);

        var usuario = await db.Usuarios.SingleOrDefaultAsync(u => u.Id == id, ct);
        if (usuario is null) return NoEncontrado();

        var tieneHistorial = await db.Servicios.AnyAsync(s => s.CreadoPorId == id, ct)
            || await db.Set<ServicioAuxiliar>().AnyAsync(a => a.UsuarioId == id, ct)
            || await db.Set<ServicioEvento>().AnyAsync(e => e.UsuarioId == id, ct)
            || await db.ServicioFotos.AnyAsync(f => f.SubidaPorId == id, ct)
            || await db.ServicioTransportes.AnyAsync(t => t.UsuarioId == id, ct);
        if (tieneHistorial)
            return Results.Problem(title: "Este usuario tiene servicios en su historial. Desactívalo en lugar de eliminarlo.", statusCode: StatusCodes.Status409Conflict);

        db.Usuarios.Remove(usuario);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static readonly System.Linq.Expressions.Expression<Func<Usuario, UsuarioDetalle>> Proyeccion = u =>
        new UsuarioDetalle(u.Id, u.Nombres, u.Cedula, u.Rol, u.Activo, u.FechaIngreso, u.Salario, u.SedeId, u.Sede == null ? null : u.Sede.Nombre,
            u.Area, u.Cargo, u.Ciudad);

    private static Task<UsuarioDetalle> DetalleAsync(AppDbContext db, int id, CancellationToken ct) =>
        db.Usuarios.AsNoTracking().Where(u => u.Id == id).Select(Proyeccion).SingleAsync(ct);

    private static void AsignarDatos(Usuario usuario, DateOnly? ingreso, decimal? salario, int? sedeId, string? area, string? cargo, string? ciudad)
    {
        usuario.FechaIngreso = ingreso;
        usuario.Salario = salario;
        usuario.SedeId = sedeId;
        usuario.Area = Limpio(area);
        usuario.Cargo = Limpio(cargo);
        usuario.Ciudad = Limpio(ciudad);
    }

    private static string? Limpio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static Task<bool> SedeValidaAsync(AppDbContext db, int? sedeId, CancellationToken ct) =>
        db.Catalogos.AnyAsync(c => c.Id == sedeId && c.Tipo == TipoCatalogo.Sede && c.Activo, ct);

    private static IResult SinPermisoRol(Rol rol) =>
        Results.Problem(title: $"No puedes crear ni editar usuarios con rol {rol.Nombre()}.", statusCode: StatusCodes.Status403Forbidden);

    // El salario es dato de nómina: solo lo ve quien lo puede editar.
    private static UsuarioDetalle ParaSesion(UsuarioDetalle u, SesionActual sesion) =>
        sesion.Tiene(Permiso.EditarNomina) ? u : u with { Salario = null };

    // Al operativo, quien maneja la nómina le debe poner fecha de ingreso (experticia) y salario (horas extra).
    private static IResult? FaltaNomina(Rol rol, DateOnly? ingreso, decimal? salario)
    {
        if (rol != Rol.Operativo) return null;
        var errores = new Dictionary<string, string[]>();
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5));
        if (UsuarioReglas.ValidarFechaIngreso(ingreso, hoy) is { } e1) errores["FechaIngreso"] = [e1];
        if (UsuarioReglas.ValidarSalario(salario) is { } e2) errores["Salario"] = [e2];
        return errores.Count == 0 ? null : Results.ValidationProblem(errores);
    }

    private static IResult NoEncontrado() =>
        Results.Problem(title: "No encontramos este usuario.", statusCode: StatusCodes.Status404NotFound);
}
