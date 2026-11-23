namespace GestionTickets.Domain.Entities;

public sealed class TicketReceipt
{
    public Guid Id { get; set; }

    public Guid TicketClosureId { get; set; }

    public string OriginalFileName { get; set; } = string.Empty;

    public string StorageKey { get; set; } = string.Empty;

    public string ContentType { get; set; } = "application/pdf";

    public long SizeBytes { get; set; }

    public string Checksum { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public TicketClosure TicketClosure { get; set; } = null!;
}
