using AsiserApp.Api.Domain;
using AsiserApp.Shared.Auth;
using AsiserApp.Shared.Usuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsiserApp.Api.Infrastructure.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Nombres).HasMaxLength(AuthReglas.NombresMaxLongitud).IsRequired();
        builder.Property(u => u.Cedula).HasMaxLength(AuthReglas.CedulaMaxLongitud).IsUnicode(false).IsRequired();
        builder.Property(u => u.ClaveHash).HasMaxLength(256).IsRequired();

        builder.Property(u => u.Salario).HasPrecision(14, 2);
        builder.Property(u => u.Area).HasMaxLength(UsuarioReglas.TextoCortoMaxLongitud);
        builder.Property(u => u.Cargo).HasMaxLength(UsuarioReglas.TextoCortoMaxLongitud);
        builder.Property(u => u.Ciudad).HasMaxLength(UsuarioReglas.TextoCortoMaxLongitud);
        builder.HasOne(u => u.Sede).WithMany().HasForeignKey(u => u.SedeId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(u => u.Cedula).IsUnique();
    }
}
