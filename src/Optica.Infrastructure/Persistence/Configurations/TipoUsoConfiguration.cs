using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class TipoUsoConfiguration : IEntityTypeConfiguration<TipoUso>
{
    public void Configure(EntityTypeBuilder<TipoUso> builder)
    {
        builder.ToTable("tipo_uso");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(t => t.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("varchar(45)")
            .HasMaxLength(TipoUso.LongitudMaximaNombre)
            .IsRequired();

        builder.Property(t => t.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(t => t.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
    }
}
