using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class AtributoLunaConfiguration : IEntityTypeConfiguration<AtributoLuna>
{
    public void Configure(EntityTypeBuilder<AtributoLuna> builder)
    {
        builder.ToTable("atributo_luna");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(a => a.ProductoId)
            .HasColumnName("producto_id")
            .IsRequired();

        builder.Property(a => a.FocalidadId)
            .HasColumnName("focalidad_id")
            .IsRequired();

        builder.Property(a => a.DisenoLunaId)
            .HasColumnName("diseno_luna_id")
            .IsRequired();

        builder.Property(a => a.TecnologiaId)
            .HasColumnName("tecnologia_id")
            .IsRequired();

        builder.Property(a => a.MaterialId)
            .HasColumnName("material_id")
            .IsRequired();

        builder.Property(a => a.IndiceRefraccionId)
            .HasColumnName("indice_refraccion_id")
            .IsRequired();

        builder.Property(a => a.TratamientoId)
            .HasColumnName("tratamiento_id")
            .IsRequired();

        builder.HasIndex(a => a.ProductoId)
            .IsUnique()
            .HasDatabaseName("ux_atributo_luna_producto_id");

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(a => a.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<FocalidadLuna>()
            .WithMany()
            .HasForeignKey(a => a.FocalidadId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<DisenoLuna>()
            .WithMany()
            .HasForeignKey(a => a.DisenoLunaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<TecnologiaLuna>()
            .WithMany()
            .HasForeignKey(a => a.TecnologiaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<MaterialLuna>()
            .WithMany()
            .HasForeignKey(a => a.MaterialId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<IndiceRefraccion>()
            .WithMany()
            .HasForeignKey(a => a.IndiceRefraccionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<TratamientoLuna>()
            .WithMany()
            .HasForeignKey(a => a.TratamientoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
