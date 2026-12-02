using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class ModeloMonturaConfiguration : IEntityTypeConfiguration<ModeloMontura>
{
    public void Configure(EntityTypeBuilder<ModeloMontura> builder)
    {
        builder.ToTable("modelo_montura");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(m => m.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("varchar(45)")
            .HasMaxLength(ModeloMontura.LongitudMaximaNombre)
            .IsRequired();

        builder.Property(m => m.MarcaId)
            .HasColumnName("marca_id")
            .IsRequired();

        builder.Property(m => m.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(m => m.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne<MarcaMontura>()
            .WithMany()
            .HasForeignKey(m => m.MarcaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
