using GestionTickets.Application.Abstractions;
using GestionTickets.Application.Features.Auth;
using GestionTickets.Application.Features.Passwords;
using GestionTickets.Domain.Entities;
using GestionTickets.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace GestionTickets.Application.Tests;

public sealed class LoginServiceTests
{
    [Fact]
    public async Task Unknown_identifier_runs_dummy_password_verification()
    {
        var fixture = new LoginFixture(account: null);

        var result = await fixture.Service.LoginAsync(
            "missing",
            "Incorrecta123!",
            "10.0.0.1",
            "test-agent");

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Equal(0, fixture.Passwords.VerifyCalls);
        Assert.Equal(1, fixture.Passwords.DummyVerifyCalls);
        Assert.Contains(
            fixture.Events.Records,
            record => record.Type == SecurityEventType.LOGIN_FAILURE);
    }

    [Fact]
    public async Task Inactive_user_runs_dummy_password_verification()
    {
        var fixture = new LoginFixture(CreateAccount(status: UserStatus.INACTIVE));

        var result = await fixture.Service.LoginAsync(
            "user",
            "Incorrecta123!",
            "10.0.0.1",
            "test-agent");

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Equal(0, fixture.Passwords.VerifyCalls);
        Assert.Equal(1, fixture.Passwords.DummyVerifyCalls);
    }

    [Fact]
    public async Task User_without_active_membership_runs_dummy_password_verification()
    {
        var fixture = new LoginFixture(CreateAccount(activeMembership: false));

        var result = await fixture.Service.LoginAsync(
            "user",
            "Incorrecta123!",
            "10.0.0.1",
            "test-agent");

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Equal(0, fixture.Passwords.VerifyCalls);
        Assert.Equal(1, fixture.Passwords.DummyVerifyCalls);
    }

    [Fact]
    public async Task User_without_password_hash_runs_dummy_password_verification()
    {
        var fixture = new LoginFixture(CreateAccount(passwordHash: null));

        var result = await fixture.Service.LoginAsync(
            "user",
            "Incorrecta123!",
            "10.0.0.1",
            "test-agent");

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Equal(0, fixture.Passwords.VerifyCalls);
        Assert.Equal(1, fixture.Passwords.DummyVerifyCalls);
    }

    [Fact]
    public async Task Expired_provisional_password_runs_dummy_password_verification()
    {
        var fixture = new LoginFixture(CreateAccount(
            passwordMustChange: true,
            provisionalExpiresAt: DateTimeOffset.UtcNow.AddMinutes(-1)));

        var result = await fixture.Service.LoginAsync(
            "user",
            "Incorrecta123!",
            "10.0.0.1",
            "test-agent");

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Equal(0, fixture.Passwords.VerifyCalls);
        Assert.Equal(1, fixture.Passwords.DummyVerifyCalls);
    }

    [Fact]
    public async Task Valid_credentials_run_real_password_verification()
    {
        var account = CreateAccount();
        var fixture = new LoginFixture(account);
        fixture.Passwords.VerifyResult = PasswordVerificationResult.Success;

        var result = await fixture.Service.LoginAsync(
            " USER ",
            "UnaContraseñaLarga123!",
            "10.0.0.1",
            "test-agent");

        Assert.Equal(LoginStatus.Success, result.Status);
        Assert.NotNull(result.User);
        Assert.Equal(1, fixture.Passwords.VerifyCalls);
        Assert.Equal(0, fixture.Passwords.DummyVerifyCalls);
    }

    [Fact]
    public async Task Wrong_password_runs_real_password_verification_and_records_failure()
    {
        var fixture = new LoginFixture(CreateAccount());
        fixture.Passwords.VerifyResult = PasswordVerificationResult.Failed;

        var result = await fixture.Service.LoginAsync(
            "user",
            "Incorrecta123!",
            "10.0.0.1",
            "test-agent");

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Equal(1, fixture.Passwords.VerifyCalls);
        Assert.Equal(0, fixture.Passwords.DummyVerifyCalls);
        Assert.Contains(
            fixture.Events.Records,
            record => record.Type == SecurityEventType.LOGIN_FAILURE);
    }

