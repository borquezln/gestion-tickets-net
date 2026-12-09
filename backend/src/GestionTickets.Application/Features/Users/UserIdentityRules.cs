using GestionTickets.Application.Abstractions;
using GestionTickets.Domain.Enums;

namespace GestionTickets.Application.Features.Users;

public interface IUserIdentityRules
{
    string DeriveUsername(string email);

    bool IsEmailAllowed(string email, IReadOnlyCollection<string> allowedDomains);

    Task<bool> IsEmailAllowedAsync(string email, CancellationToken cancellationToken = default);
}

public sealed class UserIdentityRules(ISystemSettingReader settings) : IUserIdentityRules
{
    public const string DefaultEmailDomain = "organizacion";

    public string DeriveUsername(string email)
    {
        var (localPart, _) = SplitEmail(email);
        return localPart;
    }

    public bool IsEmailAllowed(string email, IReadOnlyCollection<string> allowedDomains)
    {
        var (_, domain) = SplitEmail(email);

        return allowedDomains.Any(allowed =>
            string.Equals(allowed.Trim(), domain, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<bool> IsEmailAllowedAsync(string email, CancellationToken cancellationToken = default)
    {
        var value = await settings.GetValueAsync(SettingKey.EMAIL_DOMAINS, cancellationToken);
        var domains = string.IsNullOrWhiteSpace(value)
            ? [DefaultEmailDomain]
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return IsEmailAllowed(email, domains);
    }

    private static (string LocalPart, string Domain) SplitEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        var separator = email.IndexOf('@');
        if (separator <= 0 || separator == email.Length - 1 || email.IndexOf('@', separator + 1) >= 0)
        {
            throw new ArgumentException("Email must contain a single '@' with non-empty local part and domain.", nameof(email));
        }

        return (email[..separator], email[(separator + 1)..]);
    }
}
