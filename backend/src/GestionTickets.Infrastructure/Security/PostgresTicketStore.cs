using System.Security.Claims;
using System.Security.Cryptography;
using GestionTickets.Domain.Entities;
using GestionTickets.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTickets.Infrastructure.Security;

public sealed class PostgresTicketStore : ITicketStore
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IDataProtector _protector;

    public PostgresTicketStore(IServiceScopeFactory scopeFactory, IDataProtectionProvider dataProtectionProvider)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(dataProtectionProvider);

        _scopeFactory = scopeFactory;
        _protector = dataProtectionProvider.CreateProtector(SessionTicketKeys.ProtectorPurpose);
    }

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var sessionId = ticket.Properties.Items.TryGetValue(SessionTicketKeys.SessionId, out var supplied)
            && !string.IsNullOrEmpty(supplied)
                ? supplied
                : Guid.NewGuid().ToString("N");

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GestionTicketsDbContext>();
        db.UserSessions.Add(CreateSession(sessionId, ticket));
        await db.SaveChangesAsync();
        return sessionId;
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GestionTicketsDbContext>();
        var session = await db.UserSessions.SingleOrDefaultAsync(item => item.SessionId == key);

        // Una sesión inexistente, revocada o expirada no se recrea ni se
        // modifica. Esto evita que una renovación tardía resucite una sesión.
        if (session is null
            || session.IsRevoked
            || session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return;
        }

        UpdateSession(session, ticket);
        await db.SaveChangesAsync();
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GestionTicketsDbContext>();
        var session = await db.UserSessions.SingleOrDefaultAsync(item => item.SessionId == key);

        if (session is null || session.IsRevoked || session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return null;
        }

        try
        {
            var bytes = _protector.Unprotect(Convert.FromBase64String(session.Ticket));
            return TicketSerializer.Default.Deserialize(bytes);
        }
        catch (CryptographicException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    public async Task RemoveAsync(string key)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GestionTicketsDbContext>();
        var session = await db.UserSessions.SingleOrDefaultAsync(item => item.SessionId == key);

        if (session is null)
        {
            return;
        }

        session.IsRevoked = true;
        await db.SaveChangesAsync();
    }

    private UserSession CreateSession(string sessionId, AuthenticationTicket ticket)
    {
        var now = DateTimeOffset.UtcNow;
        var session = new UserSession
        {
            SessionId = sessionId,
            IsRevoked = false
        };
        UpdateSession(session, ticket, now);
        session.IssuedAt = ticket.Properties.IssuedUtc ?? now;
        session.LastActivityAt = now;
        return session;
    }

    private void UpdateSession(UserSession session, AuthenticationTicket ticket, DateTimeOffset? now = null)
    {
        var timestamp = now ?? DateTimeOffset.UtcNow;

        session.UserId = GetUserId(ticket);
        session.MembershipVersion = GetMembershipVersion(ticket);
        session.ExpiresAt = ticket.Properties.ExpiresUtc ?? timestamp.AddMinutes(60);
        session.LastActivityAt = timestamp;
        session.Ticket = Convert.ToBase64String(_protector.Protect(TicketSerializer.Default.Serialize(ticket)));
    }

    private static Guid GetUserId(AuthenticationTicket ticket)
    {
        if (ticket.Properties.Items.TryGetValue(SessionTicketKeys.UserId, out var item)
            && Guid.TryParse(item, out var id))
        {
            return id;
        }

        var claim = ticket.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (Guid.TryParse(claim, out id))
        {
            return id;
        }

        throw new InvalidOperationException("Authentication ticket does not contain a valid user identifier.");
    }

    private static int GetMembershipVersion(AuthenticationTicket ticket)
    {
        if (ticket.Properties.Items.TryGetValue(SessionTicketKeys.MembershipVersion, out var item)
            && int.TryParse(item, out var version))
        {
            return version;
        }

        var claim = ticket.Principal.FindFirst(SessionTicketKeys.MembershipVersion)?.Value;
        return int.TryParse(claim, out version) ? version : 1;
    }
}
