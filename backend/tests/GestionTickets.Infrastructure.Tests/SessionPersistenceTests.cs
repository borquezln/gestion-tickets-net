using System.Security.Claims;
using GestionTickets.Infrastructure.Persistence;
using GestionTickets.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTickets.Infrastructure.Tests;

public sealed class SessionPersistenceTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private const string ApplicationName = "GestionTickets.I41.Tests";
    private const string ProtectorPurpose = "GestionTickets.I41.Tests";

    private readonly PostgresFixture _fixture = fixture;

    [Fact]
    public async Task Migration_creates_session_and_data_protection_tables()
    {
        await using var db = _fixture.CreateContext();

        var tables = await db.Database
            .SqlQueryRaw<string>(
                "SELECT table_name::text AS \"Value\" FROM information_schema.tables "
                + "WHERE table_schema = 'public' AND table_type = 'BASE TABLE'")
            .ToListAsync();

        Assert.Contains("user_sessions", tables);
        Assert.Contains("DataProtectionKeys", tables);
    }

    [Fact]
    public async Task Ticket_store_stores_renews_retrieves_and_revokes_sessions()
    {
        using var provider = BuildServiceProvider();
        using var scope = provider.CreateScope();
        var scopedProvider = scope.ServiceProvider;

        var store = scopedProvider.GetRequiredService<ITicketStore>();
        var ticket = CreateTicket(membershipVersion: 2);

        var sessionId = await store.StoreAsync(ticket);

        var retrieved = await store.RetrieveAsync(sessionId);
        Assert.NotNull(retrieved);
        Assert.Equal("TestScheme", retrieved.AuthenticationScheme);
        Assert.Equal(2, GetMembershipVersion(retrieved));

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync(item => item.SessionId == sessionId);
            Assert.Equal(SeedData.SuperuserId, session.UserId);
            Assert.Equal(2, session.MembershipVersion);
            Assert.False(session.IsRevoked);
            Assert.NotNull(session.Ticket);
            Assert.NotEqual(string.Empty, session.Ticket);
            Assert.DoesNotContain(SeedData.SuperuserId.ToString(), session.Ticket);
        }

        var renewed = CreateTicket(membershipVersion: 3);
        var renewedExpiry = DateTimeOffset.UtcNow.AddHours(2);
        renewed.Properties.ExpiresUtc = renewedExpiry;
        await store.RenewAsync(sessionId, renewed);

        var afterRenew = await store.RetrieveAsync(sessionId);
        Assert.NotNull(afterRenew);
        Assert.Equal(3, GetMembershipVersion(afterRenew));

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync(item => item.SessionId == sessionId);
            Assert.InRange(session.ExpiresAt, renewedExpiry.AddSeconds(-1), renewedExpiry.AddSeconds(1));
            Assert.True(session.LastActivityAt >= session.IssuedAt);
        }

        await store.RemoveAsync(sessionId);

        Assert.Null(await store.RetrieveAsync(sessionId));

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync(item => item.SessionId == sessionId);
            Assert.True(session.IsRevoked);
        }
    }

    [Fact]
    public async Task Renewal_does_not_revive_a_revoked_session()
    {
        using var provider = BuildServiceProvider();
        using var scope = provider.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<ITicketStore>();

        var sessionId = await store.StoreAsync(CreateTicket(membershipVersion: 1));
        await store.RemoveAsync(sessionId);

        string ticketBefore;
        DateTimeOffset lastActivityBefore;
        DateTimeOffset expiresBefore;

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync(item => item.SessionId == sessionId);
            ticketBefore = session.Ticket;
            lastActivityBefore = session.LastActivityAt;
            expiresBefore = session.ExpiresAt;
        }

        await store.RenewAsync(sessionId, CreateTicket(membershipVersion: 9));

        Assert.Null(await store.RetrieveAsync(sessionId));

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync(item => item.SessionId == sessionId);
            Assert.True(session.IsRevoked);
            Assert.Equal(1, session.MembershipVersion);
            Assert.Equal(ticketBefore, session.Ticket);
            Assert.Equal(lastActivityBefore, session.LastActivityAt);
            Assert.Equal(expiresBefore, session.ExpiresAt);
        }
    }

    [Fact]
    public async Task Renewal_does_not_create_a_missing_session()
    {
        using var provider = BuildServiceProvider();
        using var scope = provider.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<ITicketStore>();
        var missingSessionId = Guid.NewGuid().ToString("N");

        await store.RenewAsync(missingSessionId, CreateTicket(membershipVersion: 5));

        Assert.Null(await store.RetrieveAsync(missingSessionId));

        await using var db = _fixture.CreateContext();
        Assert.False(await db.UserSessions.AnyAsync(item => item.SessionId == missingSessionId));
    }

    [Fact]
    public async Task Renewal_does_not_update_an_expired_session()
    {
        using var provider = BuildServiceProvider();
        using var scope = provider.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<ITicketStore>();

        var sessionId = await store.StoreAsync(CreateTicket(membershipVersion: 1));

        DateTimeOffset lastActivityBefore;
        DateTimeOffset expiresBefore;
        string ticketBefore;

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync(item => item.SessionId == sessionId);
            session.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
            await db.Entry(session).ReloadAsync();

            lastActivityBefore = session.LastActivityAt;
            expiresBefore = session.ExpiresAt;
            ticketBefore = session.Ticket;
        }

        await store.RenewAsync(sessionId, CreateTicket(membershipVersion: 9));

        Assert.Null(await store.RetrieveAsync(sessionId));

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync(item => item.SessionId == sessionId);
            Assert.Equal(lastActivityBefore, session.LastActivityAt);
            Assert.Equal(expiresBefore, session.ExpiresAt);
            Assert.Equal(ticketBefore, session.Ticket);
            Assert.Equal(1, session.MembershipVersion);
        }
    }

    [Fact]
    public async Task Data_protection_keys_persist_across_providers()
    {
        string protectedValue;

        using (var provider = BuildServiceProvider())
        using (var scope = provider.CreateScope())
        {
            var protector = scope.ServiceProvider
                .GetRequiredService<IDataProtectionProvider>()
                .CreateProtector(ProtectorPurpose);
            protectedValue = protector.Protect("secret");
        }

        await using (var db = _fixture.CreateContext())
        {
            Assert.True(await db.DataProtectionKeys.AnyAsync());
        }

        using (var provider = BuildServiceProvider())
        using (var scope = provider.CreateScope())
        {
            var protector = scope.ServiceProvider
                .GetRequiredService<IDataProtectionProvider>()
                .CreateProtector(ProtectorPurpose);
            Assert.Equal("secret", protector.Unprotect(protectedValue));
        }
    }

    [Fact]
    public async Task Ticket_store_retrieves_session_created_by_another_provider()
    {
        string sessionId;

        using (var provider = BuildServiceProvider())
        using (var scope = provider.CreateScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<ITicketStore>();
            sessionId = await store.StoreAsync(CreateTicket(membershipVersion: 4));
        }

        using (var provider = BuildServiceProvider())
        using (var scope = provider.CreateScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<ITicketStore>();
            var retrieved = await store.RetrieveAsync(sessionId);

            Assert.NotNull(retrieved);
            Assert.Equal(4, GetMembershipVersion(retrieved));
        }
    }

    private ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddDbContext<GestionTicketsDbContext>(options =>
            options.UseNpgsql(_fixture.ConnectionString));
        services.AddDataProtection()
            .PersistKeysToDbContext<GestionTicketsDbContext>()
            .SetApplicationName(ApplicationName);
        services.AddSingleton<ITicketStore, PostgresTicketStore>();
        return services.BuildServiceProvider();
    }

    private static AuthenticationTicket CreateTicket(int membershipVersion)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, SeedData.SuperuserId.ToString()),
            new Claim(SessionTicketKeys.MembershipVersion, membershipVersion.ToString())
        ], "Test");
        var principal = new ClaimsPrincipal(identity);
        var issuedAt = DateTimeOffset.UtcNow;
        var properties = new AuthenticationProperties
        {
            IssuedUtc = issuedAt,
            ExpiresUtc = issuedAt.AddMinutes(60)
        };

        return new AuthenticationTicket(principal, properties, "TestScheme");
    }

    private static int GetMembershipVersion(AuthenticationTicket ticket)
    {
        Assert.True(int.TryParse(
            ticket.Principal.FindFirst(SessionTicketKeys.MembershipVersion)?.Value,
            out var version));
        return version;
    }

}
