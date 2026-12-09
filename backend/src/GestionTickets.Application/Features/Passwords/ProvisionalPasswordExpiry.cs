namespace GestionTickets.Application.Features.Passwords;

public static class ProvisionalPasswordExpiry
{
    public static DateTimeOffset Calculate(DateTimeOffset issuedAt, PasswordPolicyOptions? options = null)
    {
        var hours = (options ?? new PasswordPolicyOptions()).Normalize().ProvisionalPasswordExpiryHours;
        return issuedAt.AddHours(hours);
    }

    public static bool IsExpired(DateTimeOffset expiresAt, DateTimeOffset now) => expiresAt <= now;
}
