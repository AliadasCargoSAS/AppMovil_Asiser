using AsiserApp.Api.Auth;
using AsiserApp.Api.Domain;
using AsiserApp.Api.Infrastructure;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Servicios;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace AsiserApp.Api.Catalogos;

public static class CatalogosEndpoints
{
    public static RouteGroupBuilder MapCatalogosEndpoints(this RouteGroupBuilder grupo)
    {
        grupo.MapGet("/", Obtener);
        // Módulo de clientes. Más adelante también llegarán de la base de Comercial.
        grupo.MapGet("/clientes", ListarClientes).Requiere(Permiso.GestionarServicios);
        grupo.MapPost("/clientes", CrearCliente).Requiere(Permiso.GestionarServicios);
        grupo.MapPut("/clientes/{id:int}", ActualizarCliente).Requiere(Permiso.GestionarServicios);
        grupo.MapPost("/sedes", CrearSede).Requiere(Permiso.GestionarUsuarios);
        return grupo;
    }

    private static async Task<CatalogosResponse> Obtener(AppDbContext db, CancellationToken ct)
    {
        var items = await db.Catalogos.AsNoTracking()
            .Where(c => c.Activo)
            .OrderBy(c => c.Nombre)
            .Select(c => new { c.Tipo, Item = new CatalogoItem(c.Id, c.Nombre, c.Nit) })
            .ToListAsync(ct);

        List<CatalogoItem> De(TipoCatalogo tipo) => items.Where(i => i.Tipo == tipo).Select(i => i.Item).ToList();

        return new CatalogosResponse(De(TipoCatalogo.Cliente), De(TipoCatalogo.Ciudad), De(TipoCatalogo.TipoDocumento), De(TipoCatalogo.Sede));
    }

    private static async Task<IResult> CrearCliente(CrearClienteRequest request, IValidator<CrearClienteRequest> validador, AppDbContext db, CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var nit = request.Nit.Trim();
        var nombre = request.Nombre.Trim();
        if (await db.Catalogos.AnyAsync(c => c.Tipo == TipoCatalogo.Cliente && c.Nit == nit, ct))
            return Conflicto("Ya existe un cliente con este NIT.");
        if (await db.Catalogos.AnyAsync(c => c.Tipo == TipoCatalogo.Cliente && c.Nombre == nombre, ct))
            return Conflicto("Ya existe un cliente con este nombre.");

        return await GuardarAsync(db, new ItemCatalogo { Tipo = TipoCatalogo.Cliente, Nombre = nombre, Nit = nit }, ct);
    }

    // Activos e inactivos, con cuántos servicios tiene cada uno.
    private static Task<List<ClienteDetalle>> ListarClientes(AppDbContext db, CancellationToken ct) =>
        db.Catalogos.AsNoTracking()
            .Where(c => c.Tipo == TipoCatalogo.Cliente)
            .OrderBy(c => c.Nombre)
            .Select(c => new ClienteDetalle(c.Id, c.Nit, c.Nombre, c.Activo, db.Servicios.Count(s => s.ClienteId == c.Id)))
            .ToListAsync(ct);

    private static async Task<IResult> ActualizarCliente(
        int id, ActualizarClienteRequest request, IValidator<ActualizarClienteRequest> validador, AppDbContext db, CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var cliente = await db.Catalogos.SingleOrDefaultAsync(c => c.Id == id && c.Tipo == TipoCatalogo.Cliente, ct);
        if (cliente is null)
            return Results.Problem(title: "No encontramos este cliente.", statusCode: StatusCodes.Status404NotFound);

        var nit = request.Nit.Trim();
        var nombre = request.Nombre.Trim();
        if (await db.Catalogos.AnyAsync(c => c.Tipo == TipoCatalogo.Cliente && c.Id != id && c.Nit == nit, ct))
            return Conflicto("Ya existe otro cliente con este NIT.");
        if (await db.Catalogos.AnyAsync(c => c.Tipo == TipoCatalogo.Cliente && c.Id != id && c.Nombre == nombre, ct))
            return Conflicto("Ya existe otro cliente con este nombre.");

        cliente.Nit = nit;
        cliente.Nombre = nombre;
        cliente.Activo = request.Activo;
        await db.SaveChangesAsync(ct);

        var servicios = await db.Servicios.CountAsync(s => s.ClienteId == id, ct);
        return Results.Ok(new ClienteDetalle(cliente.Id, cliente.Nit, cliente.Nombre, cliente.Activo, servicios));
    }

    private static async Task<IResult> CrearSede(CrearSedeRequest request, IValidator<CrearSedeRequest> validador, AppDbContext db, CancellationToken ct)
    {
        var validacion = await validador.ValidateAsync(request, ct);
        if (!validacion.IsValid)
            return Results.ValidationProblem(validacion.ToDictionary());

        var nombre = request.Nombre.Trim();
        if (await db.Catalogos.AnyAsync(c => c.Tipo == TipoCatalogo.Sede && c.Nombre == nombre, ct))
            return Conflicto("Ya existe una sede con este nombre.");

        return await GuardarAsync(db, new ItemCatalogo { Tipo = TipoCatalogo.Sede, Nombre = nombre }, ct);
    }

    private static async Task<IResult> GuardarAsync(AppDbContext db, ItemCatalogo item, CancellationToken ct)
    {
        db.Catalogos.Add(item);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/v1/catalogos/{item.Id}", new CatalogoItem(item.Id, item.Nombre, item.Nit));
    }

    private static IResult Conflicto(string mensaje) =>
        Results.Problem(title: mensaje, statusCode: StatusCodes.Status409Conflict);
}
