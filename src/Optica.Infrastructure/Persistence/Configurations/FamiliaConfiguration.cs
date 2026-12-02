using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class FamiliaConfiguration : IEntityTypeConfiguration<Familia>
{
    public void Configure(EntityTypeBuilder<Familia> builder)
    {
        builder.ToTable("familia");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(f => f.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("varchar(100)")
            .HasMaxLength(Familia.LongitudMaximaNombre)
            .IsRequired();

        builder.Property(f => f.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("text");

        builder.Property(f => f.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(f => f.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
