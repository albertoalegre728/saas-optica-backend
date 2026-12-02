using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class MovimientoConfiguration : IEntityTypeConfiguration<Movimiento>
{
    public void Configure(EntityTypeBuilder<Movimiento> builder)
    {
        builder.ToTable("movimiento", tabla =>
        {
            tabla.HasCheckConstraint(
                "ck_movimiento_tipo",
                "tipo_movimiento IN ('INGRESO', 'SALIDA', 'TRANSFERENCIA')");
            tabla.HasCheckConstraint(
                "ck_movimiento_documento_origen",
                "(documento_origen_tipo IS NULL AND documento_origen_id IS NULL) OR " +
                "(documento_origen_tipo IS NOT NULL AND documento_origen_id IS NOT NULL)");
        });

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(m => m.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(m => m.FechaHora)
            .HasColumnName("fecha_hora")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(m => m.TipoMovimiento)
            .HasColumnName("tipo_movimiento")
            .HasConversion<string>()
            .HasColumnType("text")
            .IsRequired();

        builder.Property(m => m.CausaId)
            .HasColumnName("causa_id")
            .IsRequired();

        builder.Property(m => m.TrabajadorId)
            .HasColumnName("trabajador_id")
            .IsRequired();

        builder.Property(m => m.UsuarioId)
            .HasColumnName("usuario_id")
            .IsRequired();

        builder.Property(m => m.DocumentoOrigenTipo)
            .HasColumnName("documento_origen_tipo")
            .HasColumnType("text");

        builder.Property(m => m.DocumentoOrigenId)
            .HasColumnName("documento_origen_id");

        builder.Property(m => m.Observacion)
            .HasColumnName("observacion")
            .HasColumnType("text");

        builder.HasIndex(m => new { m.OrganizacionId, m.FechaHora })
            .HasDatabaseName("ix_movimiento_organizacion_fecha");

        builder.HasIndex(m => m.CausaId)
            .HasDatabaseName("ix_movimiento_causa_id");

        builder.HasIndex(m => m.TrabajadorId)
            .HasDatabaseName("ix_movimiento_trabajador_id");

        builder.HasIndex(m => m.UsuarioId)
            .HasDatabaseName("ix_movimiento_usuario_id");

        builder.HasOne<CausaMovimiento>()
            .WithMany()
            .HasForeignKey(m => m.CausaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(m => m.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Trabajador>()
            .WithMany()
            .HasForeignKey(m => new { m.TrabajadorId, m.OrganizacionId })
            .HasPrincipalKey(t => new { t.Id, t.OrganizacionId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(m => new { m.UsuarioId, m.OrganizacionId })
            .HasPrincipalKey(u => new { u.Id, u.OrganizacionId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
