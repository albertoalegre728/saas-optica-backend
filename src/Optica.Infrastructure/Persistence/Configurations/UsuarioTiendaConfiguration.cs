using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class UsuarioTiendaConfiguration : IEntityTypeConfiguration<UsuarioTienda>
{
    public void Configure(EntityTypeBuilder<UsuarioTienda> builder)
    {
        builder.ToTable("usuario_tienda");

        builder.HasKey(ut => ut.Id);

        builder.Property(ut => ut.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(ut => ut.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(ut => ut.UsuarioId)
            .HasColumnName("usuario_id")
            .IsRequired();

        builder.Property(ut => ut.TiendaId)
            .HasColumnName("tienda_id")
            .IsRequired();

        builder.Property(ut => ut.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(ut => new { ut.UsuarioId, ut.TiendaId })
            .IsUnique()
            .HasDatabaseName("ux_usuario_tienda_usuario_tienda");

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(ut => new { ut.UsuarioId, ut.OrganizacionId })
            .HasPrincipalKey(u => new { u.Id, u.OrganizacionId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Tienda>()
            .WithMany()
            .HasForeignKey(ut => new { ut.TiendaId, ut.OrganizacionId })
            .HasPrincipalKey(t => new { t.Id, t.OrganizacionId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
