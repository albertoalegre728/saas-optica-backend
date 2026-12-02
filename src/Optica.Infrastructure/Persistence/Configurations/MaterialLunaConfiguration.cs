using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class MaterialLunaConfiguration : IEntityTypeConfiguration<MaterialLuna>
{
    public void Configure(EntityTypeBuilder<MaterialLuna> builder)
    {
        builder.ToTable("material_luna");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(m => m.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("varchar(45)")
            .HasMaxLength(MaterialLuna.LongitudMaximaNombre)
            .IsRequired();

        builder.Property(m => m.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("varchar(45)")
            .HasMaxLength(MaterialLuna.LongitudMaximaDescripcion);

        builder.Property(m => m.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(m => m.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
