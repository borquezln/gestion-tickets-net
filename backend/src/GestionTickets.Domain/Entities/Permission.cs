namespace GestionTickets.Domain.Entities;

public sealed class Permission
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Resource { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public ICollection<RolePermission> RolePermissions { get; } = new List<RolePermission>();
}
