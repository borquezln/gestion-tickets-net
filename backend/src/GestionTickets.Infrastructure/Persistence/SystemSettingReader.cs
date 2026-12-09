using GestionTickets.Application.Abstractions;
using GestionTickets.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionTickets.Infrastructure.Persistence;

internal sealed class SystemSettingReader(GestionTicketsDbContext db) : ISystemSettingReader
{
    public async Task<string?> GetValueAsync(SettingKey key, CancellationToken cancellationToken = default)
    {
        var setting = await db.SystemSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Key == key, cancellationToken);

        return setting?.Value;
    }
}
