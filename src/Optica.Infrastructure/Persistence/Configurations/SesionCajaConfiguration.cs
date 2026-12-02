using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class SesionCajaConfiguration : IEntityTypeConfiguration<SesionCaja>
{
    public void Configure(EntityTypeBuilder<SesionCaja> builder)
    {
        builder.ToTable("sesion_caja", tabla =>
        {
            tabla.HasCheckConstraint(
                "ck_sesion_caja_efectivo_apertura", "efectivo_apertura >= 0");
            tabla.HasCheckConstraint(
                "ck_sesion_caja_efectivo_contado",
                "efectivo_contado IS NULL OR efectivo_contado >= 0");
            tabla.HasCheckConstraint(
                "ck_sesion_caja_fechas",
                "fecha_cierre IS NULL OR fecha_cierre >= fecha_apertura");
        });

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(s => s.TiendaId)
            .HasColumnName("tienda_id")
            .IsRequired();

        builder.Property(s => s.FechaApertura)
            .HasColumnName("fecha_apertura")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(s => s.FechaCierre)
            .HasColumnName("fecha_cierre")
            .HasColumnType("timestamp with time zone");

        builder.Property(s => s.EfectivoApertura)
            .HasColumnName("efectivo_apertura")
            .HasColumnType("numeric(12,2)")
            .IsRequired();

        builder.Property(s => s.EfectivoContado)
            .HasColumnName("efectivo_contado")
            .HasColumnType("numeric(12,2)");

        builder.Property(s => s.TrabajadorId)
            .HasColumnName("trabajador_id")
            .IsRequired();

        builder.Property(s => s.UsuarioAperturaId)
            .HasColumnName("usuario_apertura_id")
            .IsRequired();

        builder.Property(s => s.UsuarioCierreId)
            .HasColumnName("usuario_cierre_id");

        builder.Property(s => s.Observacion)
            .HasColumnName("observacion")
            .HasColumnType("text");

        builder.HasIndex(s => new { s.TiendaId, s.FechaApertura })
            .HasDatabaseName("ix_sesion_caja_tienda_fecha");

        builder.HasOne<Tienda>()
            .WithMany()
            .HasForeignKey(s => s.TiendaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Trabajador>()
            .WithMany()
            .HasForeignKey(s => s.TrabajadorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(s => s.UsuarioAperturaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(s => s.UsuarioCierreId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
