using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class EmpresaFiscalConfiguration : IEntityTypeConfiguration<EmpresaFiscal>
{
    public void Configure(EntityTypeBuilder<EmpresaFiscal> builder)
    {
        builder.ToTable("empresa_fiscal");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(e => e.Ruc)
            .HasColumnName("ruc")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(e => e.RazonSocial)
            .HasColumnName("razon_social")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(e => e.NombreComercial)
            .HasColumnName("nombre_comercial")
            .HasColumnType("text");

        builder.Property(e => e.DireccionFiscal)
            .HasColumnName("direccion_fiscal")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(e => e.Telefono)
            .HasColumnName("telefono")
            .HasColumnType("text");

        builder.Property(e => e.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(e => e.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(e => e.OrganizacionId)
            .IsUnique()
            .HasDatabaseName("ux_empresa_fiscal_organizacion_id");

        builder.HasIndex(e => e.Ruc)
            .IsUnique()
            .HasDatabaseName("ux_empresa_fiscal_ruc");

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(e => e.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
