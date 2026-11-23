using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("tickets", table =>
        {
            table.HasCheckConstraint("ck_tickets_type", "type IN ('INCIDENT', 'TASK')");
            table.HasCheckConstraint(
                "ck_tickets_status",
                "status IN ('PENDING', 'IN_PROGRESS', 'COMPLETED', 'CANCELLED')");
            table.HasCheckConstraint("ck_tickets_ticket_number", "ticket_number > 0");
            table.HasCheckConstraint("ck_tickets_version", "version >= 0");
            table.HasCheckConstraint(
                "ck_tickets_deletion",
                "(is_deleted = false AND deleted_at IS NULL AND deleted_by_user_id IS NULL AND deletion_reason IS NULL) "
                + "OR (is_deleted = true AND deleted_at IS NOT NULL AND deleted_by_user_id IS NOT NULL "
                + "AND deletion_reason IS NOT NULL AND btrim(deletion_reason) <> '')");
        });

        builder.HasKey(ticket => ticket.Id).HasName("pk_tickets");

        builder.Property(ticket => ticket.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(ticket => ticket.TicketNumber)
            .HasColumnName("ticket_number")
            .HasColumnType("bigint")
            .HasDefaultValueSql("nextval('ticket_number_seq')")
            .ValueGeneratedOnAdd();
        builder.Property(ticket => ticket.Type)
            .HasColumnName("type")
            .HasConversion<string>()
            .HasColumnType("varchar(50)")
            .IsRequired();
        builder.Property(ticket => ticket.Description).HasColumnName("description").HasColumnType("text").IsRequired();
        builder.Property(ticket => ticket.AreaId).HasColumnName("area_id").HasColumnType("uuid");
        builder.Property(ticket => ticket.ElectronicNoteId).HasColumnName("electronic_note_id").HasColumnType("text");
        builder.Property(ticket => ticket.AffectedPersonName).HasColumnName("affected_person_name").HasColumnType("text");
        builder.Property(ticket => ticket.AffectedPhone).HasColumnName("affected_phone").HasColumnType("text");
        builder.Property(ticket => ticket.ProblemDate).HasColumnName("problem_date").HasColumnType("timestamptz");
        builder.Property(ticket => ticket.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasColumnType("varchar(50)")
            .IsRequired();
        builder.Property(ticket => ticket.AssignedUserId).HasColumnName("assigned_user_id").HasColumnType("uuid");
        builder.Property(ticket => ticket.CreatedByUserId).HasColumnName("created_by_user_id").HasColumnType("uuid");
        builder.Property(ticket => ticket.LastClosureId).HasColumnName("last_closure_id").HasColumnType("uuid");
        builder.Property(ticket => ticket.IsDeleted).HasColumnName("is_deleted").HasColumnType("boolean");
        builder.Property(ticket => ticket.DeletedAt).HasColumnName("deleted_at").HasColumnType("timestamptz");
        builder.Property(ticket => ticket.DeletedByUserId).HasColumnName("deleted_by_user_id").HasColumnType("uuid");
        builder.Property(ticket => ticket.DeletionReason).HasColumnName("deletion_reason").HasColumnType("text");
        builder.Property(ticket => ticket.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.Property(ticket => ticket.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
        builder.Property(ticket => ticket.Version).HasColumnName("version").HasColumnType("integer").IsConcurrencyToken();

        builder.HasOne(ticket => ticket.Area)
            .WithMany(area => area.Tickets)
            .HasForeignKey(ticket => ticket.AreaId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_tickets_area_id");

        builder.HasOne(ticket => ticket.CreatedByUser)
            .WithMany()
            .HasForeignKey(ticket => ticket.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_tickets_created_by_user_id");

        builder.HasOne(ticket => ticket.AssignedUser)
            .WithMany()
            .HasForeignKey(ticket => ticket.AssignedUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_tickets_assigned_user_id");

        builder.HasOne(ticket => ticket.DeletedByUser)
            .WithMany()
            .HasForeignKey(ticket => ticket.DeletedByUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_tickets_deleted_by_user_id");

        builder.HasOne(ticket => ticket.LastClosure)
            .WithMany()
            .HasForeignKey(ticket => new { ticket.LastClosureId, ticket.Id })
            .HasPrincipalKey(closure => new { closure.Id, closure.TicketId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_tickets_last_closure_id");

        builder.HasIndex(ticket => ticket.TicketNumber)
            .IsUnique()
            .HasDatabaseName("uq_tickets_ticket_number");
        builder.HasIndex(ticket => ticket.AreaId).HasDatabaseName("ix_tickets_area_id");
        builder.HasIndex(ticket => ticket.CreatedByUserId).HasDatabaseName("ix_tickets_created_by_user_id");
        builder.HasIndex(ticket => ticket.AssignedUserId).HasDatabaseName("ix_tickets_assigned_user_id");
        builder.HasIndex(ticket => ticket.DeletedByUserId).HasDatabaseName("ix_tickets_deleted_by_user_id");
        builder.HasIndex(ticket => ticket.LastClosureId).HasDatabaseName("ix_tickets_last_closure_id");
        builder.HasIndex(ticket => ticket.Status).HasDatabaseName("ix_tickets_status");
        builder.HasIndex(ticket => ticket.IsDeleted).HasDatabaseName("ix_tickets_is_deleted");
    }
}
