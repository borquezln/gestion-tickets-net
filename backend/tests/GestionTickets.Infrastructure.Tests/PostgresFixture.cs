using GestionTickets.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace GestionTickets.Infrastructure.Tests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18")
        .WithDatabase("gestion_tickets_test")
        .WithUsername("gestion_tickets")
        .WithPassword("gestion_tickets")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public GestionTicketsDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<GestionTicketsDbContext>()
            .UseNpgsql(ConnectionString, npgsql =>
                npgsql.MigrationsAssembly(
                    typeof(GestionTicketsDbContext).Assembly.GetName().Name!))
            .Options;

        return new GestionTicketsDbContext(options);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}
