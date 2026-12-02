using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class DisenoMonturaConfiguration : IEntityTypeConfiguration<DisenoMontura>
{
    public void Configure(EntityTypeBuilder<DisenoMontura> builder)
    {
        builder.ToTable("diseno_montura");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(d => d.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("varchar(45)")
            .HasMaxLength(DisenoMontura.LongitudMaximaDescripcion)
            .IsRequired();

        builder.Property(d => d.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(d => d.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