    [Fact]
    public async Task Blocked_ip_attempt_returns_rate_limited_without_recording_identifier()
    {
        var fixture = new LoginFixture(CreateAccount());
        fixture.Passwords.VerifyResult = PasswordVerificationResult.Failed;
        fixture.Attempts.RecordHandler = scope => scope == LoginAttemptScope.IP
            ? new AttemptResult(true, TimeSpan.FromMinutes(2))
            : new AttemptResult(false, TimeSpan.Zero);

        var result = await fixture.Service.LoginAsync(
            "user",
            "Incorrecta123!",
            "10.0.0.1",
            "test-agent");

        Assert.Equal(LoginStatus.RateLimited, result.Status);
        Assert.Equal(TimeSpan.FromMinutes(2), result.RetryAfter);
        Assert.Contains(
            fixture.Events.Records,
            record => record.Type == SecurityEventType.RATE_LIMITED);
        Assert.DoesNotContain(
            fixture.Events.Records,
            record => record.Type == SecurityEventType.LOGIN_FAILURE);
        Assert.DoesNotContain(
            fixture.Attempts.Records,
            record => record.Scope == LoginAttemptScope.IDENTIFIER);
    }

    [Fact]
    public async Task Blocked_identifier_attempt_returns_rate_limited_with_account_locked_event()
    {
        var fixture = new LoginFixture(CreateAccount());
        fixture.Passwords.VerifyResult = PasswordVerificationResult.Failed;
        fixture.Attempts.RecordHandler = scope => scope == LoginAttemptScope.IDENTIFIER
            ? new AttemptResult(true, TimeSpan.FromMinutes(3))
            : new AttemptResult(false, TimeSpan.Zero);

        var result = await fixture.Service.LoginAsync(
            "user",
            "Incorrecta123!",
            "10.0.0.1",
            "test-agent");

        Assert.Equal(LoginStatus.RateLimited, result.Status);
        Assert.Equal(TimeSpan.FromMinutes(3), result.RetryAfter);
        Assert.Contains(
            fixture.Events.Records,
            record => record.Type == SecurityEventType.ACCOUNT_LOCKED);
        Assert.DoesNotContain(
            fixture.Events.Records,
            record => record.Type == SecurityEventType.LOGIN_FAILURE);
        Assert.Contains(
            fixture.Attempts.Records,
            record => record.Scope == LoginAttemptScope.IP);
        Assert.Contains(
            fixture.Attempts.Records,
            record => record.Scope == LoginAttemptScope.IDENTIFIER);
    }

    [Fact]
    public async Task Success_rehash_needed_is_valid_and_persists_upgraded_hash()
    {
        var account = CreateAccount();
        var fixture = new LoginFixture(account);
        fixture.Passwords.VerifyResult = PasswordVerificationResult.SuccessRehashNeeded;
        fixture.Passwords.ReplacementHash = "rehashed-hash";

        var result = await fixture.Service.LoginAsync(
            "user",
            "UnaContraseñaLarga123!",
            "10.0.0.1",
            "test-agent");

        Assert.Equal(LoginStatus.Success, result.Status);
        Assert.Equal(1, fixture.Passwords.VerifyCalls);
        Assert.Equal(0, fixture.Passwords.DummyVerifyCalls);
        Assert.Equal(
            (account.Id, "stored-hash", "rehashed-hash"),
            fixture.Accounts.UpdateCall);
        Assert.DoesNotContain(
            fixture.Events.Records,
            record => record.Type == SecurityEventType.LOGIN_FAILURE);
    }

    [Fact]
    public async Task Completing_successful_login_records_event_and_resets_attempts()
    {
        var account = CreateAccount();
        var fixture = new LoginFixture(account);

        var identity = await fixture.Service.CompleteSuccessfulLoginAsync(
            account.Id,
            " SUPERUSER ",
            " 10.0.0.1 ",
            "test-agent");

        Assert.NotNull(identity);
        Assert.Equal(1, fixture.Accounts.RecordSuccessfulLoginCalls);
        Assert.Equal(2, fixture.Attempts.Resets.Count);
        var success = fixture.Events.Records.Single(
            record => record.Type == SecurityEventType.LOGIN_SUCCESS);
        Assert.True(success.Success);
        Assert.Equal("superuser", success.Identifier);
        Assert.Equal("10.0.0.1", success.IpAddress);
    }

    private static UserAccount CreateAccount(
        UserStatus status = UserStatus.ACTIVE,
        string? passwordHash = "stored-hash",
        bool activeMembership = true,
        bool passwordMustChange = false,
        DateTimeOffset? provisionalExpiresAt = null)
    {
        MembershipInfo[] memberships = activeMembership
            ?
            [
                new MembershipInfo(
                    Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    "AREA",
                    Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    "AGENT",
                    true)
            ]
            : [];

        return new UserAccount(
            Guid.Parse("33333333-3333-3333-3333-333333333333"),
            "user",
            "user@organizacion",
            status,
            passwordHash,
            passwordMustChange,
            provisionalExpiresAt,
            1,
            1,
            memberships,
            []);
    }

