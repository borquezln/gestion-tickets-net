using GestionTickets.Domain.Enums;

namespace GestionTickets.Domain.Entities;

public sealed class TicketClosure
{
    public Guid Id { get; set; }

    public Guid TicketId { get; set; }

    public ClosureType ClosureType { get; set; }

    public DateTimeOffset ClosedAt { get; set; }

    public DateTimeOffset? SolvedAt { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    public string? Solution { get; set; }

    public string? CancellationReason { get; set; }

    public Guid ClosedByUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Ticket Ticket { get; set; } = null!;

    public User ClosedByUser { get; set; } = null!;

    public TicketReceipt? Receipt { get; set; }

    public ICollection<TicketTimelineEntry> TimelineEntries { get; } = new List<TicketTimelineEntry>();
}
