using System.Text.Json;

namespace GestionTickets.Application.Features.Passwords;

public sealed class PasswordPolicyOptions
{
    public int MinLength { get; set; } = 12;

    public int MaxLength { get; set; } = 64;

    public bool RequireUppercase { get; set; }

    public bool RequireDigit { get; set; }

    public bool RequireSymbol { get; set; }

    public bool BlockCommonPasswords { get; set; } = true;

    public int RotationDays { get; set; }

    public int ProvisionalPasswordExpiryHours { get; set; } = 72;

    public static string DefaultJson => JsonSerializer.Serialize(new PasswordPolicyOptions());

    public PasswordPolicyOptions Normalize()
    {
        MinLength = Math.Clamp(MinLength, 1, 64);
        MaxLength = Math.Clamp(MaxLength, MinLength, 64);
        ProvisionalPasswordExpiryHours = Math.Max(ProvisionalPasswordExpiryHours, 1);
        RotationDays = Math.Max(RotationDays, 0);
        return this;
    }
}
