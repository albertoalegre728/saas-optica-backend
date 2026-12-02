using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class UsuarioRolConfiguration : IEntityTypeConfiguration<UsuarioRol>
{
    public void Configure(EntityTypeBuilder<UsuarioRol> builder)
    {
        builder.ToTable("usuario_rol");

        builder.HasKey(ur => ur.Id);

        builder.Property(ur => ur.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(ur => ur.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(ur => ur.UsuarioId)
            .HasColumnName("usuario_id")
            .IsRequired();

        builder.Property(ur => ur.RolId)
            .HasColumnName("rol_id")
            .IsRequired();

        builder.Property(ur => ur.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(ur => new { ur.UsuarioId, ur.RolId })
            .IsUnique()
            .HasDatabaseName("ux_usuario_rol_usuario_rol");

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(ur => new { ur.UsuarioId, ur.OrganizacionId })
            .HasPrincipalKey(u => new { u.Id, u.OrganizacionId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Rol>()
            .WithMany()
            .HasForeignKey(ur => new { ur.RolId, ur.OrganizacionId })
            .HasPrincipalKey(r => new { r.Id, r.OrganizacionId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
