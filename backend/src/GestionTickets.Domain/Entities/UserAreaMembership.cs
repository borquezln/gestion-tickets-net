namespace GestionTickets.Domain.Entities;

public sealed class UserAreaMembership
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public Guid AreaId { get; set; }

    public Guid RoleId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public User User { get; set; } = null!;

    public Area Area { get; set; } = null!;

    public Role Role { get; set; } = null!;
}