    private sealed class LoginFixture
    {
        public LoginFixture(UserAccount? account)
        {
            Accounts.Account = account;
            Service = new LoginService(Accounts, Passwords, Attempts, Events);
        }

        public FakeAccountRepository Accounts { get; } = new();

        public FakePasswordHashService Passwords { get; } = new();

        public FakeLoginAttemptService Attempts { get; } = new();

        public FakeSecurityEventService Events { get; } = new();

        public LoginService Service { get; }
    }

    private sealed class FakeAccountRepository : IUserAccountRepository
    {
        public UserAccount? Account { get; set; }

        public (Guid UserId, string CurrentHash, string NewHash)? UpdateCall { get; private set; }

        public int RecordSuccessfulLoginCalls { get; private set; }

        public Task<UserAccount?> FindByIdentifierAsync(
            string identifier,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Account);

        public Task RecordSuccessfulLoginAsync(
            Guid userId,
            DateTimeOffset occurredAt,
            CancellationToken cancellationToken = default)
        {
            RecordSuccessfulLoginCalls++;
            return Task.CompletedTask;
        }

        public Task UpdatePasswordHashAsync(
            Guid userId,
            string currentHash,
            string newHash,
            CancellationToken cancellationToken = default)
        {
            UpdateCall = (userId, currentHash, newHash);
            return Task.CompletedTask;
        }

        public Task<UserIdentity?> GetIdentityAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            if (Account is null)
            {
                return Task.FromResult<UserIdentity?>(null);
            }

            return Task.FromResult<UserIdentity?>(new UserIdentity(
                Account.Id,
                "LEGAJO",
                Account.Username,
                Account.Email,
                "Nombre",
                "Apellido",
                null,
                Account.PasswordMustChange,
                Account.MembershipVersion,
                Account.Memberships,
                Account.Permissions));
        }
    }

    private sealed class FakePasswordHashService : IPasswordHashService
    {
        public PasswordVerificationResult VerifyResult { get; set; } = PasswordVerificationResult.Failed;

        public string ReplacementHash { get; set; } = "replacement-hash";

        public int VerifyCalls { get; private set; }

        public int DummyVerifyCalls { get; private set; }

        public string Hash(string password, User user) => ReplacementHash;

        public PasswordVerificationResult Verify(User user, string password)
        {
            VerifyCalls++;
            return VerifyResult;
        }

        public void VerifyDummyHash(string password)
        {
            DummyVerifyCalls++;
        }
    }

    private sealed class FakeLoginAttemptService : ILoginAttemptService
    {
        public List<(LoginAttemptScope Scope, string Key)> Resets { get; } = [];

        public List<(LoginAttemptScope Scope, string Key)> Records { get; } = [];

        public Func<LoginAttemptScope, AttemptResult> RecordHandler { get; set; } =
            _ => new AttemptResult(false, TimeSpan.Zero);

        public Task<AttemptResult> CheckAsync(
            LoginAttemptScope scope,
            string key,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new AttemptResult(false, TimeSpan.Zero));

        public Task<AttemptResult> RecordAsync(
            LoginAttemptScope scope,
            string key,
            CancellationToken cancellationToken = default)
        {
            Records.Add((scope, key));
            return Task.FromResult(RecordHandler(scope));
        }

        public Task ResetAsync(
            LoginAttemptScope scope,
            string key,
            CancellationToken cancellationToken = default)
        {
            Resets.Add((scope, key));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSecurityEventService : ISecurityEventService
    {
        public List<SecurityEventRecord> Records { get; } = [];

        public Task RecordAsync(
            SecurityEventType eventType,
            bool success,
            Guid? userId = null,
            string? identifier = null,
            string? ipAddress = null,
            string? userAgent = null,
            CancellationToken cancellationToken = default)
        {
            Records.Add(new SecurityEventRecord(eventType, success, userId, identifier, ipAddress));
            return Task.CompletedTask;
        }
    }

    private sealed record SecurityEventRecord(
        SecurityEventType Type,
        bool Success,
        Guid? UserId,
        string? Identifier,
        string? IpAddress);
}
