using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class TicketTimelineEntryConfiguration : IEntityTypeConfiguration<TicketTimelineEntry>
{
    public void Configure(EntityTypeBuilder<TicketTimelineEntry> builder)
    {
        builder.ToTable("ticket_timeline_entries", table =>
        {
            table.HasCheckConstraint(
                "ck_ticket_timeline_entries_event_type",
                "event_type IN ('CREATED', 'EDITED', 'ASSIGNED', 'REASSIGNED', 'TAKEN', 'STARTED', "
                + "'COMPLETED', 'CANCELLED', 'REOPENED', 'DELETED', 'RESTORED')");
            table.HasCheckConstraint(
                "ck_ticket_timeline_entries_from_status",
                "from_status IS NULL OR from_status IN ('PENDING', 'IN_PROGRESS', 'COMPLETED', 'CANCELLED')");
            table.HasCheckConstraint(
                "ck_ticket_timeline_entries_to_status",
                "to_status IS NULL OR to_status IN ('PENDING', 'IN_PROGRESS', 'COMPLETED', 'CANCELLED')");
        });

        builder.HasKey(entry => entry.Id).HasName("pk_ticket_timeline_entries");

        builder.Property(entry => entry.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(entry => entry.TicketId).HasColumnName("ticket_id").HasColumnType("uuid");
        builder.Property(entry => entry.TicketClosureId).HasColumnName("ticket_closure_id").HasColumnType("uuid");
        builder.Property(entry => entry.EventType)
            .HasColumnName("event_type")
            .HasConversion<string>()
            .HasColumnType("varchar(50)")
            .IsRequired();
        builder.Property(entry => entry.FromStatus)
            .HasColumnName("from_status")
            .HasConversion<string>()
            .HasColumnType("varchar(50)");
        builder.Property(entry => entry.ToStatus)
            .HasColumnName("to_status")
            .HasConversion<string>()
            .HasColumnType("varchar(50)");
        builder.Property(entry => entry.OccurredAt).HasColumnName("occurred_at").HasColumnType("timestamptz");
        builder.Property(entry => entry.ActorUserId).HasColumnName("actor_user_id").HasColumnType("uuid");
        builder.Property(entry => entry.Metadata).HasColumnName("metadata").HasColumnType("jsonb");

        builder.HasOne(entry => entry.Ticket)
            .WithMany(ticket => ticket.TimelineEntries)
            .HasForeignKey(entry => entry.TicketId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_ticket_timeline_entries_ticket_id");

        builder.HasOne(entry => entry.TicketClosure)
            .WithMany(closure => closure.TimelineEntries)
            .HasForeignKey(entry => new { entry.TicketClosureId, entry.TicketId })
            .HasPrincipalKey(closure => new { closure.Id, closure.TicketId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_ticket_timeline_entries_ticket_closure_id");

        builder.HasOne(entry => entry.ActorUser)
            .WithMany()
            .HasForeignKey(entry => entry.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_ticket_timeline_entries_actor_user_id");

        builder.HasIndex(entry => new { entry.TicketId, entry.OccurredAt })
            .HasDatabaseName("ix_ticket_timeline_entries_ticket_id_occurred_at");
        builder.HasIndex(entry => entry.TicketClosureId)
            .HasDatabaseName("ix_ticket_timeline_entries_ticket_closure_id");
        builder.HasIndex(entry => entry.ActorUserId)
            .HasDatabaseName("ix_ticket_timeline_entries_actor_user_id");
    }
}
