using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestionTickets.Infrastructure.Persistence;

public sealed class GestionTicketsDbContext(DbContextOptions<GestionTicketsDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<UserAreaMembership> UserAreaMemberships => Set<UserAreaMembership>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<Direction> Directions => Set<Direction>();

    public DbSet<Area> Areas => Set<Area>();

    public DbSet<Ticket> Tickets => Set<Ticket>();

    public DbSet<TicketClosure> TicketClosures => Set<TicketClosure>();

    public DbSet<TicketReceipt> TicketReceipts => Set<TicketReceipt>();

    public DbSet<TicketTimelineEntry> TicketTimelineEntries => Set<TicketTimelineEntry>();

    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();

    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder
            .HasSequence<long>("ticket_number_seq")
            .StartsAt(1)
            .IncrementsBy(1);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GestionTicketsDbContext).Assembly);
    }
}
