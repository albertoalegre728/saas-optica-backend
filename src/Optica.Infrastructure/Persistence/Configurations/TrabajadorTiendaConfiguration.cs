using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class TrabajadorTiendaConfiguration : IEntityTypeConfiguration<TrabajadorTienda>
{
    public void Configure(EntityTypeBuilder<TrabajadorTienda> builder)
    {
        builder.ToTable("trabajador_tienda");

        builder.HasKey(tt => tt.Id);

        builder.Property(tt => tt.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(tt => tt.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(tt => tt.TrabajadorId)
            .HasColumnName("trabajador_id")
            .IsRequired();

        builder.Property(tt => tt.TiendaId)
            .HasColumnName("tienda_id")
            .IsRequired();

        builder.Property(tt => tt.FechaInicio)
            .HasColumnName("fecha_inicio")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(tt => tt.FechaFin)
            .HasColumnName("fecha_fin")
            .HasColumnType("date");

        builder.Property(tt => tt.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(tt => tt.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(tt => new { tt.TrabajadorId, tt.TiendaId })
            .IsUnique()
            .HasFilter("\"activo\"")
            .HasDatabaseName("ux_trabajador_tienda_activa");

        builder.HasOne<Trabajador>()
            .WithMany()
            .HasForeignKey(tt => new { tt.TrabajadorId, tt.OrganizacionId })
            .HasPrincipalKey(t => new { t.Id, t.OrganizacionId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Tienda>()
            .WithMany()
            .HasForeignKey(tt => new { tt.TiendaId, tt.OrganizacionId })
            .HasPrincipalKey(t => new { t.Id, t.OrganizacionId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
