using GestionTickets.Domain.Enums;

namespace GestionTickets.Application.Abstractions;

public interface ISecurityEventService
{
    Task RecordAsync(
        SecurityEventType eventType,
        bool success,
        Guid? userId = null,
        string? identifier = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default);
}
