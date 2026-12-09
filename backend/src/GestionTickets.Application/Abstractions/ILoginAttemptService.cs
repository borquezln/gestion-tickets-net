using GestionTickets.Domain.Enums;

namespace GestionTickets.Application.Abstractions;

public sealed record AttemptResult(bool Blocked, TimeSpan RetryAfter);

public interface ILoginAttemptService
{
    Task<AttemptResult> CheckAsync(
        LoginAttemptScope scope,
        string key,
        CancellationToken cancellationToken = default);

    Task<AttemptResult> RecordAsync(
        LoginAttemptScope scope,
        string key,
        CancellationToken cancellationToken = default);

    Task ResetAsync(
        LoginAttemptScope scope,
        string key,
        CancellationToken cancellationToken = default);
}
