namespace GestionTickets.Application.Features.Auth;

public enum LoginStatus
{
    Success,
    InvalidCredentials,
    RateLimited
}

public sealed record LoginResult(
    LoginStatus Status,
    UserIdentity? User = null,
    TimeSpan? RetryAfter = null);
