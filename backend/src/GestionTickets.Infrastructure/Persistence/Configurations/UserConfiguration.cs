using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users", table =>
        {
            table.HasCheckConstraint("ck_users_status", "status IN ('ACTIVE', 'INACTIVE')");
            table.HasCheckConstraint("ck_users_membership_version", "membership_version >= 0");
            table.HasCheckConstraint("ck_users_version", "version >= 0");
        });

        builder.HasKey(user => user.Id).HasName("pk_users");

        builder.Property(user => user.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(user => user.Legajo).HasColumnName("legajo").HasColumnType("varchar(50)").IsRequired();
        builder.Property(user => user.Username).HasColumnName("username").HasColumnType("varchar(50)").IsRequired();
        builder.Property(user => user.Email).HasColumnName("email").HasColumnType("varchar(254)").IsRequired();
        builder.Property(user => user.FirstName).HasColumnName("first_name").HasColumnType("text").IsRequired();
        builder.Property(user => user.LastName).HasColumnName("last_name").HasColumnType("text").IsRequired();
        builder.Property(user => user.PasswordHash).HasColumnName("password_hash").HasColumnType("text");
        builder.Property(user => user.PasswordSetAt).HasColumnName("password_set_at").HasColumnType("timestamptz");
        builder.Property(user => user.PasswordMustChange)
            .HasColumnName("password_must_change")
            .HasColumnType("boolean");
        builder.Property(user => user.ProvisionalPasswordExpiresAt)
            .HasColumnName("provisional_password_expires_at")
            .HasColumnType("timestamptz");
        builder.Property(user => user.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasColumnType("varchar(50)")
            .IsRequired();
        builder.Property(user => user.DeactivatedAt).HasColumnName("deactivated_at").HasColumnType("timestamptz");
        builder.Property(user => user.DeactivationReason).HasColumnName("deactivation_reason").HasColumnType("text");
        builder.Property(user => user.ReactivatedAt).HasColumnName("reactivated_at").HasColumnType("timestamptz");
        builder.Property(user => user.LastLoginAt).HasColumnName("last_login_at").HasColumnType("timestamptz");
        builder.Property(user => user.MembershipVersion).HasColumnName("membership_version").HasColumnType("integer");
        builder.Property(user => user.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.Property(user => user.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
        builder.Property(user => user.Version).HasColumnName("version").HasColumnType("integer").IsConcurrencyToken();

        builder.HasIndex(user => user.Status).HasDatabaseName("ix_users_status");

        builder.HasData(SeedData.Superuser);
    }
}
