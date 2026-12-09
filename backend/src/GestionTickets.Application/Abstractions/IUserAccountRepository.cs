using GestionTickets.Application.Features.Auth;
using GestionTickets.Domain.Enums;

namespace GestionTickets.Application.Abstractions;

public sealed record UserAccount(
    Guid Id,
    string Username,
    string Email,
    UserStatus Status,
    string? PasswordHash,
    bool PasswordMustChange,
    DateTimeOffset? ProvisionalPasswordExpiresAt,
    int MembershipVersion,
    int Version,
    IReadOnlyList<MembershipInfo> Memberships,
    IReadOnlyList<string> Permissions);

public interface IUserAccountRepository
{
    Task<UserAccount?> FindByIdentifierAsync(string identifier, CancellationToken cancellationToken = default);

    Task RecordSuccessfulLoginAsync(Guid userId, DateTimeOffset occurredAt, CancellationToken cancellationToken = default);

    Task UpdatePasswordHashAsync(
        Guid userId,
        string currentHash,
        string newHash,
        CancellationToken cancellationToken = default);

    Task<UserIdentity?> GetIdentityAsync(Guid userId, CancellationToken cancellationToken = default);
}
