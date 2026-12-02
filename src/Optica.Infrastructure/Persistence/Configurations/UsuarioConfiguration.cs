using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuario");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(u => u.OrganizacionId)
            .HasColumnName("organizacion_id")
            .IsRequired();

        builder.Property(u => u.Username)
            .HasColumnName("username")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(u => u.Email)
            .HasColumnName("email")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(u => u.PasswordHash)
            .HasColumnName("password_hash")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(u => u.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(u => u.Activo)
            .HasColumnName("activo")
            .IsRequired();

        builder.Property(u => u.FechaCreacion)
            .HasColumnName("fecha_creacion")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasIndex(u => u.OrganizacionId)
            .HasDatabaseName("ix_usuario_organizacion_id");

        builder.HasOne<Organizacion>()
            .WithMany()
            .HasForeignKey(u => u.OrganizacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
