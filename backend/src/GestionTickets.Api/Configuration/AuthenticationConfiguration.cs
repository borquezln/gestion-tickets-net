using System.Security.Claims;
using GestionTickets.Application.Abstractions;
using GestionTickets.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GestionTickets.Api.Configuration;

public static class AuthenticationConfiguration
{
    public const string CookieName = "GestionTickets.Session";

    private static readonly object RevalidationResultKey = new();

    public static IServiceCollection AddApiAuthentication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = CookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.Path = "/";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
                options.SlidingExpiration = true;

                // .NET 10 evalúa la expiración deslizante antes de
                // OnValidatePrincipal. Validar aquí permite cancelar la
                // renovación cuando el principal va a ser rechazado.
                options.Events.OnCheckSlidingExpiration = async context =>
                {
                    var isValid = await RevalidateAsync(
                        context.HttpContext,
                        context.Principal!,
                        context.Properties);

                    context.HttpContext.Items[RevalidationResultKey] = isValid;
                    if (!isValid)
                    {
                        context.ShouldRenew = false;
                    }
                };

                options.Events.OnValidatePrincipal = async context =>
                {
                    var isValid = await GetOrRevalidateAsync(
                        context.HttpContext,
                        context.Principal!,
                        context.Properties);

                    if (!isValid)
                    {
                        await RecordSessionInvalidatedAsync(context);
                        context.RejectPrincipal();
                        return;
                    }

                    // La expiración es deslizante por request autenticado, incluidas
                    // las lecturas. Forzar la renovación actualiza last_activity_at,
                    // expires_at y la expiración de la cookie en cada solicitud.
                    var now = DateTimeOffset.UtcNow;
                    context.Properties.IssuedUtc = now;
                    context.Properties.ExpiresUtc = now.Add(options.ExpireTimeSpan);
                    context.ShouldRenew = true;
                };
            });

        services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
            .Configure<ITicketStore>((options, store) => options.SessionStore = store);

        return services;
    }

    private static async Task<bool> GetOrRevalidateAsync(
        HttpContext httpContext,
        ClaimsPrincipal principal,
        AuthenticationProperties properties)
    {
        if (httpContext.Items.TryGetValue(RevalidationResultKey, out var cached)
            && cached is bool value)
        {
            return value;
        }

        var isValid = await RevalidateAsync(httpContext, principal, properties);
        httpContext.Items[RevalidationResultKey] = isValid;
        return isValid;
    }

    private static Task<bool> RevalidateAsync(
        HttpContext httpContext,
        ClaimsPrincipal principal,
        AuthenticationProperties properties)
    {
        var revalidation = httpContext.RequestServices
            .GetRequiredService<ISessionRevalidationService>();

        return revalidation.RevalidateAsync(
            principal,
            properties,
            httpContext.RequestAborted);
    }

    private static async Task RecordSessionInvalidatedAsync(CookieValidatePrincipalContext context)
    {
        try
        {
            var userIdValue = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdValue, out var userId))
            {
                return;
            }

            var securityEvents = context.HttpContext.RequestServices
                .GetRequiredService<ISecurityEventService>();

            await securityEvents.RecordAsync(
                SecurityEventType.SESSION_INVALIDATED,
                false,
                userId,
                context.Principal?.FindFirst(ClaimTypes.Name)?.Value,
                context.HttpContext.Connection.RemoteIpAddress?.ToString(),
                context.HttpContext.Request.Headers.UserAgent.ToString(),
                context.HttpContext.RequestAborted);
        }
        catch (Exception exception)
        {
            var logger = context.HttpContext.RequestServices
                .GetService<ILoggerFactory>()?
                .CreateLogger("GestionTickets.Api.Configuration.AuthenticationConfiguration");

            logger?.LogWarning(
                exception,
                "No se pudo registrar SESSION_INVALIDATED; la sesión se rechaza igualmente.");
        }
    }
}
