using GestionTickets.Domain.Enums;

namespace GestionTickets.Domain.Entities;

public sealed class LoginAttempt
{
    public LoginAttemptScope Scope { get; set; }

    public string Key { get; set; } = string.Empty;

    public DateTimeOffset WindowStart { get; set; }

    public int Count { get; set; }
}
