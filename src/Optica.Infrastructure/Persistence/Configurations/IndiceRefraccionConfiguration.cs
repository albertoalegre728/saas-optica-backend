using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class IndiceRefraccionConfiguration : IEntityTypeConfiguration<IndiceRefraccion>
{
    public void Configure(EntityTypeBuilder<IndiceRefraccion> builder)
    {
        builder.ToTable("indice_refraccion");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(i => i.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("varchar(45)")
            .HasMaxLength(IndiceRefraccion.LongitudMaximaNombre)
            .IsRequired();

        builder.Property(i => i.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("varchar(45)")
            .HasMaxLength(IndiceRefraccion.LongitudMaximaDescripcion);

        builder.Property(i => i.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(i => i.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
