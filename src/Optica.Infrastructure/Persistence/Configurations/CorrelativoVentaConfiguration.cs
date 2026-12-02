using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class CorrelativoVentaConfiguration : IEntityTypeConfiguration<CorrelativoVenta>
{
    public void Configure(EntityTypeBuilder<CorrelativoVenta> builder)
    {
        builder.ToTable("correlativo_venta", tabla =>
            tabla.HasCheckConstraint(
                "ck_correlativo_venta_ultimo_numero", "ultimo_numero >= 0"));

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(c => c.TiendaId)
            .HasColumnName("tienda_id")
            .IsRequired();

        builder.Property(c => c.Serie)
            .HasColumnName("serie")
            .HasColumnType("varchar(20)")
            .HasMaxLength(CorrelativoVenta.LongitudMaximaSerie)
            .IsRequired();

        builder.Property(c => c.UltimoNumero)
            .HasColumnName("ultimo_numero")
            .HasColumnType("bigint")
            .IsRequired();

        builder.Property(c => c.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(c => c.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(c => c.TiendaId)
            .IsUnique()
            .HasDatabaseName("ux_correlativo_venta_tienda_id");

        builder.HasOne<Tienda>()
            .WithMany()
            .HasForeignKey(c => c.TiendaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
