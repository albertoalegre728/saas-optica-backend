using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class ProveedorConfiguration : IEntityTypeConfiguration<Proveedor>
{
    public void Configure(EntityTypeBuilder<Proveedor> builder)
    {
        builder.ToTable("proveedor");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(p => p.Ruc)
            .HasColumnName("ruc")
            .HasColumnType("text")
            .IsRequired();

        builder.HasIndex(p => p.Ruc)
            .IsUnique()
            .HasDatabaseName("ux_proveedor_ruc");

        builder.Property(p => p.RazonSocial)
            .HasColumnName("razon_social")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(p => p.NombreComercial)
            .HasColumnName("nombre_comercial")
            .HasColumnType("text");

        builder.Property(p => p.Direccion)
            .HasColumnName("direccion")
            .HasColumnType("text");

        builder.Property(p => p.Telefono)
            .HasColumnName("telefono")
            .HasColumnType("text");

        builder.Property(p => p.Celular)
            .HasColumnName("celular")
            .HasColumnType("text");

        builder.Property(p => p.Email)
            .HasColumnName("email")
            .HasColumnType("text");

        builder.Property(p => p.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(p => p.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
