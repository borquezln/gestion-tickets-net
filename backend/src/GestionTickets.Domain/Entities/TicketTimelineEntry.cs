using GestionTickets.Domain.Enums;

namespace GestionTickets.Domain.Entities;

public sealed class TicketTimelineEntry
{
    public Guid Id { get; set; }

    public Guid TicketId { get; set; }

    public Guid? TicketClosureId { get; set; }

    public TimelineEventType EventType { get; set; }

    public TicketStatus? FromStatus { get; set; }

    public TicketStatus? ToStatus { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    public Guid ActorUserId { get; set; }

    public string? Metadata { get; set; }

    public Ticket Ticket { get; set; } = null!;

    public TicketClosure? TicketClosure { get; set; }

    public User ActorUser { get; set; } = null!;
}
