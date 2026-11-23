using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class DirectionConfiguration : IEntityTypeConfiguration<Direction>
{
    public void Configure(EntityTypeBuilder<Direction> builder)
    {
        builder.ToTable("directions", table =>
            table.HasCheckConstraint("ck_directions_version", "version >= 0"));

        builder.HasKey(direction => direction.Id).HasName("pk_directions");

        builder.Property(direction => direction.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(direction => direction.Code).HasColumnName("code").HasColumnType("varchar(50)").IsRequired();
        builder.Property(direction => direction.Name).HasColumnName("name").HasColumnType("text").IsRequired();
        builder.Property(direction => direction.IsActive).HasColumnName("is_active").HasColumnType("boolean");
        builder.Property(direction => direction.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.Property(direction => direction.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
        builder.Property(direction => direction.Version).HasColumnName("version").HasColumnType("integer").IsConcurrencyToken();

        builder.HasIndex(direction => direction.Code)
            .IsUnique()
            .HasFilter("is_active")
            .HasDatabaseName("uq_directions_code_active");

        builder.HasData(SeedData.Direction);
    }
}
