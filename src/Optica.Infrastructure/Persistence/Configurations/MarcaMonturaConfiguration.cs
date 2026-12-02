using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class MarcaMonturaConfiguration : IEntityTypeConfiguration<MarcaMontura>
{
    public void Configure(EntityTypeBuilder<MarcaMontura> builder)
    {
        builder.ToTable("marca_montura");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(m => m.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("varchar(45)")
            .HasMaxLength(MarcaMontura.LongitudMaximaNombre)
            .IsRequired();

        builder.Property(m => m.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(m => m.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
