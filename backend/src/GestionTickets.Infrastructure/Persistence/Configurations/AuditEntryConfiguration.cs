using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("audit_entries", table =>
            table.HasCheckConstraint(
                "ck_audit_entries_action",
                "action IN ('CREATE', 'UPDATE', 'DELETE', 'RESTORE', 'ASSIGN', 'REASSIGN', 'TAKE', "
                + "'START', 'COMPLETE', 'CANCEL', 'REOPEN', 'DEACTIVATE', 'REACTIVATE', "
                + "'ROLE_CHANGE', 'MEMBERSHIP_CHANGE', 'SETTING_CHANGE')"));

        builder.HasKey(entry => entry.Id).HasName("pk_audit_entries");

        builder.Property(entry => entry.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(entry => entry.OccurredAt).HasColumnName("occurred_at").HasColumnType("timestamptz");
        builder.Property(entry => entry.ActorUserId).HasColumnName("actor_user_id").HasColumnType("uuid");
        builder.Property(entry => entry.Action)
            .HasColumnName("action")
            .HasConversion<string>()
            .HasColumnType("varchar(50)")
            .IsRequired();
        builder.Property(entry => entry.EntityType)
            .HasColumnName("entity_type")
            .HasColumnType("varchar(100)")
            .IsRequired();
        builder.Property(entry => entry.EntityId).HasColumnName("entity_id").HasColumnType("uuid");
        builder.Property(entry => entry.Changes).HasColumnName("changes").HasColumnType("jsonb");

        builder.HasOne(entry => entry.ActorUser)
            .WithMany()
            .HasForeignKey(entry => entry.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_audit_entries_actor_user_id");

        builder.HasIndex(entry => entry.OccurredAt).HasDatabaseName("ix_audit_entries_occurred_at");
        builder.HasIndex(entry => entry.ActorUserId).HasDatabaseName("ix_audit_entries_actor_user_id");
        builder.HasIndex(entry => new { entry.EntityType, entry.EntityId })
            .HasDatabaseName("ix_audit_entries_entity_type_entity_id");
    }
}
