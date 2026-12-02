using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class LaboratorioConfiguration : IEntityTypeConfiguration<Laboratorio>
{
    public void Configure(EntityTypeBuilder<Laboratorio> builder)
    {
        builder.ToTable("laboratorio");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(l => l.ProveedorId)
            .HasColumnName("proveedor_id")
            .IsRequired();

        builder.HasIndex(l => l.ProveedorId)
            .IsUnique()
            .HasDatabaseName("ux_laboratorio_proveedor_id");

        builder.Property(l => l.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(l => l.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne<Proveedor>()
            .WithMany()
            .HasForeignKey(l => l.ProveedorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
