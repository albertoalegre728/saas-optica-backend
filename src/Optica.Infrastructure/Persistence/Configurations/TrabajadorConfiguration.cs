using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class TrabajadorConfiguration : IEntityTypeConfiguration<Trabajador>
{
    public void Configure(EntityTypeBuilder<Trabajador> builder)
    {
        builder.ToTable("trabajador");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(t => t.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(t => t.TipoDocumento)
            .HasColumnName("tipo_documento")
            .HasConversion<string>()
            .HasColumnType("text")
            .IsRequired();

        builder.Property(t => t.NumeroDocumento)
            .HasColumnName("numero_documento")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(t => t.Nombres)
            .HasColumnName("nombres")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(t => t.ApellidoPaterno)
            .HasColumnName("apellido_paterno")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(t => t.ApellidoMaterno)
            .HasColumnName("apellido_materno")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(t => t.FechaNacimiento)
            .HasColumnName("fecha_nacimiento")
            .HasColumnType("date");

        builder.Property(t => t.Direccion)
            .HasColumnName("direccion")
            .HasColumnType("text");

        builder.Property(t => t.Telefono)
            .HasColumnName("telefono")
            .HasColumnType("text");

        builder.Property(t => t.Celular)
            .HasColumnName("celular")
            .HasColumnType("text");

        builder.Property(t => t.Email)
            .HasColumnName("email")
            .HasColumnType("text");

        builder.Property(t => t.Cargo)
            .HasColumnName("cargo")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(t => t.Sexo)
            .HasColumnName("sexo")
            .HasConversion<string>()
            .HasColumnType("text");

        builder.Property(t => t.FechaIngreso)
            .HasColumnName("fecha_ingreso")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(t => t.FechaCese)
            .HasColumnName("fecha_cese")
            .HasColumnType("date");

        builder.Property(t => t.UsuarioId)
            .HasColumnName("usuario_id");

        builder.Property(t => t.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(t => t.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(t => t.OrganizacionId)
            .HasDatabaseName("ix_trabajador_organizacion_id");

        builder.HasIndex(t => new { t.OrganizacionId, t.TipoDocumento, t.NumeroDocumento })
            .IsUnique()
            .HasDatabaseName("ux_trabajador_documento_por_organizacion");

        builder.HasIndex(t => t.UsuarioId)
            .IsUnique()
            .HasDatabaseName("ux_trabajador_usuario_id");

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(t => t.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(t => new { t.UsuarioId, t.OrganizacionId })
            .HasPrincipalKey(u => new { u.Id, u.OrganizacionId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
