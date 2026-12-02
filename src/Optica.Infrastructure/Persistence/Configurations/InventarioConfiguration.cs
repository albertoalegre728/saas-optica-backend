using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class InventarioConfiguration : IEntityTypeConfiguration<Inventario>
{
    public void Configure(EntityTypeBuilder<Inventario> builder)
    {
        builder.ToTable("inventario", tabla =>
            tabla.HasCheckConstraint("ck_inventario_cantidad", "cantidad >= 0"));

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(i => i.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(i => i.ProductoId)
            .HasColumnName("producto_id")
            .IsRequired();

        builder.Property(i => i.UbicacionId)
            .HasColumnName("ubicacion_id")
            .IsRequired();

        builder.Property(i => i.Cantidad)
            .HasColumnName("cantidad")
            .IsRequired();

        builder.HasIndex(i => new { i.UbicacionId, i.ProductoId })
            .IsUnique()
            .HasDatabaseName("ux_inventario_ubicacion_producto");

        builder.HasIndex(i => new { i.OrganizacionId, i.ProductoId })
            .HasDatabaseName("ix_inventario_organizacion_producto");

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(i => i.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(i => i.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<UbicacionInventario>()
            .WithMany()
            .HasForeignKey(i => i.UbicacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
