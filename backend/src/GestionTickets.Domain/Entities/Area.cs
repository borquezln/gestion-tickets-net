namespace GestionTickets.Domain.Entities;

public sealed class Area
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public Guid DirectionId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int Version { get; set; } = 1;

    public Direction Direction { get; set; } = null!;

    public ICollection<UserAreaMembership> Memberships { get; } = new List<UserAreaMembership>();

    public ICollection<Ticket> Tickets { get; } = new List<Ticket>();
}
