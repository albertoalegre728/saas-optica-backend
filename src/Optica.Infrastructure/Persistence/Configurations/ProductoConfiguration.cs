using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable("producto");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(p => p.Codigo)
            .HasColumnName("codigo")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(p => p.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(p => p.FamiliaId)
            .HasColumnName("familia_id")
            .IsRequired();

        builder.Property(p => p.LaboratorioId)
            .HasColumnName("laboratorio_id");

        builder.Property(p => p.IdOrganizacionCreadora)
            .HasColumnName("id_organizacion_creadora");

        builder.Property(p => p.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(p => p.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(p => p.FamiliaId)
            .HasDatabaseName("ix_producto_familia_id");

        builder.HasIndex(p => p.LaboratorioId)
            .HasDatabaseName("ix_producto_laboratorio_id");

        builder.HasIndex(p => p.IdOrganizacionCreadora)
            .HasDatabaseName("ix_producto_id_organizacion_creadora");

        builder.HasOne<Familia>()
            .WithMany()
            .HasForeignKey(p => p.FamiliaId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Laboratorio>()
            .WithMany()
            .HasForeignKey(p => p.LaboratorioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(p => p.IdOrganizacionCreadora)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
