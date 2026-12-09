using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions", table =>
        {
            table.HasCheckConstraint("ck_user_sessions_membership_version", "membership_version >= 0");
        });

        builder.HasKey(session => session.SessionId).HasName("pk_user_sessions");

        builder.Property(session => session.SessionId)
            .HasColumnName("session_id")
            .HasColumnType("varchar(100)")
            .IsRequired();
        builder.Property(session => session.UserId).HasColumnName("user_id").HasColumnType("uuid");
        builder.Property(session => session.IssuedAt).HasColumnName("issued_at").HasColumnType("timestamptz");
        builder.Property(session => session.LastActivityAt)
            .HasColumnName("last_activity_at")
            .HasColumnType("timestamptz");
        builder.Property(session => session.ExpiresAt).HasColumnName("expires_at").HasColumnType("timestamptz");
        builder.Property(session => session.MembershipVersion)
            .HasColumnName("membership_version")
            .HasColumnType("integer");
        builder.Property(session => session.IsRevoked).HasColumnName("is_revoked").HasColumnType("boolean");
        builder.Property(session => session.Ticket).HasColumnName("ticket").HasColumnType("text").IsRequired();

        builder.HasOne(session => session.User)
            .WithMany()
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_user_sessions_user_id");

        builder.HasIndex(session => session.UserId)
            .HasDatabaseName("ix_user_sessions_user_id");
        builder.HasIndex(session => session.ExpiresAt)
            .HasDatabaseName("ix_user_sessions_expires_at");
        builder.HasIndex(session => new { session.UserId, session.IsRevoked })
            .HasDatabaseName("ix_user_sessions_user_id_is_revoked");
    }
}
