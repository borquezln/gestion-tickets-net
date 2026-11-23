using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GestionTickets.Infrastructure.Persistence;

public sealed class GestionTicketsDbContextFactory : IDesignTimeDbContextFactory<GestionTicketsDbContext>
{
    public GestionTicketsDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("GESTION_TICKETS_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=gestion_tickets_dev";

        var optionsBuilder = new DbContextOptionsBuilder<GestionTicketsDbContext>();
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsAssembly(
                typeof(GestionTicketsDbContext).Assembly.GetName().Name!));

        return new GestionTicketsDbContext(optionsBuilder.Options);
    }
}
