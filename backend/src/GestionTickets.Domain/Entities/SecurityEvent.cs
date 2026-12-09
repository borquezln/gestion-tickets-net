using GestionTickets.Domain.Enums;

namespace GestionTickets.Domain.Entities;

public sealed class SecurityEvent
{
    public Guid Id { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    public SecurityEventType EventType { get; set; }

    public Guid? UserId { get; set; }

    public string? Identifier { get; set; }

    public string? IpAddress { get; set; }

    public string? UserAgent { get; set; }

    public bool Success { get; set; }

    public User? User { get; set; }
}
