using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence.Configurations;

public class OcupacionConfiguration : IEntityTypeConfiguration<Ocupacion>
{
    public void Configure(EntityTypeBuilder<Ocupacion> builder)
    {
        builder.ToTable("ocupacion");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(o => o.Nombre)
            .HasColumnName("nombre")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(o => o.Activo)
            .HasColumnName("activo")
            .IsRequired();
    }
}
