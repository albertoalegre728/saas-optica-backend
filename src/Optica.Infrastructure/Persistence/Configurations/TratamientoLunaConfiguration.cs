using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class TratamientoLunaConfiguration : IEntityTypeConfiguration<TratamientoLuna>
{
    public void Configure(EntityTypeBuilder<TratamientoLuna> builder)
    {
        builder.ToTable("tratamiento_luna");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(t => t.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("varchar(45)")
            .HasMaxLength(TratamientoLuna.LongitudMaximaNombre)
            .IsRequired();

        builder.Property(t => t.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("varchar(45)")
            .HasMaxLength(TratamientoLuna.LongitudMaximaDescripcion);

        builder.Property(t => t.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(t => t.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
