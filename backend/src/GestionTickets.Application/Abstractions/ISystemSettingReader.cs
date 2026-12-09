using GestionTickets.Domain.Enums;

namespace GestionTickets.Application.Abstractions;

public interface ISystemSettingReader
{
    Task<string?> GetValueAsync(SettingKey key, CancellationToken cancellationToken = default);
}
