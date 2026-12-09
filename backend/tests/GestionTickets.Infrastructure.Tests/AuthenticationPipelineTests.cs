using System.Security.Claims;
using GestionTickets.Api.Configuration;
using GestionTickets.Application.Abstractions;
using GestionTickets.Domain.Enums;
using GestionTickets.Infrastructure.DependencyInjection;
using GestionTickets.Infrastructure.Persistence;
using GestionTickets.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace GestionTickets.Infrastructure.Tests;

public sealed class AuthenticationPipelineTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture = fixture;

    [Fact]
    public async Task Stale_membership_version_reaches_OnValidatePrincipal_and_is_rejected()
    {
        var probe = new ValidationProbe();
        using var host = BuildHost(probe);
        await host.StartAsync();
        var server = host.GetTestServer();
        using var client = server.CreateClient();

        var cookie = await CreateSessionCookieAsync(server.Services);
        client.DefaultRequestHeaders.Add("Cookie", cookie);

        var response = await client.GetAsync("/auth-probe");

        Assert.Equal(1, probe.CallCount);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("noauth", await response.Content.ReadAsStringAsync());

        await using var db = _fixture.CreateContext();
        var invalidated = await db.SecurityEvents.SingleAsync(item =>
            item.EventType == SecurityEventType.SESSION_INVALIDATED);
        Assert.Equal(SeedData.SuperuserId, invalidated.UserId);
        Assert.False(invalidated.Success);
    }

    [Fact]
    public async Task Due_sliding_expiration_does_not_renew_rejected_principal()
    {
        var probe = new ValidationProbe();
        using var host = BuildHost(probe);
        await host.StartAsync();
        var server = host.GetTestServer();
        using var client = server.CreateClient();

        var issuedAt = DateTimeOffset.UtcNow.AddMinutes(-40);
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(20);
        var cookie = await CreateSessionCookieAsync(server.Services, issuedAt, expiresAt);
        client.DefaultRequestHeaders.Add("Cookie", cookie);

        DateTimeOffset lastActivityBefore;
        DateTimeOffset expiresBefore;
        string sessionId;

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

        var response = await client.GetAsync("/auth-probe");

        Assert.Equal(1, probe.CallCount);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));

        await using (var db = _fixture.CreateContext())
        {
            var session = await db.UserSessions.SingleAsync(item => item.SessionId == sessionId);
            Assert.Equal(lastActivityBefore, session.LastActivityAt);
            Assert.Equal(expiresBefore, session.ExpiresAt);
        }
    }

    [Fact]
    public async Task Security_event_failure_does_not_prevent_session_rejection()
    {
        var probe = new ValidationProbe();
        using var host = BuildHost(probe, services =>
        {
            services.RemoveAll<ISecurityEventService>();
            services.AddScoped<ISecurityEventService, ThrowingSecurityEventService>();
        });
        await host.StartAsync();
        var server = host.GetTestServer();
        using var client = server.CreateClient();

        var cookie = await CreateSessionCookieAsync(server.Services);
        client.DefaultRequestHeaders.Add("Cookie", cookie);

        var response = await client.GetAsync("/auth-probe");

        Assert.Equal(1, probe.CallCount);
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("noauth", await response.Content.ReadAsStringAsync());
    }

    private IHost BuildHost(
        ValidationProbe probe,
        Action<IServiceCollection>? configureServices = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _fixture.ConnectionString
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
                    services.AddInfrastructure(configuration);
                    services.AddApiAuthentication();
                    services.AddSingleton(probe);
                    services.AddSingleton<IPostConfigureOptions<CookieAuthenticationOptions>, ValidationProbeConfiguration>();
                    configureServices?.Invoke(services);
                });
                web.Configure(app =>
                {
                    app.UseRouting();
                    app.UseAuthentication();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapGet("/auth-probe", async context =>
                        {
                            var result = await context.AuthenticateAsync(
                                CookieAuthenticationDefaults.AuthenticationScheme);
                            context.Response.StatusCode = result.Succeeded ? 200 : 401;
                            await context.Response.WriteAsync(result.Succeeded ? "auth" : "noauth");
                        });
                    });
                });
            })
            .Build();
    }

    private static async Task<string> CreateSessionCookieAsync(
        IServiceProvider services,
        DateTimeOffset? issuedAt = null,
        DateTimeOffset? expiresAt = null)
    {
        using var scope = services.CreateScope();
        var authentication = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        var signInContext = new DefaultHttpContext
        {
            RequestServices = scope.ServiceProvider,
            Response = { Body = new MemoryStream() }
        };

        await authentication.SignInAsync(
            signInContext,
            CookieAuthenticationDefaults.AuthenticationScheme,
            CreatePrincipal(),
            CreateStaleProperties(issuedAt, expiresAt));

        var setCookie = signInContext.Response.Headers.SetCookie.ToString();
        Assert.False(string.IsNullOrEmpty(setCookie));
        var cookie = setCookie.Split(';', 2)[0];
        Assert.StartsWith(AuthenticationConfiguration.CookieName + "=", cookie);
        return cookie;
    }

    private static ClaimsPrincipal CreatePrincipal()
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, SeedData.SuperuserId.ToString()),
            new Claim(SessionTicketKeys.MembershipVersion, "99")
        ], "Test");
        return new ClaimsPrincipal(identity);
    }

    private static AuthenticationProperties CreateStaleProperties(
        DateTimeOffset? issuedAt = null,
        DateTimeOffset? expiresAt = null)
    {
        var issued = issuedAt ?? DateTimeOffset.UtcNow;
        var properties = new AuthenticationProperties
        {
            IssuedUtc = issued,
            ExpiresUtc = expiresAt ?? issued.AddMinutes(60)
        };
        properties.Items[SessionTicketKeys.UserId] = SeedData.SuperuserId.ToString();
        properties.Items[SessionTicketKeys.MembershipVersion] = "99";
        return properties;
    }

    private sealed class ThrowingSecurityEventService : ISecurityEventService
    {
        public Task RecordAsync(
            SecurityEventType eventType,
            bool success,
            Guid? userId = null,
            string? identifier = null,
            string? ipAddress = null,
            string? userAgent = null,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Fallo simulado al registrar el evento de seguridad.");
    }

    private sealed class ValidationProbe
    {
        private int _callCount;

        public int CallCount => Volatile.Read(ref _callCount);

        public void Record() => Interlocked.Increment(ref _callCount);
    }

    private sealed class ValidationProbeConfiguration(ValidationProbe probe)
        : IPostConfigureOptions<CookieAuthenticationOptions>
    {
        public void PostConfigure(string? name, CookieAuthenticationOptions options)
        {
            var original = options.Events.OnValidatePrincipal;
            options.Events.OnValidatePrincipal = async context =>
            {
                probe.Record();
                await original(context);
            };
        }
    }
}
