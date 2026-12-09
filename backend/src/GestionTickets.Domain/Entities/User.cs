using GestionTickets.Domain.Enums;

namespace GestionTickets.Domain.Entities;

public sealed class User
{
    public Guid Id { get; set; }

    public string Legajo { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string? PasswordHash { get; set; }

    public DateTimeOffset? PasswordSetAt { get; set; }

    public bool PasswordMustChange { get; set; }

    public DateTimeOffset? ProvisionalPasswordExpiresAt { get; set; }

    public UserStatus Status { get; set; } = UserStatus.ACTIVE;

    public DateTimeOffset? DeactivatedAt { get; set; }

    public string? DeactivationReason { get; set; }

    public DateTimeOffset? ReactivatedAt { get; set; }

    public DateTimeOffset? LastLoginAt { get; set; }

    public int MembershipVersion { get; set; } = 1;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int Version { get; set; } = 1;

    public ICollection<UserAreaMembership> Memberships { get; } = new List<UserAreaMembership>();
}
