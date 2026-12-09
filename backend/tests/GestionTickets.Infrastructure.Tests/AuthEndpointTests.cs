using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GestionTickets.Api.Configuration;
using GestionTickets.Api.Contracts;
using GestionTickets.Api.Endpoints;
using GestionTickets.Api.Middleware;
using GestionTickets.Application.Features.Passwords;
using GestionTickets.Domain.Entities;
using GestionTickets.Domain.Enums;
using GestionTickets.Infrastructure.DependencyInjection;
using GestionTickets.Infrastructure.Persistence;
using GestionTickets.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace GestionTickets.Infrastructure.Tests;

public sealed class AuthEndpointTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private const string ValidOrigin = "https://localhost:5173";
    private const string Password = "UnaContraseñaLarga123!";

    private readonly PostgresFixture _fixture = fixture;

    [Fact]
    public async Task Login_succeeds_with_valid_origin_and_valid_csrf_token()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var response = await PostLoginAsync(client, "superuser", Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var setCookie = response.Headers.GetValues("Set-Cookie").Single();
        Assert.StartsWith(AuthenticationConfiguration.CookieName + "=", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", setCookie, StringComparison.OrdinalIgnoreCase);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertAuthContract(body, SeedData.SuperuserId);

        await using var db = _fixture.CreateContext();
        var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
        Assert.NotNull(user.LastLoginAt);
        Assert.True(await db.SecurityEvents.AnyAsync(item =>
            item.EventType == SecurityEventType.LOGIN_SUCCESS && item.Success));
    }

    [Fact]
    public async Task Concurrent_successful_logins_preserve_version_sessions_and_events()
    {
        const int loginCount = 6;

        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);

        var server = host.GetTestServer();
        var clients = Enumerable.Range(0, loginCount)
            .Select(_ => server.CreateClient())
            .ToArray();

        try
        {
            var tokens = new List<string>(loginCount);
            foreach (var client in clients)
            {
                tokens.Add(await GetCsrfTokenAsync(client));
            }

            int versionBefore;
            int sessionsBefore;
            int successEventsBefore;

            await using (var db = _fixture.CreateContext())
            {
                versionBefore = (await db.Users.SingleAsync(
                    item => item.Id == SeedData.SuperuserId)).Version;
                sessionsBefore = await db.UserSessions.CountAsync(
                    item => item.UserId == SeedData.SuperuserId);
                successEventsBefore = await db.SecurityEvents.CountAsync(
                    item => item.EventType == SecurityEventType.LOGIN_SUCCESS && item.Success);
            }

            var startedAt = DateTimeOffset.UtcNow;
            var responses = await Task.WhenAll(
                clients.Select((client, index) =>
                    SendLoginAsync(client, "superuser", Password, tokens[index])));

            Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));

            await using (var db = _fixture.CreateContext())
            {
                var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
                Assert.Equal(versionBefore + loginCount, user.Version);
                Assert.NotNull(user.LastLoginAt);
                Assert.True(user.LastLoginAt is not null
                    && user.LastLoginAt >= startedAt.AddSeconds(-1));

                Assert.Equal(
                    sessionsBefore + loginCount,
                    await db.UserSessions.CountAsync(item => item.UserId == SeedData.SuperuserId));
                Assert.Equal(
                    successEventsBefore + loginCount,
                    await db.SecurityEvents.CountAsync(item =>
                        item.EventType == SecurityEventType.LOGIN_SUCCESS && item.Success));
            }
        }
        finally
        {
            foreach (var client in clients)
            {
                client.Dispose();
            }
        }
    }

    [Fact]
    public async Task Login_with_success_rehash_needed_persists_upgraded_hash()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);

        var oldHasher = new PasswordHasher<User>(Options.Create(new PasswordHasherOptions
        {
            CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
            IterationCount = 1_000
        }));

        string oldHash;
        DateTimeOffset? passwordSetAtBefore;

        await using (var db = _fixture.CreateContext())
        {
            var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
            user.PasswordHash = oldHasher.HashPassword(user, Password);
            user.PasswordSetAt = DateTimeOffset.UtcNow.AddDays(-1);
            await db.SaveChangesAsync();
            await db.Entry(user).ReloadAsync();

            oldHash = user.PasswordHash
                ?? throw new InvalidOperationException("La contraseña de prueba no tiene hash.");
            passwordSetAtBefore = user.PasswordSetAt;
        }

        using var client = host.GetTestServer().CreateClient();
        var response = await PostLoginAsync(client, "superuser", Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using (var db = _fixture.CreateContext())
        {
            var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
            Assert.NotEqual(oldHash, user.PasswordHash);
            Assert.Equal(passwordSetAtBefore, user.PasswordSetAt);

            using var scope = host.Services.CreateScope();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
            Assert.Equal(
                PasswordVerificationResult.Success,
                hasher.Verify(user, Password));

            Assert.True(await db.SecurityEvents.AnyAsync(item =>
                item.EventType == SecurityEventType.LOGIN_SUCCESS && item.Success));
            Assert.False(await db.SecurityEvents.AnyAsync(item =>
                item.EventType == SecurityEventType.LOGIN_FAILURE));
        }
    }

    [Fact]
    public async Task Login_with_valid_origin_and_missing_csrf_token_is_rejected()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new { identifier = "superuser", password = Password })
        };
        request.Headers.Add("Origin", ValidOrigin);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "CSRF_VALIDATION_FAILED");
    }

    [Fact]
    public async Task Login_requires_csrf_token_when_origin_is_absent()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identifier = "superuser", password = Password });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "CSRF_VALIDATION_FAILED");
    }

    [Fact]
    public async Task Login_with_invalid_credentials_returns_generic_401_and_records_event()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var response = await PostLoginAsync(client, "superuser", "Incorrecta123!");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "AUTH_INVALID_CREDENTIALS");

        await using var db = _fixture.CreateContext();
        Assert.True(await db.SecurityEvents.AnyAsync(item =>
            item.EventType == SecurityEventType.LOGIN_FAILURE && !item.Success));
    }

    [Fact]
    public async Task Successful_login_does_not_increment_or_leave_attempt_counters()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var response = await PostLoginAsync(client, "superuser", Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using var db = _fixture.CreateContext();
        Assert.Empty(await db.LoginAttempts.ToListAsync());
    }

    [Fact]
    public async Task Successful_login_resets_identifier_and_ip_counters()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var failed = await PostLoginAsync(client, "superuser", "Incorrecta123!");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var success = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, success.StatusCode);

        await using (var db = _fixture.CreateContext())
        {
            Assert.Empty(await db.LoginAttempts.ToListAsync());
        }

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var failed = await PostLoginAsync(client, "superuser", "Incorrecta123!");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var secondSuccess = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, secondSuccess.StatusCode);
    }

    [Fact]
    public async Task Successful_login_resets_ip_counter_for_other_identifiers()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        for (var attempt = 0; attempt < 4; attempt++)
        {
            var failed = await PostLoginAsync(
                client,
                $"unknown-{Guid.NewGuid():N}",
                "Incorrecta123!");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var success = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, success.StatusCode);

        for (var attempt = 0; attempt < 4; attempt++)
        {
            var failed = await PostLoginAsync(
                client,
                $"unknown-{Guid.NewGuid():N}",
                "Incorrecta123!");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }
    }

    [Fact]
    public async Task Login_is_locked_after_three_failures_per_identifier()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var failed = await PostLoginAsync(client, "superuser", "Incorrecta123!");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        await using (var db = _fixture.CreateContext())
        {
            var identifier = await db.LoginAttempts.SingleAsync(item =>
                item.Scope == LoginAttemptScope.IDENTIFIER && item.Key == "superuser");
            var ip = await db.LoginAttempts.SingleAsync(item =>
                item.Scope == LoginAttemptScope.IP);
            Assert.Equal(3, identifier.Count);
            Assert.Equal(3, ip.Count);
        }

        var blocked = await PostLoginAsync(client, "superuser", Password);

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.True(blocked.Headers.RetryAfter is not null);
        var blockedBody = await blocked.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(blockedBody, blocked.StatusCode, "AUTH_RATE_LIMITED");

        await using (var db = _fixture.CreateContext())
        {
            var identifier = await db.LoginAttempts.SingleAsync(item =>
                item.Scope == LoginAttemptScope.IDENTIFIER && item.Key == "superuser");
            var ip = await db.LoginAttempts.SingleAsync(item =>
                item.Scope == LoginAttemptScope.IP);
            Assert.Equal(3, identifier.Count);
            Assert.Equal(3, ip.Count);

            Assert.True(await db.SecurityEvents.AnyAsync(item =>
                item.EventType == SecurityEventType.ACCOUNT_LOCKED && !item.Success));
        }
    }

    [Fact]
    public async Task Login_is_rate_limited_after_five_failures_per_ip()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var failed = await PostLoginAsync(
                client,
                $"unknown-{Guid.NewGuid():N}",
                "Incorrecta123!");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var blocked = await PostLoginAsync(
            client,
            $"unknown-{Guid.NewGuid():N}",
            "Incorrecta123!");

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        var body = await blocked.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, blocked.StatusCode, "AUTH_RATE_LIMITED");

        await using var db = _fixture.CreateContext();
        Assert.True(await db.SecurityEvents.AnyAsync(item =>
            item.EventType == SecurityEventType.RATE_LIMITED && !item.Success));
    }

    [Fact]
    public async Task Concurrent_failed_logins_cannot_exceed_identifier_limit()
    {
        const int loginCount = 6;

        using var host = BuildHost(services =>
        {
            services.RemoveAll<IPasswordHashService>();
            services.AddSingleton<IPasswordHashService>(
                new BarrierPasswordHashService(new PasswordHashService(), loginCount));
        });
        await host.StartAsync();
        await ResetAsync(host);

        var server = host.GetTestServer();
        var clients = Enumerable.Range(0, loginCount)
            .Select(_ => server.CreateClient())
            .ToArray();

        try
        {
            var tokens = new List<string>(loginCount);
            foreach (var client in clients)
            {
                tokens.Add(await GetCsrfTokenAsync(client));
            }

            var responses = await Task.WhenAll(
                clients.Select((client, index) =>
                    SendLoginAsync(client, "superuser", "Incorrecta123!", tokens[index])));

            Assert.Equal(
                3,
                responses.Count(response => response.StatusCode == HttpStatusCode.Unauthorized));
            Assert.Equal(
                loginCount - 3,
                responses.Count(response => response.StatusCode == HttpStatusCode.TooManyRequests));
            Assert.All(
                responses.Where(response => response.StatusCode == HttpStatusCode.TooManyRequests),
                response => Assert.NotNull(response.Headers.RetryAfter));

            await using var db = _fixture.CreateContext();
            var identifier = await db.LoginAttempts.SingleAsync(item =>
                item.Scope == LoginAttemptScope.IDENTIFIER && item.Key == "superuser");
            var ip = await db.LoginAttempts.SingleAsync(item =>
                item.Scope == LoginAttemptScope.IP);
            Assert.Equal(3, identifier.Count);
            Assert.Equal(5, ip.Count);
        }
        finally
        {
            foreach (var client in clients)
            {
                client.Dispose();
            }
        }
    }

    [Fact]
    public async Task Concurrent_failed_logins_cannot_exceed_ip_limit()
    {
        const int loginCount = 7;

        using var host = BuildHost(services =>
        {
            services.RemoveAll<IPasswordHashService>();
            services.AddSingleton<IPasswordHashService>(
                new BarrierPasswordHashService(new PasswordHashService(), loginCount));
        });
        await host.StartAsync();
        await ResetAsync(host);

        var server = host.GetTestServer();
        var clients = Enumerable.Range(0, loginCount)
            .Select(_ => server.CreateClient())
            .ToArray();

        try
        {
            var tokens = new List<string>(loginCount);
            foreach (var client in clients)
            {
                tokens.Add(await GetCsrfTokenAsync(client));
            }

            var responses = await Task.WhenAll(
                clients.Select((client, index) =>
                    SendLoginAsync(
                        client,
                        $"unknown-{index}-{Guid.NewGuid():N}",
                        "Incorrecta123!",
                        tokens[index])));

            Assert.Equal(
                5,
                responses.Count(response => response.StatusCode == HttpStatusCode.Unauthorized));
            Assert.Equal(
                loginCount - 5,
                responses.Count(response => response.StatusCode == HttpStatusCode.TooManyRequests));
            Assert.All(
                responses.Where(response => response.StatusCode == HttpStatusCode.TooManyRequests),
                response => Assert.NotNull(response.Headers.RetryAfter));

            await using var db = _fixture.CreateContext();
            var ip = await db.LoginAttempts.SingleAsync(item =>
                item.Scope == LoginAttemptScope.IP);
            Assert.Equal(5, ip.Count);
            Assert.Equal(
                5,
                await db.LoginAttempts.CountAsync(item =>
                    item.Scope == LoginAttemptScope.IDENTIFIER));
        }
        finally
        {
            foreach (var client in clients)
            {
                client.Dispose();
            }
        }
    }

    [Fact]
    public async Task Session_and_logout_use_the_authenticated_cookie()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var unauthenticated = await client.GetAsync("/api/v1/auth/session");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);
        var unauthenticatedBody = await unauthenticated.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(
            unauthenticatedBody,
            unauthenticated.StatusCode,
            "AUTH_SESSION_EXPIRED");

        var login = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        using var authorized = host.GetTestServer().CreateClient();
        authorized.DefaultRequestHeaders.Add("Cookie", cookie);

        var session = await authorized.GetAsync("/api/v1/auth/session");
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        var sessionBody = await session.Content.ReadFromJsonAsync<JsonElement>();
        AssertAuthContract(sessionBody, SeedData.SuperuserId);

        var logout = await PostWithCsrfAsync(authorized, "/api/v1/auth/logout");
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var afterLogout = await authorized.GetAsync("/api/v1/auth/session");
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
        var afterLogoutBody = await afterLogout.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(
            afterLogoutBody,
            afterLogout.StatusCode,
            "AUTH_SESSION_EXPIRED");

        await using var db = _fixture.CreateContext();
        Assert.True(await db.SecurityEvents.AnyAsync(item =>
            item.EventType == SecurityEventType.LOGOUT && item.Success));
        Assert.True(await db.SecurityEvents.AnyAsync(item =>
            item.EventType == SecurityEventType.SESSION_INVALIDATED && item.Success));
    }

    [Fact]
    public async Task Login_success_is_not_recorded_when_session_creation_fails()
    {
        using var host = BuildHost(services =>
        {
            services.RemoveAll<ITicketStore>();
            services.AddSingleton<ITicketStore, StoreFailingTicketStore>();
        });
        await host.StartAsync();
        await ResetAsync(host);

        int versionBefore;
        DateTimeOffset? lastLoginBefore;
        int sessionsBefore;

        await using (var db = _fixture.CreateContext())
        {
            var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
            versionBefore = user.Version;
            lastLoginBefore = user.LastLoginAt;
            sessionsBefore = await db.UserSessions.CountAsync(
                item => item.UserId == SeedData.SuperuserId);
        }

        using var client = host.GetTestServer().CreateClient();
        var response = await PostLoginAsync(client, "superuser", Password);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "INTERNAL_SERVER_ERROR");

        await using (var db = _fixture.CreateContext())
        {
            var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
            Assert.Equal(versionBefore, user.Version);
            Assert.Equal(lastLoginBefore, user.LastLoginAt);
            Assert.Equal(
                sessionsBefore,
                await db.UserSessions.CountAsync(item => item.UserId == SeedData.SuperuserId));
            Assert.False(await db.SecurityEvents.AnyAsync(item =>
                item.EventType == SecurityEventType.LOGIN_SUCCESS));
        }
    }

    [Fact]
    public async Task Logout_success_is_not_recorded_when_session_revocation_fails()
    {
        using var host = BuildHost(services =>
        {
            services.RemoveAll<ITicketStore>();
            services.AddSingleton<ITicketStore>(serviceProvider =>
                new RemoveFailingTicketStore(
                    ActivatorUtilities.CreateInstance<PostgresTicketStore>(serviceProvider)));
        });
        await host.StartAsync();
        await ResetAsync(host);

        var server = host.GetTestServer();
        using var client = server.CreateClient();
        var login = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        using var authorized = server.CreateClient();
        authorized.DefaultRequestHeaders.Add("Cookie", cookie);

        string sessionId;
        await using (var db = _fixture.CreateContext())
        {
            sessionId = (await db.UserSessions
                .Where(item => item.UserId == SeedData.SuperuserId)
                .OrderByDescending(item => item.LastActivityAt)
                .FirstAsync()).SessionId;
        }

        var logout = await PostWithCsrfAsync(authorized, "/api/v1/auth/logout");

        Assert.Equal(HttpStatusCode.InternalServerError, logout.StatusCode);

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync(item => item.SessionId == sessionId);
            Assert.False(session.IsRevoked);
            Assert.False(await db.SecurityEvents.AnyAsync(item =>
                item.EventType == SecurityEventType.LOGOUT));
            Assert.False(await db.SecurityEvents.AnyAsync(item =>
                item.EventType == SecurityEventType.SESSION_INVALIDATED && item.Success));
        }
    }

    [Fact]
    public async Task Authenticated_read_updates_last_activity_and_expires_at()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var login = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        string sessionId;
        DateTimeOffset lastActivityBefore;
        DateTimeOffset expiresBefore;

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions
                .Where(item => item.UserId == SeedData.SuperuserId)
                .OrderByDescending(item => item.LastActivityAt)
                .FirstAsync();
            sessionId = session.SessionId;
            lastActivityBefore = session.LastActivityAt;
            expiresBefore = session.ExpiresAt;
        }

        await Task.Delay(1100);

        using var authorized = host.GetTestServer().CreateClient();
        authorized.DefaultRequestHeaders.Add("Cookie", cookie);

        var response = await authorized.GetAsync("/api/v1/auth/session");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("Set-Cookie"));

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync(item => item.SessionId == sessionId);
            Assert.True(
                session.LastActivityAt > lastActivityBefore,
                $"last_activity_at: {lastActivityBefore:O} -> {session.LastActivityAt:O}");
            Assert.True(
                session.ExpiresAt > expiresBefore,
                $"expires_at: {expiresBefore:O} -> {session.ExpiresAt:O}");
            Assert.InRange(
                (session.ExpiresAt - session.LastActivityAt).TotalMinutes,
                59.9,
                60.1);
        }
    }

    [Fact]
    public async Task Authenticated_unsafe_request_with_valid_origin_and_missing_csrf_token_is_rejected()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        var server = host.GetTestServer();

        using var client = server.CreateClient();
        var login = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        using var authenticated = server.CreateClient();
        authenticated.DefaultRequestHeaders.Add("Cookie", cookie);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        request.Headers.Add("Origin", ValidOrigin);

        var response = await authenticated.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "CSRF_VALIDATION_FAILED");
    }

    [Fact]
    public async Task Csrf_endpoint_issues_pre_session_token_and_validates_it_on_login()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var csrf = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, csrf.StatusCode);
        var payload = await csrf.Content.ReadFromJsonAsync<JsonElement>();
        var token = payload.GetProperty("token").GetString();
        Assert.False(string.IsNullOrEmpty(token));

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new { identifier = "superuser", password = Password })
        };
        request.Headers.Add("X-CSRF-TOKEN", token);

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Authenticated_unsafe_request_without_origin_is_rejected_even_with_valid_session_token()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        var server = host.GetTestServer();

        using var client = server.CreateClient();
        var login = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        using var authenticated = server.CreateClient();
        authenticated.DefaultRequestHeaders.Add("Cookie", cookie);
        var token = await GetCsrfTokenAsync(authenticated);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        request.Headers.Add("X-CSRF-TOKEN", token);

        var response = await authenticated.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "CSRF_VALIDATION_FAILED");
    }

    [Fact]
    public async Task Invalid_csrf_token_with_valid_origin_is_rejected()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        var server = host.GetTestServer();

        using var client = server.CreateClient();
        var login = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        using var authenticated = server.CreateClient();
        authenticated.DefaultRequestHeaders.Add("Cookie", cookie);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        request.Headers.Add("Origin", ValidOrigin);
        request.Headers.Add("X-CSRF-TOKEN", "invalid-token");

        var response = await authenticated.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "CSRF_VALIDATION_FAILED");
    }

    [Fact]
    public async Task Pre_session_token_is_rejected_after_a_successful_login()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        var server = host.GetTestServer();

        using var client = server.CreateClient();
        var preSessionToken = await GetCsrfTokenAsync(client);

        var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new { identifier = "superuser", password = Password })
        };
        loginRequest.Headers.Add("Origin", ValidOrigin);
        loginRequest.Headers.Add("X-CSRF-TOKEN", preSessionToken);

        var login = await client.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        using var authenticated = server.CreateClient();
        authenticated.DefaultRequestHeaders.Add("Cookie", cookie);

        var logout = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logout.Headers.Add("Origin", ValidOrigin);
        logout.Headers.Add("X-CSRF-TOKEN", preSessionToken);

        var response = await authenticated.SendAsync(logout);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "CSRF_VALIDATION_FAILED");
    }

    [Fact]
    public async Task Login_without_origin_with_a_session_token_is_rejected()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        var server = host.GetTestServer();

        using var client = server.CreateClient();
        var login = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        using var authenticated = server.CreateClient();
        authenticated.DefaultRequestHeaders.Add("Cookie", cookie);
        var sessionToken = await GetCsrfTokenAsync(authenticated);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new { identifier = "superuser", password = Password })
        };
        request.Headers.Add("X-CSRF-TOKEN", sessionToken);

        var response = await authenticated.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "CSRF_VALIDATION_FAILED");
    }

    [Fact]
    public async Task Session_csrf_tokens_are_valid_across_issuances()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        var server = host.GetTestServer();

        for (var issuance = 0; issuance < 2; issuance++)
        {
            using var client = server.CreateClient();
            var login = await PostLoginAsync(client, "superuser", Password);
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

            using var authenticated = server.CreateClient();
            authenticated.DefaultRequestHeaders.Add("Cookie", cookie);

            var logout = await PostWithCsrfAsync(authenticated, "/api/v1/auth/logout");

            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        }
    }

    [Fact]
    public async Task Invalid_origin_is_rejected_even_with_a_valid_csrf_token()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        var server = host.GetTestServer();

        using var client = server.CreateClient();
        var login = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        using var authenticated = server.CreateClient();
        authenticated.DefaultRequestHeaders.Add("Cookie", cookie);
        var token = await GetCsrfTokenAsync(authenticated);

        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        request.Headers.Add("Origin", "https://evil.example");
        request.Headers.Add("X-CSRF-TOKEN", token);

        var response = await authenticated.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Referer_is_diagnostic_only_and_never_grants_trust()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        var server = host.GetTestServer();

        using var client = server.CreateClient();
        var login = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        using var authenticated = server.CreateClient();
        authenticated.DefaultRequestHeaders.Add("Cookie", cookie);
        var token = await GetCsrfTokenAsync(authenticated);

        var withValidOrigin = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        withValidOrigin.Headers.Add("Origin", ValidOrigin);
        withValidOrigin.Headers.Add("Referer", "https://evil.example/path");
        withValidOrigin.Headers.Add("X-CSRF-TOKEN", token);
        var accepted = await authenticated.SendAsync(withValidOrigin);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);

        var secondLogin = await PostLoginAsync(client, "superuser", Password);
        Assert.Equal(HttpStatusCode.OK, secondLogin.StatusCode);
        var secondCookie = secondLogin.Headers.GetValues("Set-Cookie").Single().Split(';')[0];

        using var refererOnly = server.CreateClient();
        refererOnly.DefaultRequestHeaders.Add("Cookie", secondCookie);
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        request.Headers.Add("Referer", ValidOrigin + "/some/path");

        var rejected = await refererOnly.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, rejected.StatusCode);
    }

    [Fact]
    public async Task Login_with_identifier_longer_than_254_returns_validation_error_without_persisting()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var response = await PostLoginAsync(
            client,
            new string('a', 255),
            "Incorrecta123!");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "VALIDATION_ERROR", expectErrors: true);

        await using var db = _fixture.CreateContext();
        Assert.Empty(await db.LoginAttempts.ToListAsync());
    }

    [Fact]
    public async Task Login_with_identifier_of_254_characters_does_not_fail_by_persistence()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var response = await PostLoginAsync(
            client,
            new string('a', 254),
            "Incorrecta123!");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "AUTH_INVALID_CREDENTIALS");
    }

    [Fact]
    public async Task Login_with_missing_fields_returns_validation_errors_per_field()
    {
        using var host = BuildHost();
        await host.StartAsync();
        await ResetAsync(host);
        using var client = host.GetTestServer().CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identifier = "superuser" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "VALIDATION_ERROR", expectErrors: true);
        Assert.True(body.GetProperty("errors").TryGetProperty("password", out _));
    }

    [Fact]
    public async Task Malformed_json_returns_common_bad_request_contract()
    {
        using var host = BuildHost();
        await host.StartAsync();
        using var client = host.GetTestServer().CreateClient();

        using var content = new StringContent("{", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/v1/auth/login", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "VALIDATION_ERROR");
    }

    [Fact]
    public async Task Unknown_route_returns_common_not_found_contract()
    {
        using var host = BuildHost();
        await host.StartAsync();
        using var client = host.GetTestServer().CreateClient();

        var response = await client.GetAsync("/api/v1/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "NOT_FOUND");
    }

    [Fact]
    public async Task Unsupported_content_type_returns_common_415_contract()
    {
        using var host = BuildHost();
        await host.StartAsync();
        using var client = host.GetTestServer().CreateClient();

        using var content = new StringContent(
            """{"identifier":"superuser","password":"Incorrecta123!"}""",
            Encoding.UTF8,
            "text/plain");
        var response = await client.PostAsync("/api/v1/auth/login", content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "UNSUPPORTED_MEDIA_TYPE");
    }

    [Fact]
    public async Task Method_not_allowed_returns_common_405_contract()
    {
        using var host = BuildHost();
        await host.StartAsync();
        using var client = host.GetTestServer().CreateClient();

        var response = await client.PostAsync("/test/method-not-allowed", content: null);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "METHOD_NOT_ALLOWED");
    }

    [Fact]
    public async Task Generic_conflict_returns_common_409_contract()
    {
        using var host = BuildHost();
        await host.StartAsync();
        using var client = host.GetTestServer().CreateClient();

        var response = await client.GetAsync("/test/conflict");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "CONFLICT");
    }

    [Fact]
    public async Task Domain_conflict_preserves_its_specific_code()
    {
        using var host = BuildHost();
        await host.StartAsync();
        using var client = host.GetTestServer().CreateClient();

        var response = await client.GetAsync("/test/conflict-domain");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "TICKET_VERSION_CONFLICT");
    }

    [Fact]
    public async Task Payload_too_large_returns_common_413_contract()
    {
        using var host = BuildHost();
        await host.StartAsync();
        using var client = host.GetTestServer().CreateClient();

        var response = await client.GetAsync("/test/payload-too-large");

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "PAYLOAD_TOO_LARGE");
        Assert.DoesNotContain(
            "Sensitive internal detail",
            body.ToString(),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Service_unavailable_returns_common_503_contract()
    {
        using var host = BuildHost();
        await host.StartAsync();
        using var client = host.GetTestServer().CreateClient();

        var response = await client.GetAsync("/test/service-unavailable");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "SERVICE_UNAVAILABLE");
    }

    [Fact]
    public async Task Unhandled_exception_returns_common_500_contract_without_internal_details()
    {
        using var host = BuildHost();
        await host.StartAsync();
        using var client = host.GetTestServer().CreateClient();

        var response = await client.GetAsync("/api/v1/test/unhandled");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertErrorContract(body, response.StatusCode, "INTERNAL_SERVER_ERROR");

        var serialized = body.ToString();
        Assert.DoesNotContain("Sensitive internal detail", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain("InvalidOperationException", serialized, StringComparison.Ordinal);
        Assert.DoesNotContain(" at ", serialized, StringComparison.Ordinal);
    }

    private static void AssertAuthContract(JsonElement body, Guid expectedUserId)
    {
        AssertSnakeCase(body);

        Assert.Equal(
            ["expires_at", "memberships", "permissions", "user"],
            body.EnumerateObject().Select(property => property.Name).Order().ToArray());

        var user = body.GetProperty("user");
        Assert.Equal(
            ["email", "first_name", "id", "last_login_at", "last_name", "legajo"],
            user.EnumerateObject().Select(property => property.Name).Order().ToArray());
        Assert.Equal(expectedUserId.ToString(), user.GetProperty("id").GetString());
        Assert.Equal(SeedData.Superuser.Legajo, user.GetProperty("legajo").GetString());
        Assert.Equal(SeedData.Superuser.FirstName, user.GetProperty("first_name").GetString());
        Assert.Equal(SeedData.Superuser.LastName, user.GetProperty("last_name").GetString());
        Assert.Equal(SeedData.Superuser.Email, user.GetProperty("email").GetString());
        Assert.Equal(JsonValueKind.String, user.GetProperty("last_login_at").ValueKind);
        Assert.Equal(JsonValueKind.String, body.GetProperty("expires_at").ValueKind);
        Assert.Equal(JsonValueKind.Array, body.GetProperty("permissions").ValueKind);

        var memberships = body.GetProperty("memberships");
        Assert.Equal(JsonValueKind.Array, memberships.ValueKind);
        Assert.NotEmpty(memberships.EnumerateArray());

        foreach (var membership in memberships.EnumerateArray())
        {
            Assert.Equal(
                ["area_code", "area_id", "is_active", "role_code", "role_id"],
                membership.EnumerateObject().Select(property => property.Name).Order().ToArray());
            Assert.Equal(JsonValueKind.String, membership.GetProperty("area_id").ValueKind);
            Assert.Equal(JsonValueKind.String, membership.GetProperty("area_code").ValueKind);
            Assert.Equal(JsonValueKind.String, membership.GetProperty("role_id").ValueKind);
            Assert.Equal(JsonValueKind.String, membership.GetProperty("role_code").ValueKind);
            Assert.Equal(JsonValueKind.True, membership.GetProperty("is_active").ValueKind);
        }
    }

    private static void AssertErrorContract(
        JsonElement body,
        HttpStatusCode expectedStatus,
        string expectedCode,
        bool expectErrors = false)
    {
        AssertSnakeCase(body);
        Assert.Equal(JsonValueKind.Object, body.ValueKind);

        var expectedNames = expectErrors
            ? new[] { "code", "correlation_id", "detail", "errors", "status", "timestamp", "title", "type" }
            : new[] { "code", "correlation_id", "detail", "status", "timestamp", "title", "type" };

        Assert.Equal(
            expectedNames,
            body.EnumerateObject().Select(property => property.Name).Order().ToArray());

        Assert.Equal("about:blank", body.GetProperty("type").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("title").GetString()));
        Assert.Equal((int)expectedStatus, body.GetProperty("status").GetInt32());
        Assert.Equal(expectedCode, body.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("detail").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("correlation_id").GetString()));

        var timestamp = body.GetProperty("timestamp").GetString();
        Assert.True(DateTimeOffset.TryParse(timestamp, out _));

        if (expectErrors)
        {
            Assert.Equal(JsonValueKind.Object, body.GetProperty("errors").ValueKind);
            Assert.NotEmpty(body.GetProperty("errors").EnumerateObject());
        }
    }

    private static void AssertSnakeCase(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    Assert.Matches("^[a-z][a-z0-9_]*$", property.Name);
                    AssertSnakeCase(property.Value);
                }

                break;

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    AssertSnakeCase(item);
                }

                break;
        }
    }

    private static async Task<string> GetCsrfTokenAsync(HttpClient client)
    {
        var response = await client.GetAsync("/api/v1/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = payload.GetProperty("token").GetString();
        return token ?? throw new InvalidOperationException("CSRF endpoint did not return a token.");
    }

    private static async Task<HttpResponseMessage> PostLoginAsync(
        HttpClient client,
        string identifier,
        string password,
        string? origin = ValidOrigin)
    {
        var token = await GetCsrfTokenAsync(client);
        return await SendLoginAsync(client, identifier, password, token, origin);
    }

    private static Task<HttpResponseMessage> SendLoginAsync(
        HttpClient client,
        string identifier,
        string password,
        string token,
        string? origin = ValidOrigin)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new { identifier, password })
        };

        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        request.Headers.Add("X-CSRF-TOKEN", token);
        return client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> PostWithCsrfAsync(
        HttpClient client,
        string path,
        string? origin = ValidOrigin)
    {
        var token = await GetCsrfTokenAsync(client);
        var request = new HttpRequestMessage(HttpMethod.Post, path);

        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        request.Headers.Add("X-CSRF-TOKEN", token);
        return await client.SendAsync(request);
    }

    private async Task ResetAsync(IHost host)
    {
        await using var db = _fixture.CreateContext();
        db.LoginAttempts.RemoveRange(db.LoginAttempts);
        db.SecurityEvents.RemoveRange(db.SecurityEvents);

        var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
        var hasher = host.Services.CreateScope().ServiceProvider
            .GetRequiredService<IPasswordHashService>();
        user.PasswordHash = hasher.Hash(Password, user);
        user.PasswordMustChange = false;
        user.ProvisionalPasswordExpiresAt = null;
        user.PasswordSetAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync();
    }

    private IHost BuildHost(Action<IServiceCollection>? configureServices = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _fixture.ConnectionString,
                ["Cors:AllowedOrigins:0"] = ValidOrigin
            })
            .Build();

        return new HostBuilder()
            .ConfigureWebHost(web =>
            {
                web.UseTestServer();
                web.ConfigureServices(services =>
                {
                    services.AddLogging();
                    services.AddRouting();
                    services.AddApiConfiguration(configuration);
                    services.AddInfrastructure(configuration);
                    services.AddApiAuthentication();
                    services.AddApiCsrf(configuration);
                    configureServices?.Invoke(services);
                });
                web.Configure(app =>
                {
                    app.UseMiddleware<ApiErrorHandlingMiddleware>();
                    app.UseRouting();
                    app.UseAuthentication();
                    app.UseMiddleware<CsrfMiddleware>();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapAuthEndpoints();
                        endpoints.MapGet("/test/method-not-allowed", () => Results.Ok());
                        endpoints.MapGet(
                            "/test/conflict",
                            () => Results.StatusCode(StatusCodes.Status409Conflict));
                        endpoints.MapGet(
                            "/test/conflict-domain",
                            (HttpContext context) => ApiErrorFactory.Result(
                                context,
                                StatusCodes.Status409Conflict,
                                "TICKET_VERSION_CONFLICT",
                                "La versión del ticket está desactualizada."));
                        endpoints.MapGet(
                            "/test/payload-too-large",
                            _ => throw new BadHttpRequestException(
                                "Sensitive internal detail",
                                StatusCodes.Status413PayloadTooLarge));
                        endpoints.MapGet(
                            "/test/service-unavailable",
                            () => Results.StatusCode(StatusCodes.Status503ServiceUnavailable));
                        endpoints.MapGet(
                            "/api/v1/test/unhandled",
                            _ => throw new InvalidOperationException("Sensitive internal detail"));
                    });
                });
            })
            .Build();
    }

    // Bloquea las verificaciones hasta que todas las solicitudes concurrentes
    // hayan pasado las comprobaciones previas, reproduciendo la carrera.
    private sealed class BarrierPasswordHashService(
        IPasswordHashService inner,
        int participants) : IPasswordHashService
    {
        private readonly TaskCompletionSource<bool> _allVerificationsStarted =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _verificationsStarted;

        public string Hash(string password, User user) => inner.Hash(password, user);

        public PasswordVerificationResult Verify(User user, string password)
        {
            WaitForBarrier();
            return inner.Verify(user, password);
        }

        public void VerifyDummyHash(string password)
        {
            WaitForBarrier();
            inner.VerifyDummyHash(password);
        }

        private void WaitForBarrier()
        {
            if (Interlocked.Increment(ref _verificationsStarted) >= participants)
            {
                _allVerificationsStarted.TrySetResult(true);
            }

            if (!_allVerificationsStarted.Task.Wait(TimeSpan.FromSeconds(15)))
            {
                throw new TimeoutException(
                    "No todas las verificaciones concurrentes llegaron a la barrera.");
            }
        }
    }

    private sealed class StoreFailingTicketStore : ITicketStore
    {
        public Task<string> StoreAsync(AuthenticationTicket ticket) =>
            throw new InvalidOperationException("Fallo simulado al crear la sesión.");

        public Task RenewAsync(string key, AuthenticationTicket ticket) =>
            Task.CompletedTask;

        public Task<AuthenticationTicket?> RetrieveAsync(string key) =>
            Task.FromResult<AuthenticationTicket?>(null);

        public Task RemoveAsync(string key) => Task.CompletedTask;
    }

    private sealed class RemoveFailingTicketStore(ITicketStore inner) : ITicketStore
    {
        public Task<string> StoreAsync(AuthenticationTicket ticket) =>
            inner.StoreAsync(ticket);

        public Task RenewAsync(string key, AuthenticationTicket ticket) =>
            inner.RenewAsync(key, ticket);

        public Task<AuthenticationTicket?> RetrieveAsync(string key) =>
            inner.RetrieveAsync(key);

        public Task RemoveAsync(string key) =>
            throw new InvalidOperationException("Fallo simulado al revocar la sesión.");
    }
}
