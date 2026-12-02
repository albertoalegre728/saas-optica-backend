using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.ToTable("cliente");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(c => c.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(c => c.TipoCliente)
            .HasColumnName("tipo_cliente")
            .HasConversion<string>()
            .HasColumnType("text")
            .IsRequired();

        builder.Property(c => c.TipoDocumento)
            .HasColumnName("tipo_documento")
            .HasConversion<string>()
            .HasColumnType("text")
            .IsRequired();

        builder.Property(c => c.NumeroDocumento)
            .HasColumnName("numero_documento")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(c => c.Nombres)
            .HasColumnName("nombres")
            .HasColumnType("text");

        builder.Property(c => c.ApellidoPaterno)
            .HasColumnName("apellido_paterno")
            .HasColumnType("text");

        builder.Property(c => c.ApellidoMaterno)
            .HasColumnName("apellido_materno")
            .HasColumnType("text");

        builder.Property(c => c.FechaNacimiento)
            .HasColumnName("fecha_nacimiento")
            .HasColumnType("date");

        builder.Property(c => c.OcupacionId)
            .HasColumnName("ocupacion_id");

        builder.Property(c => c.Sexo)
            .HasColumnName("sexo")
            .HasConversion<string>()
            .HasColumnType("text");

        builder.Property(c => c.RazonSocial)
            .HasColumnName("razon_social")
            .HasColumnType("text");

        builder.Property(c => c.Direccion)
            .HasColumnName("direccion")
            .HasColumnType("text");

        builder.Property(c => c.Telefono)
            .HasColumnName("telefono")
            .HasColumnType("text");

        builder.Property(c => c.Celular)
            .HasColumnName("celular")
            .HasColumnType("text");

        builder.Property(c => c.Email)
            .HasColumnName("email")
            .HasColumnType("text");

        builder.Property(c => c.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(c => c.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(c => c.OrganizacionId)
            .HasDatabaseName("ix_cliente_organizacion_id");

        builder.HasIndex(c => new { c.OrganizacionId, c.TipoDocumento, c.NumeroDocumento })
            .IsUnique()
            .HasDatabaseName("ux_cliente_documento_por_organizacion");

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(c => c.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Ocupacion>()
            .WithMany()
            .HasForeignKey(c => c.OcupacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
