using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class DisenoLunaConfiguration : IEntityTypeConfiguration<DisenoLuna>
{
    public void Configure(EntityTypeBuilder<DisenoLuna> builder)
    {
        builder.ToTable("diseno_luna");

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(d => d.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("varchar(45)")
            .HasMaxLength(DisenoLuna.LongitudMaximaNombre)
            .IsRequired();

        builder.Property(d => d.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("varchar(45)")
            .HasMaxLength(DisenoLuna.LongitudMaximaDescripcion);
    }
}
