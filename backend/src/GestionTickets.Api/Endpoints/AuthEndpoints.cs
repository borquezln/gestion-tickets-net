using System.Security.Claims;
using GestionTickets.Api.Contracts;
using GestionTickets.Application.Abstractions;
using GestionTickets.Application.Features.Auth;
using GestionTickets.Domain.Enums;
using GestionTickets.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace GestionTickets.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/auth").WithTags("Auth");

        group.MapPost("/login", Login).AllowAnonymous();
        group.MapPost("/logout", Logout);
        group.MapGet("/session", Session);
        group.MapGet("/csrf", Csrf).AllowAnonymous();

        return endpoints;
    }

    private static async Task<IResult> Login(
        HttpContext context,
        LoginRequest request,
        ILoginService loginService,
        ICsrfService csrf)
    {
        if (string.IsNullOrWhiteSpace(request.Identifier) || string.IsNullOrWhiteSpace(request.Password))
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.Identifier))
            {
                errors["identifier"] = ["El identificador es obligatorio."];
            }

            if (string.IsNullOrWhiteSpace(request.Password))
            {
                errors["password"] = ["La contraseña es obligatoria."];
            }

            return ApiErrorFactory.Result(
                context,
                StatusCodes.Status422UnprocessableEntity,
                "VALIDATION_ERROR",
                "Los campos identifier y password son obligatorios.",
                errors);
        }

        if (request.Identifier.Trim().Length > 254)
        {
            return ApiErrorFactory.Result(
                context,
                StatusCodes.Status422UnprocessableEntity,
                "VALIDATION_ERROR",
                "El identificador no puede superar los 254 caracteres.",
                new Dictionary<string, string[]>
                {
                    ["identifier"] = ["El identificador no puede superar los 254 caracteres."]
                });
        }

        if (!context.Request.HasJsonContentType())
        {
            return ApiErrorFactory.Result(
                context,
                StatusCodes.Status415UnsupportedMediaType,
                "UNSUPPORTED_MEDIA_TYPE",
                "El tipo de contenido de la solicitud no está soportado.");
        }

        var origin = context.Request.Headers.Origin.ToString();
        var token = context.Request.Headers["X-CSRF-TOKEN"].ToString();

        // ADR-016: el login exige token pre-sesión. Si Origin está presente,
        // además debe pertenecer a la allowlist. Sin Origin, el token válido
        // es la única excepción admitida para esta operación.
        var originIsValid = string.IsNullOrEmpty(origin) || csrf.IsOriginAllowed(origin);
        var tokenIsValid = !string.IsNullOrEmpty(token) && csrf.ValidatePreSession(token);

        if (!originIsValid || !tokenIsValid)
        {
            return ApiErrorFactory.Result(
                context,
                StatusCodes.Status403Forbidden,
                "CSRF_VALIDATION_FAILED",
                "La solicitud no incluye un token CSRF válido para el origen.");
        }

        var ip = context.Connection.RemoteIpAddress?.ToString();
        var userAgent = context.Request.Headers.UserAgent.ToString();
        var result = await loginService.LoginAsync(request.Identifier, request.Password, ip, userAgent, context.RequestAborted);

        if (result.Status == LoginStatus.RateLimited)
        {
            var retryAfter = result.RetryAfter ?? TimeSpan.FromSeconds(1);
            context.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
            return ApiErrorFactory.Result(
                context,
                StatusCodes.Status429TooManyRequests,
                "AUTH_RATE_LIMITED",
                "Demasiados intentos de inicio de sesión.");
        }

        if (result.Status == LoginStatus.InvalidCredentials || result.User is null)
        {
            return ApiErrorFactory.Result(
                context,
                StatusCodes.Status401Unauthorized,
                "AUTH_INVALID_CREDENTIALS",
                "Credenciales inválidas.");
        }

        var sessionId = Guid.NewGuid().ToString("N");
        var properties = new AuthenticationProperties
        {
            IssuedUtc = DateTimeOffset.UtcNow,
            ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(60),
            IsPersistent = false
        };
        properties.Items[SessionTicketKeys.UserId] = result.User.Id.ToString();
        properties.Items[SessionTicketKeys.MembershipVersion] = result.User.MembershipVersion.ToString();
        properties.Items[SessionTicketKeys.SessionId] = sessionId;
        properties.Items[SessionTicketKeys.PasswordMustChange] = result.User.PasswordMustChange.ToString();

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, result.User.Id.ToString()),
            new Claim(ClaimTypes.Name, result.User.Username),
            new Claim(SessionTicketKeys.MembershipVersion, result.User.MembershipVersion.ToString()),
            new Claim(SessionTicketKeys.PasswordMustChange, result.User.PasswordMustChange.ToString())
        ], CookieAuthenticationDefaults.AuthenticationScheme);

        await context.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            properties);

        var confirmedUser = await loginService.CompleteSuccessfulLoginAsync(
            result.User.Id,
            request.Identifier,
            ip,
            userAgent,
            context.RequestAborted);

        if (confirmedUser is null)
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Unauthorized(context);
        }

        return Results.Ok(ToAuthResponse(confirmedUser, properties.ExpiresUtc));
    }

    private static async Task<IResult> Logout(
        HttpContext context,
        ISecurityEventService securityEvents)
    {
        var authResult = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (!authResult.Succeeded)
        {
            return Unauthorized(context);
        }

        var userId = GetUserId(authResult.Principal);

        // La revocación debe completarse antes de registrar el éxito del logout.
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        await securityEvents.RecordAsync(
            SecurityEventType.LOGOUT,
            true,
            userId,
            ipAddress: context.Connection.RemoteIpAddress?.ToString(),
            userAgent: context.Request.Headers.UserAgent.ToString(),
            cancellationToken: context.RequestAborted);

        await securityEvents.RecordAsync(
            SecurityEventType.SESSION_INVALIDATED,
            true,
            userId,
            authResult.Principal?.FindFirst(ClaimTypes.Name)?.Value,
            context.Connection.RemoteIpAddress?.ToString(),
            context.Request.Headers.UserAgent.ToString(),
            context.RequestAborted);

        return Results.NoContent();
    }

    private static async Task<IResult> Session(
        HttpContext context,
        IUserAccountRepository accounts)
    {
        var authResult = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (!authResult.Succeeded)
        {
            return Unauthorized(context);
        }

        var userId = GetUserId(authResult.Principal);
        if (userId is null)
        {
            return Unauthorized(context);
        }

        var identity = await accounts.GetIdentityAsync(userId.Value, context.RequestAborted);
        if (identity is null)
        {
            return Unauthorized(context);
        }

        return Results.Ok(ToAuthResponse(identity, authResult.Properties?.ExpiresUtc));
    }

    private static async Task<IResult> Csrf(HttpContext context, ICsrfService csrf)
    {
        var token = await csrf.GenerateAsync(context, context.RequestAborted);
        return Results.Ok(new CsrfResponse(token));
    }

    private static Guid? GetUserId(ClaimsPrincipal? principal)
    {
        var value = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(value, out var id) ? id : null;
    }

    private static IResult Unauthorized(HttpContext context) =>
        ApiErrorFactory.Result(
            context,
            StatusCodes.Status401Unauthorized,
            "AUTH_SESSION_EXPIRED",
            "La sesión no existe o expiró.");

    private static AuthResponse ToAuthResponse(UserIdentity user, DateTimeOffset? expiresAt) =>
        new(
            new AuthUserResponse(
                user.Id,
                user.Legajo,
                user.FirstName,
                user.LastName,
                user.Email,
                user.LastLoginAt),
            user.Memberships,
            user.Permissions,
            expiresAt);

    private sealed record LoginRequest(string Identifier, string Password);

    private sealed record CsrfResponse(string Token);

    private sealed record AuthResponse(
        AuthUserResponse User,
        IReadOnlyList<MembershipInfo> Memberships,
        IReadOnlyList<string> Permissions,
        DateTimeOffset? ExpiresAt);

    private sealed record AuthUserResponse(
        Guid Id,
        string Legajo,
        string FirstName,
        string LastName,
        string Email,
        DateTimeOffset? LastLoginAt);
}
