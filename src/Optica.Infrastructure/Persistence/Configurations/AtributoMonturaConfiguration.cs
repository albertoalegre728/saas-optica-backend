using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class AtributoMonturaConfiguration : IEntityTypeConfiguration<AtributoMontura>
{
    public void Configure(EntityTypeBuilder<AtributoMontura> builder)
    {
        builder.ToTable("atributo_montura");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(a => a.ProductoId)
            .HasColumnName("producto_id")
            .IsRequired();

        builder.Property(a => a.ModeloId)
            .HasColumnName("modelo_id")
            .IsRequired();

        builder.Property(a => a.DisenoId)
            .HasColumnName("diseno_id")
            .IsRequired();

        builder.Property(a => a.Color)
            .HasColumnName("color")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(a => a.Genero)
            .HasColumnName("genero")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(a => a.Horizontal)
            .HasColumnName("horizontal")
            .HasColumnType("integer");

        builder.Property(a => a.Puente)
            .HasColumnName("puente")
            .HasColumnType("integer");

        builder.Property(a => a.Longitud)
            .HasColumnName("longitud")
            .HasColumnType("integer");

        builder.HasIndex(a => a.ProductoId)
            .IsUnique()
            .HasDatabaseName("ux_atributo_montura_producto_id");

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(a => a.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ModeloMontura>()
            .WithMany()
            .HasForeignKey(a => a.ModeloId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<DisenoMontura>()
            .WithMany()
            .HasForeignKey(a => a.DisenoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
