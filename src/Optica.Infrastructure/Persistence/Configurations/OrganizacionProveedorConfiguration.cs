using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class OrganizacionProveedorConfiguration : IEntityTypeConfiguration<OrganizacionProveedor>
{
    public void Configure(EntityTypeBuilder<OrganizacionProveedor> builder)
    {
        builder.ToTable("organizacion_proveedor");

        builder.HasKey(op => new { op.OrganizacionId, op.ProveedorId });

        builder.Property(op => op.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(op => op.ProveedorId)
            .HasColumnName("proveedor_id")
            .IsRequired();

        builder.Property(op => op.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(op => op.FechaAsociacion)
            .HasColumnName("fecha_asociacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(op => op.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Proveedor>()
            .WithMany()
            .HasForeignKey(op => op.ProveedorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
