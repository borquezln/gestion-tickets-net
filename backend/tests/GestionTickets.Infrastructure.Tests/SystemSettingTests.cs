using GestionTickets.Application.Abstractions;
using GestionTickets.Application.Features.Passwords;
using GestionTickets.Domain.Enums;
using GestionTickets.Infrastructure.DependencyInjection;
using GestionTickets.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTickets.Infrastructure.Tests;

public sealed class SystemSettingTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture = fixture;

    [Fact]
    public async Task Seed_includes_password_policy_and_email_domains()
    {
        await using var db = _fixture.CreateContext();

        Assert.Equal(3, await db.SystemSettings.CountAsync());

        var policy = await db.SystemSettings.SingleAsync(item => item.Key == SettingKey.PASSWORD_POLICY);
        Assert.Equal(12, System.Text.Json.JsonDocument.Parse(policy.Value)
            .RootElement.GetProperty("MinLength").GetInt32());
        Assert.Equal(72, System.Text.Json.JsonDocument.Parse(policy.Value)
            .RootElement.GetProperty("ProvisionalPasswordExpiryHours").GetInt32());

        var domains = await db.SystemSettings.SingleAsync(item => item.Key == SettingKey.EMAIL_DOMAINS);
        Assert.Contains("organizacion", domains.Value);
    }

    [Fact]
    public async Task System_setting_writer_updates_version_and_writes_audit()
    {
        using var provider = BuildServiceProvider();
        using var scope = provider.CreateScope();

        var writer = scope.ServiceProvider.GetRequiredService<ISystemSettingWriter>();

        await using (var db = _fixture.CreateContext())
        {
            var setting = await db.SystemSettings.SingleAsync(item => item.Key == SettingKey.EMAIL_DOMAINS);
            await writer.UpdateAsync(SettingKey.EMAIL_DOMAINS, "organizacion, empresa.com", setting.Version, SeedData.SuperuserId);
        }

        await using (var db = _fixture.CreateContext())
        {
            var setting = await db.SystemSettings.SingleAsync(item => item.Key == SettingKey.EMAIL_DOMAINS);
            Assert.Equal("organizacion, empresa.com", setting.Value);
            Assert.Equal(2, setting.Version);
            Assert.True(await db.AuditEntries.AnyAsync(item =>
                item.Action == AuditAction.SETTING_CHANGE && item.EntityType == "SystemSetting"));
        }
    }

    [Fact]
    public async Task System_setting_writer_rejects_stale_version()
    {
        using var provider = BuildServiceProvider();
        using var scope = provider.CreateScope();

        var writer = scope.ServiceProvider.GetRequiredService<ISystemSettingWriter>();

        await Assert.ThrowsAsync<SystemSettingVersionConflictException>(() =>
            writer.UpdateAsync(SettingKey.PASSWORD_POLICY, "{}", 99, SeedData.SuperuserId));
    }

    [Fact]
    public async Task Superuser_bootstrap_is_idempotent_and_persists_provisional_credential()
    {
        await ResetSuperuserCredentialAsync();
        using var provider = BuildServiceProvider();

        string hash;
        DateTimeOffset? expiresAt;

        using (var scope = provider.CreateScope())
        {
            var bootstrap = scope.ServiceProvider.GetRequiredService<ISuperuserBootstrapService>();
            var result = await bootstrap.BootstrapAsync();

            Assert.True(result.CredentialGenerated);
            Assert.NotNull(result.ProvisionalPassword);
            Assert.Equal(12, result.ProvisionalPassword.Length);
        }

        await using (var db = _fixture.CreateContext())
        {
            var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
            Assert.NotNull(user.PasswordHash);
            Assert.NotNull(user.PasswordSetAt);
            Assert.True(user.PasswordMustChange);
            Assert.NotNull(user.ProvisionalPasswordExpiresAt);

            hash = user.PasswordHash;
            expiresAt = user.ProvisionalPasswordExpiresAt;
        }

        using (var scope = provider.CreateScope())
        {
            var bootstrap = scope.ServiceProvider.GetRequiredService<ISuperuserBootstrapService>();
            var result = await bootstrap.BootstrapAsync();

            Assert.False(result.CredentialGenerated);
            Assert.Null(result.ProvisionalPassword);
        }

        await using (var db = _fixture.CreateContext())
        {
            var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
            Assert.Equal(hash, user.PasswordHash);
            Assert.Equal(expiresAt, user.ProvisionalPasswordExpiresAt);
        }
    }

    [Fact]
    public async Task Provisional_credential_can_be_verified_with_the_password_hash_service()
    {
        await ResetSuperuserCredentialAsync();
        using var provider = BuildServiceProvider();

        using var scope = provider.CreateScope();
        var bootstrap = scope.ServiceProvider.GetRequiredService<ISuperuserBootstrapService>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();

        var result = await bootstrap.BootstrapAsync();
        Assert.NotNull(result.ProvisionalPassword);

        await using var db = _fixture.CreateContext();
        var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);

        Assert.Equal(PasswordVerificationResult.Success, hasher.Verify(user, result.ProvisionalPassword));
    }

    private async Task ResetSuperuserCredentialAsync()
    {
        await using var db = _fixture.CreateContext();
        var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);

        user.PasswordHash = null;
        user.PasswordSetAt = null;
        user.PasswordMustChange = false;
        user.ProvisionalPasswordExpiresAt = null;

        await db.SaveChangesAsync();
    }

    private ServiceProvider BuildServiceProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _fixture.ConnectionString
            })
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }
}
