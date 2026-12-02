using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class ProfesionalSaludConfiguration : IEntityTypeConfiguration<ProfesionalSalud>
{
    public void Configure(EntityTypeBuilder<ProfesionalSalud> builder)
    {
        builder.ToTable("profesional_salud");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(p => p.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(p => p.TrabajadorId)
            .HasColumnName("trabajador_id")
            .IsRequired();

        builder.Property(p => p.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(p => p.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(p => new { p.OrganizacionId, p.TrabajadorId })
            .IsUnique()
            .HasDatabaseName("ux_profesional_salud_organizacion_trabajador");

        builder.HasOne<Trabajador>()
            .WithMany()
            .HasForeignKey(p => new { p.TrabajadorId, p.OrganizacionId })
            .HasPrincipalKey(t => new { t.Id, t.OrganizacionId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
