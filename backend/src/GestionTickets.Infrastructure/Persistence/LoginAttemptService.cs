using GestionTickets.Application.Abstractions;
using GestionTickets.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionTickets.Infrastructure.Persistence;

internal sealed class LoginAttemptService(GestionTicketsDbContext db) : ILoginAttemptService
{
    private const int WindowMinutes = 15;
    private const int IdentifierLimit = 3;
    private const int IpLimit = 5;

    public async Task<AttemptResult> CheckAsync(
        LoginAttemptScope scope,
        string key,
        CancellationToken cancellationToken = default)
    {
        var rows = await db.Database.SqlQueryRaw<AttemptRow>(
            """
            SELECT count AS "Count",
                   GREATEST(1, EXTRACT(EPOCH FROM (window_start + interval '15 minutes' - now()))::int) AS "RetryAfter"
            FROM login_attempts
            WHERE scope = {0} AND key = {1}
              AND window_start >= now() - interval '15 minutes'
            """,
            scope.ToString(),
            key)
            .ToListAsync(cancellationToken);

        var row = rows.SingleOrDefault();
        if (row is null)
        {
            return new AttemptResult(false, TimeSpan.Zero);
        }

        var limit = scope == LoginAttemptScope.IDENTIFIER ? IdentifierLimit : IpLimit;
        return new AttemptResult(row.Count >= limit, TimeSpan.FromSeconds(row.RetryAfter));
    }

    public async Task<AttemptResult> RecordAsync(
        LoginAttemptScope scope,
        string key,
        CancellationToken cancellationToken = default)
    {
        var limit = scope == LoginAttemptScope.IDENTIFIER ? IdentifierLimit : IpLimit;

        // El incremento y la comprobación del límite deben ser atómicos. Si el
        // contador ya alcanzó el límite, el upsert no modifica la fila y la
        // lectura posterior devuelve el bloqueo sin incrementar el contador.
        var recordedRows = await db.Database.SqlQueryRaw<AttemptRow>(
            """
            WITH recorded AS (
                INSERT INTO login_attempts (scope, key, window_start, count)
                VALUES ({0}, {1}, now(), 1)
                ON CONFLICT (scope, key) DO UPDATE
                SET count = CASE
                        WHEN login_attempts.window_start < now() - interval '15 minutes' THEN 1
                        ELSE login_attempts.count + 1
                    END,
                    window_start = CASE
                        WHEN login_attempts.window_start < now() - interval '15 minutes' THEN now()
                        ELSE login_attempts.window_start
                    END
                WHERE login_attempts.window_start < now() - interval '15 minutes'
                   OR login_attempts.count < {2}
                RETURNING count, window_start
            )
            SELECT count AS "Count",
                   GREATEST(1, EXTRACT(EPOCH FROM (window_start + interval '15 minutes' - now()))::int) AS "RetryAfter"
            FROM recorded
            """,
            scope.ToString(),
            key,
            limit)
            .ToListAsync(cancellationToken);

        var recorded = recordedRows.SingleOrDefault();
        if (recorded is not null)
        {
            return new AttemptResult(false, TimeSpan.FromSeconds(recorded.RetryAfter));
        }

        var existingRows = await db.Database.SqlQueryRaw<AttemptRow>(
            """
            SELECT count AS "Count",
                   GREATEST(1, EXTRACT(EPOCH FROM (window_start + interval '15 minutes' - now()))::int) AS "RetryAfter"
            FROM login_attempts
            WHERE scope = {0} AND key = {1}
            """,
            scope.ToString(),
            key)
            .ToListAsync(cancellationToken);

        var existing = existingRows.SingleOrDefault();
        return existing is null
            ? new AttemptResult(false, TimeSpan.Zero)
            : new AttemptResult(true, TimeSpan.FromSeconds(existing.RetryAfter));
    }

    public async Task ResetAsync(
        LoginAttemptScope scope,
        string key,
        CancellationToken cancellationToken = default)
    {
        await db.Database.ExecuteSqlRawAsync(
            "DELETE FROM login_attempts WHERE scope = {0} AND key = {1}",
            [scope.ToString(), key],
            cancellationToken);
    }

    private sealed class AttemptRow
    {
        public int Count { get; set; }

        public int RetryAfter { get; set; }
    }
}
