using GestionTickets.Domain.Enums;

namespace GestionTickets.Application.Abstractions;

public interface ISystemSettingWriter
{
    Task UpdateAsync(
        SettingKey key,
        string value,
        int expectedVersion,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
}
