using System.Security.Claims;
using GestionTickets.Application.Abstractions;
using GestionTickets.Domain.Enums;
using GestionTickets.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

namespace GestionTickets.Infrastructure.Security;

internal sealed class SessionRevalidationService(GestionTicketsDbContext db) : ISessionRevalidationService
{
    public async Task<bool> RevalidateAsync(
        ClaimsPrincipal principal,
        AuthenticationProperties properties,
        CancellationToken cancellationToken = default)
    {
        var userId = GetUserId(principal, properties);
        if (userId is null)
        {
            return false;
        }

        var user = await db.Users
            .AsNoTracking()
            .Include(item => item.Memberships)
            .SingleOrDefaultAsync(item => item.Id == userId.Value, cancellationToken);

        if (user is null || user.Status != UserStatus.ACTIVE)
        {
            return false;
        }

        var sessionVersion = GetMembershipVersion(principal, properties);
        if (sessionVersion is null || sessionVersion.Value != user.MembershipVersion)
        {
            return false;
        }

        return user.Memberships.Any(membership => membership.IsActive);
    }

    private static Guid? GetUserId(ClaimsPrincipal principal, AuthenticationProperties properties)
    {
        if (properties.Items.TryGetValue(SessionTicketKeys.UserId, out var item)
            && Guid.TryParse(item, out var id))
        {
            return id;
        }

        var claim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out id) ? id : null;
    }

    private static int? GetMembershipVersion(ClaimsPrincipal principal, AuthenticationProperties properties)
    {
        if (properties.Items.TryGetValue(SessionTicketKeys.MembershipVersion, out var item)
            && int.TryParse(item, out var version))
        {
            return version;
        }

        var claim = principal.FindFirst(SessionTicketKeys.MembershipVersion)?.Value;
        return int.TryParse(claim, out version) ? version : null;
    }
}
