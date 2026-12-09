using GestionTickets.Api.Configuration;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace GestionTickets.Api.Tests;

public sealed class AuthenticationConfigurationTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly ApiWebApplicationFactory _factory;

    public AuthenticationConfigurationTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void Cookie_authentication_uses_approved_session_settings()
    {
        using var client = _factory.CreateClient();
        using var scope = _factory.Services.CreateScope();

        var options = scope.ServiceProvider
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);

        Assert.Equal(AuthenticationConfiguration.CookieName, options.Cookie.Name);
        Assert.True(options.Cookie.HttpOnly);
        Assert.Equal(CookieSecurePolicy.Always, options.Cookie.SecurePolicy);
        Assert.Equal(SameSiteMode.Lax, options.Cookie.SameSite);
        Assert.Equal("/", options.Cookie.Path);
        Assert.Null(options.Cookie.Domain);
        Assert.Equal(TimeSpan.FromMinutes(60), options.ExpireTimeSpan);
        Assert.True(options.SlidingExpiration);
        Assert.NotNull(options.SessionStore);
        Assert.Equal("PostgresTicketStore", options.SessionStore.GetType().Name);
    }
}
