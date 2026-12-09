using System.Text.Json;
using GestionTickets.Application.Abstractions;
using GestionTickets.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionTickets.Infrastructure.Persistence;

internal sealed class SystemSettingWriter(GestionTicketsDbContext db) : ISystemSettingWriter
{
    public async Task UpdateAsync(
        SettingKey key,
        string value,
        int expectedVersion,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var setting = await db.SystemSettings
            .SingleOrDefaultAsync(item => item.Key == key, cancellationToken);

        if (setting is null)
        {
            throw new InvalidOperationException($"Setting '{key}' does not exist.");
        }

        if (setting.Version != expectedVersion)
        {
            throw new SystemSettingVersionConflictException(key, expectedVersion, setting.Version);
        }

        var previousValue = setting.Value;
        var now = DateTimeOffset.UtcNow;

        setting.Value = value;
        setting.UpdatedAt = now;
        setting.UpdatedByUserId = actorUserId;
        setting.Version++;

        db.AuditEntries.Add(new Domain.Entities.AuditEntry
        {
            Id = Guid.NewGuid(),
            OccurredAt = now,
            ActorUserId = actorUserId,
            Action = AuditAction.SETTING_CHANGE,
            EntityType = nameof(Domain.Entities.SystemSetting),
            EntityId = null,
            Changes = JsonSerializer.Serialize(new { key = key.ToString(), previousValue, value })
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}
