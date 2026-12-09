namespace GestionTickets.Application.Features.Passwords;

public sealed record PasswordPolicyValidationResult(
    bool IsValid,
    IReadOnlyList<string> Errors)
{
    public static PasswordPolicyValidationResult Success() => new(true, []);

    public static PasswordPolicyValidationResult Failure(params string[] errors) => new(false, errors);
}
