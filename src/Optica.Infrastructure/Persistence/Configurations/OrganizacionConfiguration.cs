using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class OrganizacionConfiguration : IEntityTypeConfiguration<Organizacion>
{
    public void Configure(EntityTypeBuilder<Organizacion> builder)
    {
        builder.ToTable("organizacion");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(o => o.Ruc)
            .HasColumnName("ruc")
            .HasColumnType("text")
            .IsRequired();

        builder.HasIndex(o => o.Ruc)
            .IsUnique()
            .HasDatabaseName("ix_organizacion_ruc");

        builder.Property(o => o.RazonSocial)
            .HasColumnName("razon_social")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(o => o.Direccion)
            .HasColumnName("direccion")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(o => o.Telefono)
            .HasColumnName("telefono")
            .HasColumnType("text");

        builder.Property(o => o.Celular)
            .HasColumnName("celular")
            .HasColumnType("text");

        builder.Property(o => o.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(o => o.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
