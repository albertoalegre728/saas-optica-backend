using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class RolConfiguration : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> builder)
    {
        builder.ToTable("rol");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(r => r.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(r => r.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(r => r.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("text");

        builder.Property(r => r.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(r => r.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(r => r.OrganizacionId)
            .HasDatabaseName("ix_rol_organizacion_id");

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(r => r.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
