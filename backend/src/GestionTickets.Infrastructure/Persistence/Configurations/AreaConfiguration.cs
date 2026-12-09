using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class AreaConfiguration : IEntityTypeConfiguration<Area>
{
    public void Configure(EntityTypeBuilder<Area> builder)
    {
        builder.ToTable("areas", table =>
            table.HasCheckConstraint("ck_areas_version", "version >= 0"));

        builder.HasKey(area => area.Id).HasName("pk_areas");

        builder.Property(area => area.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(area => area.Code).HasColumnName("code").HasColumnType("varchar(50)").IsRequired();
        builder.Property(area => area.Name).HasColumnName("name").HasColumnType("text").IsRequired();
        builder.Property(area => area.DirectionId).HasColumnName("direction_id").HasColumnType("uuid");
        builder.Property(area => area.IsActive).HasColumnName("is_active").HasColumnType("boolean");
        builder.Property(area => area.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.Property(area => area.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
        builder.Property(area => area.Version).HasColumnName("version").HasColumnType("integer").IsConcurrencyToken();

        builder.HasOne(area => area.Direction)
            .WithMany(direction => direction.Areas)
            .HasForeignKey(area => area.DirectionId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_areas_direction_id");

        builder.HasIndex(area => area.DirectionId).HasDatabaseName("ix_areas_direction_id");
        builder.HasIndex(area => area.Code).IsUnique().HasDatabaseName("uq_areas_code");

        builder.HasData(SeedData.Area);
    }
}
