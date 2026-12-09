using System.Security.Cryptography;
using System.Text;
using GestionTickets.Application.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;

namespace GestionTickets.Infrastructure.Security;

public sealed class CsrfService : ICsrfService
{
    private const string SessionProtectorPurpose = "GestionTickets.Csrf.Session";
    private const string PreSessionProtectorPurpose = "GestionTickets.Csrf.PreSession";
    private const int PreSessionTokenMinutes = 10;
    private const int SessionTokenMinutes = 60;

    private readonly IDataProtector _sessionProtector;
    private readonly IDataProtector _preSessionProtector;
    private readonly IReadOnlyCollection<string> _allowedOrigins;

    public CsrfService(
        IDataProtectionProvider dataProtectionProvider,
        IReadOnlyCollection<string> allowedOrigins)
    {
        ArgumentNullException.ThrowIfNull(dataProtectionProvider);

        _sessionProtector = dataProtectionProvider.CreateProtector(SessionProtectorPurpose);
        _preSessionProtector = dataProtectionProvider.CreateProtector(PreSessionProtectorPurpose);
        _allowedOrigins = allowedOrigins;
    }

    public async Task<string> GenerateAsync(HttpContext context, CancellationToken cancellationToken = default)
    {
        var sessionId = await GetSessionIdAsync(context, cancellationToken);

        if (sessionId is not null)
        {
            return GenerateForSession(sessionId);
        }

        var expiry = DateTimeOffset.UtcNow.AddMinutes(PreSessionTokenMinutes);
        return ToBase64Url(_preSessionProtector.Protect(EncodePayload(expiry, Guid.NewGuid().ToString("N"))));
    }

    public async Task<bool> ValidateAsync(
        HttpContext context,
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        var sessionId = await GetSessionIdAsync(context, cancellationToken);
        if (sessionId is not null)
        {
            return ValidateSessionToken(sessionId, token);
        }

        return ValidatePreSessionToken(token);
    }

    public bool ValidatePreSession(string token) => ValidatePreSessionToken(token);

    public bool IsOriginAllowed(string? origin)
    {
        if (string.IsNullOrEmpty(origin))
        {
            return false;
        }

        return _allowedOrigins.Any(allowed =>
            string.Equals(allowed, origin, StringComparison.OrdinalIgnoreCase));
    }

    internal string GenerateForSession(string sessionId)
    {
        var expiry = DateTimeOffset.UtcNow.AddMinutes(SessionTokenMinutes);
        return ToBase64Url(_sessionProtector.Protect(EncodePayload(expiry, sessionId)));
    }

    internal bool ValidateSessionToken(string sessionId, string token)
    {
        if (!TryDecodeToken(_sessionProtector, token, out var payload))
        {
            return false;
        }

        var (expiry, tokenSessionId) = DecodePayload(payload!);
        if (expiry is null || tokenSessionId is null)
        {
            return false;
        }

        return expiry >= DateTimeOffset.UtcNow
            && CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(tokenSessionId),
                Encoding.UTF8.GetBytes(sessionId));
    }

    private bool ValidatePreSessionToken(string token)
    {
        if (!TryDecodeToken(_preSessionProtector, token, out var payload))
        {
            return false;
        }

        var (expiry, _) = DecodePayload(payload!);
        return expiry is not null && expiry >= DateTimeOffset.UtcNow;
    }

    private static bool TryDecodeToken(IDataProtector protector, string token, out string? payload)
    {
        payload = null;

        try
        {
            payload = Encoding.UTF8.GetString(protector.Unprotect(FromBase64Url(token)));
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] EncodePayload(DateTimeOffset expiry, string sessionId) =>
        Encoding.UTF8.GetBytes($"{expiry.ToUnixTimeSeconds()}:{sessionId}");

    private static (DateTimeOffset? Expiry, string? SessionId) DecodePayload(string payload)
    {
        var separator = payload.IndexOf(':');
        if (separator <= 0 || !long.TryParse(payload[..separator], out var expirySeconds))
        {
            return (null, null);
        }

        return (DateTimeOffset.FromUnixTimeSeconds(expirySeconds), payload[(separator + 1)..]);
    }

    private async Task<string?> GetSessionIdAsync(HttpContext context, CancellationToken cancellationToken)
    {
        if (!context.User.Identity?.IsAuthenticated == true)
        {
            return null;
        }

        var result = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return result.Properties?.Items.TryGetValue(SessionTicketKeys.SessionId, out var value) == true
            ? value
            : null;
    }

    private static string ToBase64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] FromBase64Url(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }
        return Convert.FromBase64String(padded);
    }
}
