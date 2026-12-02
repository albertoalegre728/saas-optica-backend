using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class MotivoAnulacionVentaConfiguration : IEntityTypeConfiguration<MotivoAnulacionVenta>
{
    public void Configure(EntityTypeBuilder<MotivoAnulacionVenta> builder)
    {
        builder.ToTable("motivo_anulacion_venta");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(m => m.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(m => m.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(m => m.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
