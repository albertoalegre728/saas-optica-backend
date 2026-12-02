using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class OrganizacionProductoConfiguration : IEntityTypeConfiguration<OrganizacionProducto>
{
    public void Configure(EntityTypeBuilder<OrganizacionProducto> builder)
    {
        builder.ToTable("organizacion_producto");

        builder.HasKey(op => op.Id);

        builder.Property(op => op.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(op => op.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(op => op.ProductoId)
            .HasColumnName("producto_id")
            .IsRequired();

        builder.Property(op => op.PrecioCompra)
            .HasColumnName("precio_compra")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.Property(op => op.PrecioVenta)
            .HasColumnName("precio_venta")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.Property(op => op.ManejaInventario)
            .HasColumnName("maneja_inventario")
            .IsRequired();

        builder.HasIndex(op => new { op.OrganizacionId, op.ProductoId })
            .IsUnique()
            .HasDatabaseName("ux_organizacion_producto_organizacion_producto");

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(op => op.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(op => op.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
