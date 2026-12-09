using GestionTickets.Application.Abstractions;
using GestionTickets.Domain.Entities;
using GestionTickets.Domain.Enums;

namespace GestionTickets.Infrastructure.Persistence;

internal sealed class SecurityEventService(GestionTicketsDbContext db) : ISecurityEventService
{
    public async Task RecordAsync(
        SecurityEventType eventType,
        bool success,
        Guid? userId = null,
        string? identifier = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        db.SecurityEvents.Add(new SecurityEvent
        {
            Id = Guid.NewGuid(),
            OccurredAt = DateTimeOffset.UtcNow,
            EventType = eventType,
            UserId = userId,
            Identifier = Truncate(identifier, 254),
            IpAddress = Truncate(ipAddress, 45),
            UserAgent = userAgent,
            Success = success
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length <= maxLength ? value : value[..maxLength];
    }
}
