using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class DetalleVentaConfiguration : IEntityTypeConfiguration<DetalleVenta>
{
    public void Configure(EntityTypeBuilder<DetalleVenta> builder)
    {
        builder.ToTable("detalle_venta", tabla =>
        {
            tabla.HasCheckConstraint("ck_detalle_venta_cantidad", "cantidad > 0");
            tabla.HasCheckConstraint(
                "ck_detalle_venta_precio_unitario", "precio_unitario >= 0");
            tabla.HasCheckConstraint(
                "ck_detalle_venta_precio_costo", "precio_costo_unitario >= 0");
            tabla.HasCheckConstraint(
                "ck_detalle_venta_descuento", "descuento >= 0");
            tabla.HasCheckConstraint(
                "ck_detalle_venta_importe", "importe >= 0");
        });

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(d => d.VentaId)
            .HasColumnName("venta_id")
            .IsRequired();

        builder.Property(d => d.ProductoId)
            .HasColumnName("producto_id")
            .IsRequired();

        builder.Property(d => d.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(d => d.Cantidad)
            .HasColumnName("cantidad")
            .IsRequired();

        builder.Property(d => d.PrecioUnitario)
            .HasColumnName("precio_unitario")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.Property(d => d.PrecioCostoUnitario)
            .HasColumnName("precio_costo_unitario")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.Property(d => d.Descuento)
            .HasColumnName("descuento")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.Property(d => d.Importe)
            .HasColumnName("importe")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.Property(d => d.Utilidad)
            .HasColumnName("utilidad")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.HasIndex(d => d.VentaId)
            .HasDatabaseName("ix_detalle_venta_venta_id");

        builder.HasIndex(d => d.ProductoId)
            .HasDatabaseName("ix_detalle_venta_producto_id");

        builder.HasOne<Venta>()
            .WithMany()
            .HasForeignKey(d => d.VentaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(d => d.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
