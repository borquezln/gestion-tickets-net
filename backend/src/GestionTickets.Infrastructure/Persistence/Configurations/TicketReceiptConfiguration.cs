using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class TicketReceiptConfiguration : IEntityTypeConfiguration<TicketReceipt>
{
    public void Configure(EntityTypeBuilder<TicketReceipt> builder)
    {
        builder.ToTable("ticket_receipts", table =>
        {
            table.HasCheckConstraint(
                "ck_ticket_receipts_content_type",
                "content_type = 'application/pdf'");
            table.HasCheckConstraint("ck_ticket_receipts_size_bytes", "size_bytes > 0");
        });

        builder.HasKey(receipt => receipt.Id).HasName("pk_ticket_receipts");

        builder.Property(receipt => receipt.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(receipt => receipt.TicketClosureId)
            .HasColumnName("ticket_closure_id")
            .HasColumnType("uuid");
        builder.Property(receipt => receipt.OriginalFileName)
            .HasColumnName("original_file_name")
            .HasColumnType("varchar(255)")
            .IsRequired();
        builder.Property(receipt => receipt.StorageKey)
            .HasColumnName("storage_key")
            .HasColumnType("varchar(200)")
            .IsRequired();
        builder.Property(receipt => receipt.ContentType)
            .HasColumnName("content_type")
            .HasColumnType("varchar(100)")
            .IsRequired();
        builder.Property(receipt => receipt.SizeBytes).HasColumnName("size_bytes").HasColumnType("bigint");
        builder.Property(receipt => receipt.Checksum)
            .HasColumnName("checksum")
            .HasColumnType("varchar(64)")
            .IsRequired();
        builder.Property(receipt => receipt.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");

        builder.HasOne(receipt => receipt.TicketClosure)
            .WithOne(closure => closure.Receipt)
            .HasForeignKey<TicketReceipt>(receipt => receipt.TicketClosureId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_ticket_receipts_ticket_closure_id");

        builder.HasIndex(receipt => receipt.TicketClosureId)
            .IsUnique()
            .HasDatabaseName("uq_ticket_receipts_ticket_closure_id");
    }
}
