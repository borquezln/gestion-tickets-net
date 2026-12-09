using GestionTickets.Application.Abstractions;
using GestionTickets.Application.Features.Passwords;
using GestionTickets.Application.Features.Users;
using GestionTickets.Domain.Entities;
using GestionTickets.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GestionTickets.Application.Tests;

public sealed class PasswordAndIdentityTests
{
    [Fact]
    public void Password_policy_defaults_follow_NIST_guidance()
    {
        var options = new PasswordPolicyOptions();

        Assert.Equal(12, options.MinLength);
        Assert.Equal(64, options.MaxLength);
        Assert.False(options.RequireUppercase);
        Assert.False(options.RequireDigit);
        Assert.False(options.RequireSymbol);
        Assert.True(options.BlockCommonPasswords);
        Assert.Equal(0, options.RotationDays);
        Assert.Equal(72, options.ProvisionalPasswordExpiryHours);
    }

    [Fact]
    public void Password_policy_normalization_keeps_lengths_within_one_and_64()
    {
        var high = new PasswordPolicyOptions { MinLength = 100, MaxLength = 200 }.Normalize();
        Assert.Equal(64, high.MinLength);
        Assert.Equal(64, high.MaxLength);

        var inverted = new PasswordPolicyOptions { MinLength = 20, MaxLength = 10 }.Normalize();
        Assert.Equal(20, inverted.MinLength);
        Assert.Equal(20, inverted.MaxLength);

        var negative = new PasswordPolicyOptions { MinLength = -5, MaxLength = -1 }.Normalize();
        Assert.Equal(1, negative.MinLength);
        Assert.Equal(1, negative.MaxLength);

        var within = new PasswordPolicyOptions { MinLength = 12, MaxLength = 40 }.Normalize();
        Assert.Equal(12, within.MinLength);
        Assert.Equal(40, within.MaxLength);
    }

    [Fact]
    public void Password_policy_accepts_twelve_characters_without_composition()
    {
        var service = new PasswordPolicyService(new FakeSettingReader());

        var result = service.Validate("abcdefghijkl");

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Password_policy_rejects_short_long_and_common_passwords()
    {
        var service = new PasswordPolicyService(new FakeSettingReader());

        Assert.Contains("PASSWORD_TOO_SHORT", service.Validate("short").Errors);
        Assert.Contains("PASSWORD_TOO_LONG", service.Validate(new string('a', 65)).Errors);
        Assert.Contains("PASSWORD_COMMON", service.Validate("password").Errors);
    }

    [Fact]
    public void Password_policy_honors_composition_toggles()
    {
        var options = new PasswordPolicyOptions
        {
            RequireUppercase = true,
            RequireDigit = true,
            RequireSymbol = true,
            BlockCommonPasswords = false
        };
        var service = new PasswordPolicyService(new FakeSettingReader());

        var result = service.Validate("Abcdefghij1!", options);

        Assert.True(result.IsValid);
        Assert.Contains("PASSWORD_UPPERCASE_REQUIRED", service.Validate("abcdefghij1!", options).Errors);
        Assert.Contains("PASSWORD_DIGIT_REQUIRED", service.Validate("Abcdefghijk!", options).Errors);
        Assert.Contains("PASSWORD_SYMBOL_REQUIRED", service.Validate("Abcdefghij1", options).Errors);
    }

    [Fact]
    public async Task Password_policy_falls_back_when_setting_is_missing_or_invalid()
    {
        var service = new PasswordPolicyService(new FakeSettingReader
        {
            Values = { [SettingKey.PASSWORD_POLICY] = "not-json" }
        });

        var options = await service.GetOptionsAsync();

        Assert.Equal(12, options.MinLength);
        Assert.Equal(72, options.ProvisionalPasswordExpiryHours);
    }

    [Fact]
    public void User_identity_rules_derive_username_and_validate_domain()
    {
        var rules = new UserIdentityRules(new FakeSettingReader());

        Assert.Equal("juan", rules.DeriveUsername("juan@organizacion"));
        Assert.True(rules.IsEmailAllowed("juan@ORGANIZACION", ["organizacion"]));
        Assert.False(rules.IsEmailAllowed("juan@externo.com", ["organizacion"]));
        Assert.Throws<ArgumentException>(() => rules.DeriveUsername("sin-dominio"));
    }

    [Fact]
    public async Task User_identity_rules_read_allowed_domains_from_settings()
    {
        var rules = new UserIdentityRules(new FakeSettingReader
        {
            Values = { [SettingKey.EMAIL_DOMAINS] = "organizacion, empresa.com" }
        });

        Assert.True(await rules.IsEmailAllowedAsync("ana@empresa.com"));
        Assert.False(await rules.IsEmailAllowedAsync("ana@otro.com"));
    }

    [Fact]
    public void Provisional_password_is_twelve_characters_and_random()
    {
        var generator = new ProvisionalPasswordGenerator();

        var passwords = Enumerable.Range(0, 100).Select(_ => generator.Generate()).ToArray();

        Assert.All(passwords, password => Assert.Equal(12, password.Length));
        Assert.Equal(passwords.Length, passwords.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Provisional_password_expiry_defaults_to_seventy_two_hours()
    {
        var issuedAt = DateTimeOffset.Parse("2026-01-01T00:00:00Z");

        var expiresAt = ProvisionalPasswordExpiry.Calculate(issuedAt);

        Assert.Equal(issuedAt.AddHours(72), expiresAt);
        Assert.True(ProvisionalPasswordExpiry.IsExpired(expiresAt, expiresAt.AddSeconds(1)));
    }

    [Fact]
    public void Password_hash_is_verifiable_and_uses_PBKDF2()
    {
        var service = new PasswordHashService();
        var user = new User();

        var hash = service.Hash("UnaContraseñaLarga123!", user);
        user.PasswordHash = hash;

        Assert.True(hash.Length > 20);
        Assert.Equal(PasswordVerificationResult.Success, service.Verify(user, "UnaContraseñaLarga123!"));
        Assert.Equal(PasswordVerificationResult.Failed, service.Verify(user, "Incorrecta123!"));
    }

    [Fact]
    public void Password_hash_with_old_iteration_count_requires_rehash()
    {
        var oldHasher = new PasswordHasher<User>(Options.Create(new PasswordHasherOptions
        {
            CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3,
            IterationCount = 1_000
        }));
        var user = new User
        {
            PasswordHash = oldHasher.HashPassword(new User(), "UnaContraseñaLarga123!")
        };

        var service = new PasswordHashService();

        Assert.Equal(
            PasswordVerificationResult.SuccessRehashNeeded,
            service.Verify(user, "UnaContraseñaLarga123!"));
        Assert.Equal(
            PasswordVerificationResult.Failed,
            service.Verify(user, "Incorrecta123!"));
    }

    private sealed class FakeSettingReader : ISystemSettingReader
    {
        public Dictionary<SettingKey, string> Values { get; } = [];

        public Task<string?> GetValueAsync(SettingKey key, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(Values.TryGetValue(key, out var value) ? value : null);
        }
    }
}
