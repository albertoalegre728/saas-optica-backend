using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class MovimientoDetalleConfiguration : IEntityTypeConfiguration<MovimientoDetalle>
{
    public void Configure(EntityTypeBuilder<MovimientoDetalle> builder)
    {
        builder.ToTable("movimiento_detalle", tabla =>
        {
            tabla.HasCheckConstraint("ck_movimiento_detalle_cantidad", "cantidad > 0");
            tabla.HasCheckConstraint(
                "ck_movimiento_detalle_sentido",
                "sentido IN ('ENTRADA', 'SALIDA')");
        });

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(d => d.MovimientoId)
            .HasColumnName("movimiento_id")
            .IsRequired();

        builder.Property(d => d.ProductoId)
            .HasColumnName("producto_id")
            .IsRequired();

        builder.Property(d => d.UbicacionId)
            .HasColumnName("ubicacion_id")
            .IsRequired();

        builder.Property(d => d.Sentido)
            .HasColumnName("sentido")
            .HasConversion<string>()
            .HasColumnType("text")
            .IsRequired();

        builder.Property(d => d.Cantidad)
            .HasColumnName("cantidad")
            .IsRequired();

        builder.Property(d => d.PrecioCompra)
            .HasColumnName("precio_compra")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.Property(d => d.PrecioVenta)
            .HasColumnName("precio_venta")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.HasIndex(d => d.MovimientoId)
            .HasDatabaseName("ix_movimiento_detalle_movimiento_id");

        builder.HasIndex(d => d.ProductoId)
            .HasDatabaseName("ix_movimiento_detalle_producto_id");

        builder.HasIndex(d => d.UbicacionId)
            .HasDatabaseName("ix_movimiento_detalle_ubicacion_id");

        builder.HasOne<Movimiento>()
            .WithMany()
            .HasForeignKey(d => d.MovimientoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(d => d.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<UbicacionInventario>()
            .WithMany()
            .HasForeignKey(d => d.UbicacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
