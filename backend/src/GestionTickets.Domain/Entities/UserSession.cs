namespace GestionTickets.Domain.Entities;

public sealed class UserSession
{
    public string SessionId { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    public DateTimeOffset IssuedAt { get; set; }

    public DateTimeOffset LastActivityAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public int MembershipVersion { get; set; } = 1;

    public bool IsRevoked { get; set; }

    public string Ticket { get; set; } = string.Empty;

    public User User { get; set; } = null!;
}
