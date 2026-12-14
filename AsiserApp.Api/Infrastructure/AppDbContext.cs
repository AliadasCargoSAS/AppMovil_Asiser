using AsiserApp.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace AsiserApp.Api.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Servicio> Servicios => Set<Servicio>();
    public DbSet<ServicioFoto> ServicioFotos => Set<ServicioFoto>();
    public DbSet<ItemCatalogo> Catalogos => Set<ItemCatalogo>();
    public DbSet<ServicioTransporte> ServicioTransportes => Set<ServicioTransporte>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    // Evita que dos personas cambien de etapa el mismo servicio a la vez: si la versión cambió, EF lanza DbUpdateConcurrencyException.
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        foreach (var entrada in ChangeTracker.Entries<Servicio>().Where(e => e.State == EntityState.Modified))
            entrada.Entity.Version = Guid.NewGuid();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
