using GestionTickets.Domain.Enums;

namespace GestionTickets.Domain.Entities;

public sealed class Ticket
{
    public Guid Id { get; set; }

    public long TicketNumber { get; set; }

    public TicketType Type { get; set; }

    public string Description { get; set; } = string.Empty;

    public Guid AreaId { get; set; }

    public string? ElectronicNoteId { get; set; }

    public string? AffectedPersonName { get; set; }

    public string? AffectedPhone { get; set; }

    public DateTimeOffset ProblemDate { get; set; }

    public TicketStatus Status { get; set; } = TicketStatus.PENDING;

    public Guid? AssignedUserId { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? LastClosureId { get; set; }

    public bool IsDeleted { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public Guid? DeletedByUserId { get; set; }

    public string? DeletionReason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int Version { get; set; } = 1;

    public Area Area { get; set; } = null!;

    public User CreatedByUser { get; set; } = null!;

    public User? AssignedUser { get; set; }

    public User? DeletedByUser { get; set; }

    public TicketClosure? LastClosure { get; set; }

    public ICollection<TicketClosure> Closures { get; } = new List<TicketClosure>();

    public ICollection<TicketTimelineEntry> TimelineEntries { get; } = new List<TicketTimelineEntry>();
}
