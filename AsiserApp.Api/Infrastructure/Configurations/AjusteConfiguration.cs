using AsiserApp.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AsiserApp.Api.Infrastructure.Configurations;

public class AjusteConfiguration : IEntityTypeConfiguration<Ajuste>
{
    public void Configure(EntityTypeBuilder<Ajuste> builder)
    {
        builder.ToTable("Ajustes");
        builder.HasKey(a => a.Clave);
        builder.Property(a => a.Clave).HasMaxLength(60).IsUnicode(false);
        builder.Property(a => a.Valor).IsRequired();
    }
}
