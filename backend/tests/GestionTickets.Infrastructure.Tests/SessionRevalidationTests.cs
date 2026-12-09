using System.Security.Claims;
using GestionTickets.Domain.Entities;
using GestionTickets.Domain.Enums;
using GestionTickets.Infrastructure.Persistence;
using GestionTickets.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;

namespace GestionTickets.Infrastructure.Tests;

public sealed class SessionRevalidationTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture = fixture;

    [Fact]
    public async Task Active_user_with_matching_membership_version_is_revalidated()
    {
        await using var db = _fixture.CreateContext();
        var user = await CreateUserAsync(db, UserStatus.ACTIVE, membershipVersion: 2, hasActiveMembership: true);
        var service = new SessionRevalidationService(db);

        Assert.True(await service.RevalidateAsync(
            CreatePrincipal(user.Id),
            CreateProperties(user.Id, 2)));
    }

    [Fact]
    public async Task Inactive_user_is_rejected()
    {
        await using var db = _fixture.CreateContext();
        var user = await CreateUserAsync(db, UserStatus.INACTIVE, membershipVersion: 1, hasActiveMembership: true);
        var service = new SessionRevalidationService(db);

        Assert.False(await service.RevalidateAsync(
            CreatePrincipal(user.Id),
            CreateProperties(user.Id, 1)));
    }

    [Fact]
    public async Task Stale_membership_version_is_rejected()
    {
        await using var db = _fixture.CreateContext();
        var user = await CreateUserAsync(db, UserStatus.ACTIVE, membershipVersion: 3, hasActiveMembership: true);
        var service = new SessionRevalidationService(db);

        Assert.False(await service.RevalidateAsync(
            CreatePrincipal(user.Id),
            CreateProperties(user.Id, 2)));
    }

    [Fact]
    public async Task User_without_active_membership_is_rejected()
    {
        await using var db = _fixture.CreateContext();
        var user = await CreateUserAsync(db, UserStatus.ACTIVE, membershipVersion: 1, hasActiveMembership: false);
        var service = new SessionRevalidationService(db);

        Assert.False(await service.RevalidateAsync(
            CreatePrincipal(user.Id),
            CreateProperties(user.Id, 1)));
    }

    private static async Task<User> CreateUserAsync(
        GestionTicketsDbContext db,
        UserStatus status,
        int membershipVersion,
        bool hasActiveMembership)
    {
        var now = DateTimeOffset.UtcNow;
        var suffix = Guid.NewGuid().ToString("N");
        var user = new User
        {
            Id = Guid.NewGuid(),
            Legajo = $"L-{suffix}",
            Username = $"u-{suffix}",
            Email = $"{suffix}@example.com",
            FirstName = "Session",
            LastName = "Test",
            Status = status,
            MembershipVersion = membershipVersion,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        if (hasActiveMembership)
        {
            var roleQuery = db.Roles
                .Where(role => role.Code == RoleCode.AGENT)
                .Select(role => role.Id);
            var roleId = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
                .SingleAsync(roleQuery);

            db.UserAreaMemberships.Add(new UserAreaMembership
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                AreaId = SeedData.AreaId,
                RoleId = roleId,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
        }

        return user;
    }

    private static ClaimsPrincipal CreatePrincipal(Guid userId)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(SessionTicketKeys.MembershipVersion, "1")
        ], "Test");
        return new ClaimsPrincipal(identity);
    }

    private static AuthenticationProperties CreateProperties(Guid userId, int membershipVersion)
    {
        var properties = new AuthenticationProperties();
        properties.Items[SessionTicketKeys.UserId] = userId.ToString();
        properties.Items[SessionTicketKeys.MembershipVersion] = membershipVersion.ToString();
        return properties;
    }
}
