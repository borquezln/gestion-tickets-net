using GestionTickets.Application.Features.Passwords;
using GestionTickets.Infrastructure.DependencyInjection;
using GestionTickets.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTickets.Infrastructure.Tests;

public sealed class SuperuserBootstrapConcurrencyTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture = fixture;

    [Fact]
    public async Task Concurrent_bootstrap_generates_and_delivers_exactly_one_credential()
    {
        await ResetSuperuserCredentialAsync();
        var delivery = new RecordingDelivery();
        using var provider = BuildServiceProvider(delivery);

        var results = await Task.WhenAll(
            BootstrapAsync(provider),
            BootstrapAsync(provider));

        var winners = results.Where(result => result.CredentialGenerated).ToArray();
        Assert.Single(winners);
        Assert.NotNull(winners[0].ProvisionalPassword);
        Assert.Single(delivery.Passwords);
        Assert.Equal(winners[0].ProvisionalPassword, delivery.Passwords.Single());

        using var scope = provider.CreateScope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();

        await using var db = _fixture.CreateContext();
        var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);

        Assert.NotNull(user.PasswordHash);
        Assert.True(user.PasswordMustChange);
        Assert.NotNull(user.ProvisionalPasswordExpiresAt);
        Assert.Equal(
            PasswordVerificationResult.Success,
            hasher.Verify(user, winners[0].ProvisionalPassword!));
    }

    [Fact]
    public async Task Repeated_bootstrap_does_not_regenerate_or_redeliver_the_credential()
    {
        await ResetSuperuserCredentialAsync();
        var delivery = new RecordingDelivery();
        using var provider = BuildServiceProvider(delivery);

        var first = await BootstrapAsync(provider);
        Assert.True(first.CredentialGenerated);

        string hash;
        DateTimeOffset? expiresAt;

        await using (var db = _fixture.CreateContext())
        {
            var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
            hash = user.PasswordHash!;
            expiresAt = user.ProvisionalPasswordExpiresAt;
        }

        var second = await BootstrapAsync(provider);

        Assert.False(second.CredentialGenerated);
        Assert.Null(second.ProvisionalPassword);
        Assert.Single(delivery.Passwords);

        await using (var db = _fixture.CreateContext())
        {
            var user = await db.Users.SingleAsync(item => item.Id == SeedData.SuperuserId);
            Assert.Equal(hash, user.PasswordHash);
            Assert.Equal(expiresAt, user.ProvisionalPasswordExpiresAt);
        }
    }

    private static async Task<SuperuserBootstrapResult> BootstrapAsync(ServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var bootstrap = scope.ServiceProvider.GetRequiredService<ISuperuserBootstrapService>();
        return await bootstrap.BootstrapAsync();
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

    private ServiceProvider BuildServiceProvider(IProvisionalCredentialDelivery delivery)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _fixture.ConnectionString
            })
            .Build();

        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);
        services.AddSingleton<IProvisionalCredentialDelivery>(delivery);
        return services.BuildServiceProvider();
    }

    private sealed class RecordingDelivery : IProvisionalCredentialDelivery
    {
        private readonly object _sync = new();

        public List<string> Passwords { get; } = [];

        public void Deliver(string password)
        {
            lock (_sync)
            {
                Passwords.Add(password);
            }
        }
    }
}
