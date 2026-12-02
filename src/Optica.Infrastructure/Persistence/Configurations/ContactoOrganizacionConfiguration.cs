using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class ContactoOrganizacionConfiguration : IEntityTypeConfiguration<ContactoOrganizacion>
{
    public void Configure(EntityTypeBuilder<ContactoOrganizacion> builder)
    {
        builder.ToTable("contacto_organizacion");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(c => c.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(c => c.Nombres)
            .HasColumnName("nombres")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(c => c.ApellidoPaterno)
            .HasColumnName("apellido_paterno")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(c => c.ApellidoMaterno)
            .HasColumnName("apellido_materno")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(c => c.Dni)
            .HasColumnName("dni")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(c => c.Email)
            .HasColumnName("email")
            .HasColumnType("text");

        builder.Property(c => c.Telefono)
            .HasColumnName("telefono")
            .HasColumnType("text");

        builder.Property(c => c.Celular)
            .HasColumnName("celular")
            .HasColumnType("text");

        builder.Property(c => c.Cargo)
            .HasColumnName("cargo")
            .HasColumnType("text");

        builder.Property(c => c.EsPrincipal)
            .HasColumnName("es_principal")
            .IsRequired();

        builder.Property(c => c.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(c => c.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(c => c.OrganizacionId, "ix_contacto_organizacion_organizacion_id");

        builder.HasIndex(c => c.OrganizacionId, "ux_contacto_organizacion_principal_activo")
            .IsUnique()
            .HasFilter("\"es_principal\" AND \"activo\"");

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(c => c.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
