using GestionTickets.Application.Abstractions;
using GestionTickets.Application.Features.Auth;
using GestionTickets.Domain.Entities;
using GestionTickets.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace GestionTickets.Infrastructure.Persistence;

internal sealed class UserAccountRepository(GestionTicketsDbContext db) : IUserAccountRepository
{
    public async Task<UserAccount?> FindByIdentifierAsync(
        string identifier,
        CancellationToken cancellationToken = default)
    {
        var normalized = identifier.Trim().ToLowerInvariant();

        var user = await QueryUsers()
            .SingleOrDefaultAsync(
                item => item.Username.ToLower() == normalized || item.Email.ToLower() == normalized,
                cancellationToken);

        if (user is null)
        {
            return null;
        }

        return new UserAccount(
            user.Id,
            user.Username,
            user.Email,
            user.Status,
            user.PasswordHash,
            user.PasswordMustChange,
            user.ProvisionalPasswordExpiresAt,
            user.MembershipVersion,
            user.Version,
            user.Memberships.Select(ToMembershipInfo).ToArray(),
            await GetPermissionsAsync(user.Id, cancellationToken));
    }

    public async Task RecordSuccessfulLoginAsync(
        Guid userId,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default)
    {
        await db.Users
            .Where(item => item.Id == userId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.LastLoginAt, occurredAt)
                    .SetProperty(item => item.Version, item => item.Version + 1),
                cancellationToken);
    }

    public async Task UpdatePasswordHashAsync(
        Guid userId,
        string currentHash,
        string newHash,
        CancellationToken cancellationToken = default)
    {
        await db.Users
            .Where(item => item.Id == userId && item.PasswordHash == currentHash)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.PasswordHash, newHash),
                cancellationToken);
    }

    public async Task<UserIdentity?> GetIdentityAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await QueryUsers().SingleOrDefaultAsync(item => item.Id == userId, cancellationToken);

        if (user is null)
        {
            return null;
        }

        return new UserIdentity(
            user.Id,
            user.Legajo,
            user.Username,
            user.Email,
            user.FirstName,
            user.LastName,
            user.LastLoginAt,
            user.PasswordMustChange,
            user.MembershipVersion,
            user.Memberships.Select(ToMembershipInfo).ToArray(),
            await GetPermissionsAsync(user.Id, cancellationToken));
    }

    private IQueryable<User> QueryUsers() => db.Users
        .AsNoTracking()
        .Include(item => item.Memberships)
            .ThenInclude(membership => membership.Area)
        .Include(item => item.Memberships)
            .ThenInclude(membership => membership.Role);

    private async Task<IReadOnlyList<string>> GetPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await db.UserAreaMemberships
            .AsNoTracking()
            .Where(membership => membership.UserId == userId && membership.IsActive)
            .SelectMany(membership => membership.Role.RolePermissions)
            .Select(rolePermission => rolePermission.Permission.Code)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    private static MembershipInfo ToMembershipInfo(UserAreaMembership membership) =>
        new(
            membership.AreaId,
            membership.Area.Code,
            membership.RoleId,
            membership.Role.Code.ToString(),
            membership.IsActive);
}
