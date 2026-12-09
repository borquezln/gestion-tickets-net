using GestionTickets.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GestionTickets.Application.Features.Passwords;

public interface IPasswordHashService
{
    string Hash(string password, User user);

    PasswordVerificationResult Verify(User user, string password);

    void VerifyDummyHash(string password);
}

public sealed class PasswordHashService : IPasswordHashService
{
    private const int IterationCount = 600_000;
    private const string DummyPassword = "not-a-real-password";

    private static readonly string DummyHash = CreateDummyHash();

    private readonly PasswordHasher<User> _hasher;

    public PasswordHashService()
    {
        _hasher = new PasswordHasher<User>(CreateOptions());
    }

    public string Hash(string password, User user) => _hasher.HashPassword(user, password);

    public PasswordVerificationResult Verify(User user, string password)
    {
        if (string.IsNullOrEmpty(user.PasswordHash))
        {
            return PasswordVerificationResult.Failed;
        }

        return _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
    }

    public void VerifyDummyHash(string password)
    {
        _ = _hasher.VerifyHashedPassword(new User(), DummyHash, password);
    }

    private static IOptions<PasswordHasherOptions> CreateOptions() =>
        Options.Create(new PasswordHasherOptions
        {
            CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
            IterationCount = IterationCount
        });

    private static string CreateDummyHash()
    {
        var hasher = new PasswordHasher<User>(CreateOptions());
        return hasher.HashPassword(new User(), DummyPassword);
    }
}
