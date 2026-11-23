using GestionTickets.Domain.Enums;

namespace GestionTickets.Domain.Entities;

public sealed class SystemSetting
{
    public SettingKey Key { get; set; }

    public string Value { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    public Guid UpdatedByUserId { get; set; }

    public int Version { get; set; } = 1;

    public User UpdatedByUser { get; set; } = null!;
}
