using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class CierreCajaDetalleConfiguration : IEntityTypeConfiguration<CierreCajaDetalle>
{
    public void Configure(EntityTypeBuilder<CierreCajaDetalle> builder)
    {
        builder.ToTable("cierre_caja_detalle", tabla =>
            tabla.HasCheckConstraint("ck_cierre_caja_detalle_monto", "monto >= 0"));

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(d => d.SesionCajaId)
            .HasColumnName("sesion_caja_id")
            .IsRequired();

        builder.Property(d => d.MedioPagoId)
            .HasColumnName("medio_pago_id")
            .IsRequired();

        builder.Property(d => d.Monto)
            .HasColumnName("monto")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.HasIndex(d => new { d.SesionCajaId, d.MedioPagoId })
            .IsUnique()
            .HasDatabaseName("ux_cierre_caja_detalle_sesion_medio");

        builder.HasOne<SesionCaja>()
            .WithMany()
            .HasForeignKey(d => d.SesionCajaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<MedioPago>()
            .WithMany()
            .HasForeignKey(d => d.MedioPagoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
