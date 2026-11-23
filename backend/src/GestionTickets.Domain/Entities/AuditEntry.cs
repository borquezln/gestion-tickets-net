using GestionTickets.Domain.Enums;

namespace GestionTickets.Domain.Entities;

public sealed class AuditEntry
{
    public Guid Id { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    public Guid? ActorUserId { get; set; }

    public AuditAction Action { get; set; }

    public string EntityType { get; set; } = string.Empty;

    public Guid? EntityId { get; set; }

    public string? Changes { get; set; }

    public User? ActorUser { get; set; }
}
