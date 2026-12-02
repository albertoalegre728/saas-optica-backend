using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class TiendaConfiguration : IEntityTypeConfiguration<Tienda>
{
    public void Configure(EntityTypeBuilder<Tienda> builder)
    {
        builder.ToTable("tienda");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(t => t.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(t => t.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(t => t.Direccion)
            .HasColumnName("direccion")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(t => t.Telefono)
            .HasColumnName("telefono")
            .HasColumnType("text");

        builder.Property(t => t.Celular)
            .HasColumnName("celular")
            .HasColumnType("text");

        builder.Property(t => t.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(t => t.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(t => t.OrganizacionId)
            .HasDatabaseName("ix_tienda_organizacion_id");

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(t => t.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
