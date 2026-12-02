using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class UbicacionInventarioConfiguration : IEntityTypeConfiguration<UbicacionInventario>
{
    public void Configure(EntityTypeBuilder<UbicacionInventario> builder)
    {
        builder.ToTable("ubicacion_inventario");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(u => u.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(u => u.TiendaId)
            .HasColumnName("tienda_id")
            .IsRequired();

        builder.Property(u => u.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(u => u.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(u => new { u.TiendaId, u.Nombre })
            .IsUnique()
            .HasDatabaseName("ux_ubicacion_inventario_tienda_nombre");

        builder.HasOne<Tienda>()
            .WithMany()
            .HasForeignKey(u => u.TiendaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
