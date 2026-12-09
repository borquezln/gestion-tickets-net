using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class SecurityEventConfiguration : IEntityTypeConfiguration<SecurityEvent>
{
    public void Configure(EntityTypeBuilder<SecurityEvent> builder)
    {
        builder.ToTable("security_events", table =>
            table.HasCheckConstraint(
                "ck_security_events_event_type",
                "event_type IN ('LOGIN_SUCCESS', 'LOGIN_FAILURE', 'LOGOUT', 'ACCOUNT_LOCKED', "
                + "'RATE_LIMITED', 'SESSION_INVALIDATED')"));

        builder.HasKey(securityEvent => securityEvent.Id).HasName("pk_security_events");

        builder.Property(securityEvent => securityEvent.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(securityEvent => securityEvent.OccurredAt)
            .HasColumnName("occurred_at")
            .HasColumnType("timestamptz");
        builder.Property(securityEvent => securityEvent.EventType)
            .HasColumnName("event_type")
            .HasConversion<string>()
            .HasColumnType("varchar(50)")
            .IsRequired();
        builder.Property(securityEvent => securityEvent.UserId).HasColumnName("user_id").HasColumnType("uuid");
        builder.Property(securityEvent => securityEvent.Identifier)
            .HasColumnName("identifier")
            .HasColumnType("varchar(254)");
        builder.Property(securityEvent => securityEvent.IpAddress)
            .HasColumnName("ip_address")
            .HasColumnType("varchar(45)");
        builder.Property(securityEvent => securityEvent.UserAgent).HasColumnName("user_agent").HasColumnType("text");
        builder.Property(securityEvent => securityEvent.Success).HasColumnName("success").HasColumnType("boolean");

        builder.HasOne(securityEvent => securityEvent.User)
            .WithMany()
            .HasForeignKey(securityEvent => securityEvent.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_security_events_user_id");

        builder.HasIndex(securityEvent => securityEvent.OccurredAt)
            .HasDatabaseName("ix_security_events_occurred_at");
        builder.HasIndex(securityEvent => securityEvent.UserId)
            .HasDatabaseName("ix_security_events_user_id");
        builder.HasIndex(securityEvent => securityEvent.EventType)
            .HasDatabaseName("ix_security_events_event_type");
    }
}
