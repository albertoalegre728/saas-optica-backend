using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class FocalidadLunaConfiguration : IEntityTypeConfiguration<FocalidadLuna>
{
    public void Configure(EntityTypeBuilder<FocalidadLuna> builder)
    {
        builder.ToTable("focalidad_luna");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(f => f.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("varchar(45)")
            .HasMaxLength(FocalidadLuna.LongitudMaximaNombre)
            .IsRequired();

        builder.Property(f => f.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("varchar(45)")
            .HasMaxLength(FocalidadLuna.LongitudMaximaDescripcion);

        builder.Property(f => f.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(f => f.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
