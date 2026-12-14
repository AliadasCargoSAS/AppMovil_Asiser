using AsiserApp.Api.Domain;
using AsiserApp.Shared.Servicios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsiserApp.Api.Infrastructure.Configurations;

public class ServicioConfiguration : IEntityTypeConfiguration<Servicio>
{
    public void Configure(EntityTypeBuilder<Servicio> builder)
    {
        builder.ToTable("Servicios");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.OrdenServicio).HasMaxLength(ServicioReglas.OrdenServicioMaxLongitud).IsRequired();
        builder.Property(s => s.AuxiliaresRequeridos).HasDefaultValue(1);
        builder.Property(s => s.RecargoHoras).HasPrecision(6, 2);
        builder.Property(s => s.RecargoValor).HasPrecision(14, 2);
        builder.Property(s => s.Actividades).HasMaxLength(ServicioReglas.TextoMaxLongitud);
        builder.Property(s => s.Comentarios).HasMaxLength(ServicioReglas.TextoMaxLongitud);
        // MySQL no tiene rowversion: el token se renueva en AppDbContext cada vez que cambia el servicio.
        builder.Property(s => s.Version).IsConcurrencyToken();

        // Restrict: los catálogos y usuarios no se borran si tienen servicios (SQL Server tampoco admite varias cascadas).
        builder.HasOne(s => s.Cliente).WithMany().HasForeignKey(s => s.ClienteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.Ciudad).WithMany().HasForeignKey(s => s.CiudadId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.TipoDocumento).WithMany().HasForeignKey(s => s.TipoDocumentoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(s => s.CreadoPor).WithMany().HasForeignKey(s => s.CreadoPorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(s => s.Auxiliares).WithOne().HasForeignKey(a => a.ServicioId);
        builder.HasMany(s => s.Eventos).WithOne().HasForeignKey(e => e.ServicioId);
        builder.HasMany(s => s.Fotos).WithOne().HasForeignKey(f => f.ServicioId);
        builder.HasMany(s => s.Transportes).WithOne().HasForeignKey(t => t.ServicioId);

        builder.HasIndex(s => s.InicioProgramado);
        builder.HasIndex(s => s.Estado);
    }
}

public class ServicioAuxiliarConfiguration : IEntityTypeConfiguration<ServicioAuxiliar>
{
    public void Configure(EntityTypeBuilder<ServicioAuxiliar> builder)
    {
        builder.ToTable("ServicioAuxiliares");
        builder.HasKey(a => new { a.ServicioId, a.UsuarioId });
        builder.HasOne(a => a.Usuario).WithMany().HasForeignKey(a => a.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(a => a.RecargoValor).HasPrecision(14, 2);
        builder.Property(a => a.RecargoHoras).HasPrecision(6, 2);
    }
}

public class ServicioEventoConfiguration : IEntityTypeConfiguration<ServicioEvento>
{
    public void Configure(EntityTypeBuilder<ServicioEvento> builder)
    {
        builder.ToTable("ServicioEventos");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Nota).HasMaxLength(ServicioReglas.MotivoMaxLongitud);
        builder.HasOne(e => e.Usuario).WithMany().HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class ServicioFotoConfiguration : IEntityTypeConfiguration<ServicioFoto>
{
    public void Configure(EntityTypeBuilder<ServicioFoto> builder)
    {
        builder.ToTable("ServicioFotos");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Archivo).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(f => f.TipoContenido).HasMaxLength(32).IsUnicode(false).IsRequired();
    }
}

public class ServicioTransporteConfiguration : IEntityTypeConfiguration<ServicioTransporte>
{
    public void Configure(EntityTypeBuilder<ServicioTransporte> builder)
    {
        builder.ToTable("ServicioTransportes");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Valor).HasPrecision(14, 2);
        builder.Property(t => t.Archivo).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(t => t.TipoContenido).HasMaxLength(32).IsUnicode(false).IsRequired();
        builder.HasOne(t => t.Usuario).WithMany().HasForeignKey(t => t.UsuarioId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class NotificacionConfiguration : IEntityTypeConfiguration<Notificacion>
{
    public void Configure(EntityTypeBuilder<Notificacion> builder)
    {
        builder.ToTable("Notificaciones");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Titulo).HasMaxLength(120).IsRequired();
        builder.Property(n => n.Mensaje).HasMaxLength(500).IsRequired();
        builder.HasOne<Usuario>().WithMany().HasForeignKey(n => n.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        // Sin FK al servicio: si se elimina, el aviso queda y la app informa que el servicio ya no existe.
        builder.HasIndex(n => new { n.UsuarioId, n.Leida, n.Fecha });
    }
}

public class ItemCatalogoConfiguration : IEntityTypeConfiguration<ItemCatalogo>
{
    public void Configure(EntityTypeBuilder<ItemCatalogo> builder)
    {
        builder.ToTable("Catalogos");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Nombre).HasMaxLength(ServicioReglas.NombreCatalogoMaxLongitud).IsRequired();
        builder.Property(c => c.Nit).HasMaxLength(ServicioReglas.NitMaxLongitud).IsUnicode(false);
        builder.HasIndex(c => new { c.Tipo, c.Nombre }).IsUnique();
        builder.HasIndex(c => new { c.Tipo, c.Nit }).IsUnique();

        // Valores iniciales de ejemplo: reemplazar por los catálogos reales de la operación.
        // Los clientes reales se cargarán desde la base de Comercial; la app deja crear los que falten con NIT y nombre.
        var id = 1;
        ItemCatalogo Item(TipoCatalogo tipo, string nombre, string? nit = null) => new() { Id = id++, Tipo = tipo, Nombre = nombre, Nit = nit };

        builder.HasData(
            Item(TipoCatalogo.Cliente, "Cliente de prueba 1", "900000001-1"),
            Item(TipoCatalogo.Cliente, "Cliente de prueba 2", "900000002-2"),
            Item(TipoCatalogo.Ciudad, "Barranquilla"),
            Item(TipoCatalogo.Ciudad, "Bogotá"),
            Item(TipoCatalogo.Ciudad, "Bucaramanga"),
            Item(TipoCatalogo.Ciudad, "Buenaventura"),
            Item(TipoCatalogo.Ciudad, "Cali"),
            Item(TipoCatalogo.Ciudad, "Cartagena"),
            Item(TipoCatalogo.Ciudad, "Medellín"),
            Item(TipoCatalogo.TipoDocumento, "Remesa"),
            Item(TipoCatalogo.TipoDocumento, "Manifiesto"),
            Item(TipoCatalogo.TipoDocumento, "Orden de servicio"),
            Item(TipoCatalogo.Sede, "Bogotá"),
            Item(TipoCatalogo.Sede, "Barranquilla"),
            Item(TipoCatalogo.Sede, "Buenaventura"),
            Item(TipoCatalogo.Sede, "Cartagena"));
    }
}
