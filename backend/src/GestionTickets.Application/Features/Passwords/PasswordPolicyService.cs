using System.Text.Json;
using GestionTickets.Application.Abstractions;
using GestionTickets.Domain.Enums;

namespace GestionTickets.Application.Features.Passwords;

public interface IPasswordPolicyService
{
    Task<PasswordPolicyOptions> GetOptionsAsync(CancellationToken cancellationToken = default);

    Task<PasswordPolicyValidationResult> ValidateAsync(
        string? password,
        CancellationToken cancellationToken = default);

    PasswordPolicyValidationResult Validate(string? password, PasswordPolicyOptions? options = null);
}

public sealed class PasswordPolicyService(ISystemSettingReader settings) : IPasswordPolicyService
{
    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "123456789012",
        "password",
        "password123",
        "contraseña",
        "contraseña123",
        "administrador",
        "admin1234",
        "qwerty123456",
        "letmein12345",
        "welcome12345"
    };

    public async Task<PasswordPolicyOptions> GetOptionsAsync(CancellationToken cancellationToken = default)
    {
        var value = await settings.GetValueAsync(SettingKey.PASSWORD_POLICY, cancellationToken);

        if (string.IsNullOrWhiteSpace(value))
        {
            return new PasswordPolicyOptions();
        }

        try
        {
            var options = JsonSerializer.Deserialize<PasswordPolicyOptions>(value);
            return options is null ? new PasswordPolicyOptions() : options.Normalize();
        }
        catch (JsonException)
        {
            return new PasswordPolicyOptions();
        }
        catch (NotSupportedException)
        {
            return new PasswordPolicyOptions();
        }
    }

    public async Task<PasswordPolicyValidationResult> ValidateAsync(
        string? password,
        CancellationToken cancellationToken = default)
    {
        var options = await GetOptionsAsync(cancellationToken);
        return Validate(password, options);
    }

    public PasswordPolicyValidationResult Validate(string? password, PasswordPolicyOptions? options = null)
    {
        var effective = (options ?? new PasswordPolicyOptions()).Normalize();
        var errors = new List<string>();

        if (string.IsNullOrEmpty(password))
        {
            return PasswordPolicyValidationResult.Failure("PASSWORD_REQUIRED");
        }

        if (password.Length < effective.MinLength)
        {
            errors.Add("PASSWORD_TOO_SHORT");
        }

        if (password.Length > effective.MaxLength)
        {
            errors.Add("PASSWORD_TOO_LONG");
        }

        if (effective.RequireUppercase && !password.Any(char.IsUpper))
        {
            errors.Add("PASSWORD_UPPERCASE_REQUIRED");
        }

        if (effective.RequireDigit && !password.Any(char.IsDigit))
        {
            errors.Add("PASSWORD_DIGIT_REQUIRED");
        }

        if (effective.RequireSymbol && !password.Any(IsSymbol))
        {
            errors.Add("PASSWORD_SYMBOL_REQUIRED");
        }

        if (effective.BlockCommonPasswords && CommonPasswords.Contains(password))
        {
            errors.Add("PASSWORD_COMMON");
        }

        return errors.Count == 0
            ? PasswordPolicyValidationResult.Success()
            : PasswordPolicyValidationResult.Failure([.. errors]);
    }

    private static bool IsSymbol(char value) => !char.IsLetterOrDigit(value) && !char.IsWhiteSpace(value);
}
