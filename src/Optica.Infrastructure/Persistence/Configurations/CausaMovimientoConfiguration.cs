using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class CausaMovimientoConfiguration : IEntityTypeConfiguration<CausaMovimiento>
{
    public void Configure(EntityTypeBuilder<CausaMovimiento> builder)
    {
        builder.ToTable("causa_movimiento");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(c => c.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(c => c.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.HasIndex(c => c.Descripcion)
            .IsUnique()
            .HasDatabaseName("ux_causa_movimiento_descripcion");
    }
}
