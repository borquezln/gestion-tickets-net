using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class TicketClosureConfiguration : IEntityTypeConfiguration<TicketClosure>
{
    public void Configure(EntityTypeBuilder<TicketClosure> builder)
    {
        builder.ToTable("ticket_closures", table =>
        {
            table.HasCheckConstraint(
                "ck_ticket_closures_closure_type",
                "closure_type IN ('COMPLETED', 'CANCELLED')");
            table.HasCheckConstraint(
                "ck_ticket_closures_completed",
                "closure_type <> 'COMPLETED' OR (solved_at IS NOT NULL AND solution IS NOT NULL "
                + "AND btrim(solution) <> '' AND cancelled_at IS NULL AND cancellation_reason IS NULL)");
            table.HasCheckConstraint(
                "ck_ticket_closures_cancelled",
                "closure_type <> 'CANCELLED' OR (cancelled_at IS NOT NULL AND cancellation_reason IS NOT NULL "
                + "AND btrim(cancellation_reason) <> '' AND solved_at IS NULL AND solution IS NULL)");
        });

        builder.HasKey(closure => closure.Id).HasName("pk_ticket_closures");

        builder.HasAlternateKey(closure => new { closure.Id, closure.TicketId })
            .HasName("uq_ticket_closures_id_ticket_id");

        builder.Property(closure => closure.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(closure => closure.TicketId).HasColumnName("ticket_id").HasColumnType("uuid");
        builder.Property(closure => closure.ClosureType)
            .HasColumnName("closure_type")
            .HasConversion<string>()
            .HasColumnType("varchar(50)")
            .IsRequired();
        builder.Property(closure => closure.ClosedAt).HasColumnName("closed_at").HasColumnType("timestamptz");
        builder.Property(closure => closure.SolvedAt).HasColumnName("solved_at").HasColumnType("timestamptz");
        builder.Property(closure => closure.CancelledAt).HasColumnName("cancelled_at").HasColumnType("timestamptz");
        builder.Property(closure => closure.Solution).HasColumnName("solution").HasColumnType("text");
        builder.Property(closure => closure.CancellationReason)
            .HasColumnName("cancellation_reason")
            .HasColumnType("text");
        builder.Property(closure => closure.ClosedByUserId).HasColumnName("closed_by_user_id").HasColumnType("uuid");
        builder.Property(closure => closure.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");

        builder.HasOne(closure => closure.Ticket)
            .WithMany(ticket => ticket.Closures)
            .HasForeignKey(closure => closure.TicketId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_ticket_closures_ticket_id");

        builder.HasOne(closure => closure.ClosedByUser)
            .WithMany()
            .HasForeignKey(closure => closure.ClosedByUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_ticket_closures_closed_by_user_id");

        builder.HasIndex(closure => new { closure.TicketId, closure.ClosedAt })
            .HasDatabaseName("ix_ticket_closures_ticket_id_closed_at");
        builder.HasIndex(closure => closure.ClosedByUserId)
            .HasDatabaseName("ix_ticket_closures_closed_by_user_id");
    }
}
