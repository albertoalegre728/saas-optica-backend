using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable("venta", tabla =>
        {
            tabla.HasCheckConstraint("ck_venta_numero", "numero >= 1");
            tabla.HasCheckConstraint("ck_venta_total", "total >= 0");
            tabla.HasCheckConstraint(
                "ck_venta_estado_orden", "estado_orden IN (1, 2, 3)");
            tabla.HasCheckConstraint(
                "ck_venta_motivos_anulacion",
                "(activo = true AND motivo_anulacion_venta_id IS NULL AND motivo_anulacion_otro IS NULL) OR " +
                "(activo = false AND ((motivo_anulacion_venta_id IS NOT NULL AND motivo_anulacion_otro IS NULL) OR " +
                "(motivo_anulacion_venta_id IS NULL AND motivo_anulacion_otro IS NOT NULL)))");
        });

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(v => v.Fecha)
            .HasColumnName("fecha")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(v => v.FechaEntrega)
            .HasColumnName("fecha_entrega")
            .HasColumnType("timestamp with time zone");

        builder.Property(v => v.ClienteId)
            .HasColumnName("cliente_id")
            .IsRequired();

        builder.Property(v => v.TrabajadorId)
            .HasColumnName("trabajador_id")
            .IsRequired();

        builder.Property(v => v.TiendaId)
            .HasColumnName("tienda_id")
            .IsRequired();

        builder.Property(v => v.SesionCajaId)
            .HasColumnName("sesion_caja_id")
            .IsRequired();

        builder.Property(v => v.Serie)
            .HasColumnName("serie")
            .HasColumnType("varchar(20)")
            .HasMaxLength(Venta.LongitudMaximaSerie)
            .IsRequired();

        builder.Property(v => v.Numero)
            .HasColumnName("numero")
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(v => v.Total)
            .HasColumnName("total")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.Property(v => v.EstadoOrden)
            .HasColumnName("estado_orden")
            .HasConversion<int>()
            .IsRequired();

        builder.Property(v => v.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(v => v.Observacion)
            .HasColumnName("observacion")
            .HasColumnType("text");

        builder.Property(v => v.MotivoAnulacionVentaId)
            .HasColumnName("motivo_anulacion_venta_id");

        builder.Property(v => v.MotivoAnulacionOtro)
            .HasColumnName("motivo_anulacion_otro")
            .HasColumnType("text");

        builder.HasIndex(v => new { v.TiendaId, v.Serie, v.Numero })
            .IsUnique()
            .HasDatabaseName("ux_venta_tienda_serie_numero");

        builder.HasIndex(v => new { v.TiendaId, v.Fecha })
            .HasDatabaseName("ix_venta_tienda_fecha");

        builder.HasOne<Cliente>()
            .WithMany()
            .HasForeignKey(v => v.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Trabajador>()
            .WithMany()
            .HasForeignKey(v => v.TrabajadorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Tienda>()
            .WithMany()
            .HasForeignKey(v => v.TiendaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<SesionCaja>()
            .WithMany()
            .HasForeignKey(v => v.SesionCajaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<MotivoAnulacionVenta>()
            .WithMany()
            .HasForeignKey(v => v.MotivoAnulacionVentaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
