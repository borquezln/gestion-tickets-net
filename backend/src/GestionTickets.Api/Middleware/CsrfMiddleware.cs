using GestionTickets.Api.Contracts;
using GestionTickets.Application.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace GestionTickets.Api.Middleware;

public sealed class CsrfMiddleware(
    RequestDelegate next,
    ICsrfService csrf,
    ILogger<CsrfMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var origin = context.Request.Headers.Origin.ToString();
        var referer = context.Request.Headers.Referer.ToString();

        // ADR-016: Referer no es control de seguridad; solo se registra para diagnóstico.
        // Nunca se infiere confianza desde Host.
        if (!string.IsNullOrEmpty(referer))
        {
            context.Items["CsrfReferer"] = referer;
            logger.LogDebug(
                "CSRF: Origin={Origin}, Referer={Referer} (Referer solo diagnóstico).",
                origin,
                referer);
        }

        if (IsUnsafe(context.Request.Method)
            && context.Request.Path.StartsWithSegments("/api/v1")
            && !context.Request.Path.Equals("/api/v1/auth/login", StringComparison.OrdinalIgnoreCase))
        {
            // ADR-016: Origin ausente no habilita confianza implícita. Toda operación
            // insegura autenticada exige Origin permitido y X-CSRF-TOKEN válido.
            var isValid = !string.IsNullOrEmpty(origin)
                && csrf.IsOriginAllowed(origin)
                && await csrf.ValidateAsync(
                    context,
                    context.Request.Headers["X-CSRF-TOKEN"].ToString(),
                    context.RequestAborted);

            if (!isValid)
            {
                await ApiErrorFactory.WriteAsync(
                    context,
                    ApiErrorFactory.Create(
                        context,
                        StatusCodes.Status403Forbidden,
                        "CSRF_VALIDATION_FAILED",
                        "La solicitud no incluye un token CSRF válido para el origen."));
                return;
            }
        }

        await next(context);
    }

    internal static bool IsUnsafe(string method) =>
        method is "POST" or "PUT" or "PATCH" or "DELETE";
}
