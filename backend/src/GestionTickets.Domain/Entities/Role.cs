using GestionTickets.Domain.Enums;

namespace GestionTickets.Domain.Entities;

public sealed class Role
{
    public Guid Id { get; set; }

    public RoleCode Code { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<UserAreaMembership> Memberships { get; } = new List<UserAreaMembership>();

    public ICollection<RolePermission> RolePermissions { get; } = new List<RolePermission>();
}
