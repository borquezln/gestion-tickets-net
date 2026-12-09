using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class UserAreaMembershipConfiguration : IEntityTypeConfiguration<UserAreaMembership>
{
    public void Configure(EntityTypeBuilder<UserAreaMembership> builder)
    {
        builder.ToTable("user_area_memberships");

        builder.HasKey(membership => membership.Id).HasName("pk_user_area_memberships");

        builder.Property(membership => membership.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(membership => membership.UserId).HasColumnName("user_id").HasColumnType("uuid");
        builder.Property(membership => membership.AreaId).HasColumnName("area_id").HasColumnType("uuid");
        builder.Property(membership => membership.RoleId).HasColumnName("role_id").HasColumnType("uuid");
        builder.Property(membership => membership.IsActive).HasColumnName("is_active").HasColumnType("boolean");
        builder.Property(membership => membership.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.Property(membership => membership.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");

        builder.HasOne(membership => membership.User)
            .WithMany(user => user.Memberships)
            .HasForeignKey(membership => membership.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_user_area_memberships_user_id");

        builder.HasOne(membership => membership.Area)
            .WithMany(area => area.Memberships)
            .HasForeignKey(membership => membership.AreaId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_user_area_memberships_area_id");

        builder.HasOne(membership => membership.Role)
            .WithMany(role => role.Memberships)
            .HasForeignKey(membership => membership.RoleId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_user_area_memberships_role_id");

        builder.HasIndex(membership => membership.UserId)
            .HasDatabaseName("ix_user_area_memberships_user_id");
        builder.HasIndex(membership => membership.AreaId)
            .HasDatabaseName("ix_user_area_memberships_area_id");
        builder.HasIndex(membership => membership.RoleId)
            .HasDatabaseName("ix_user_area_memberships_role_id");

        builder.HasIndex(membership => new { membership.UserId, membership.AreaId })
            .IsUnique()
            .HasFilter("is_active")
            .HasDatabaseName("uq_user_area_memberships_user_id_area_id_active");

        builder.HasData(SeedData.Membership);
    }
}
