using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class AtributoLenteContactoConfiguration : IEntityTypeConfiguration<AtributoLenteContacto>
{
    public void Configure(EntityTypeBuilder<AtributoLenteContacto> builder)
    {
        builder.ToTable("atributo_lente_contacto");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(a => a.ProductoId)
            .HasColumnName("producto_id")
            .IsRequired();

        builder.Property(a => a.TipoUsoId)
            .HasColumnName("tipo_uso_id")
            .IsRequired();

        builder.HasIndex(a => a.ProductoId)
            .IsUnique()
            .HasDatabaseName("ux_atributo_lente_contacto_producto_id");

        builder.HasOne<Producto>()
            .WithMany()
            .HasForeignKey(a => a.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<TipoUso>()
            .WithMany()
            .HasForeignKey(a => a.TipoUsoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
