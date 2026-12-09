using GestionTickets.Domain.Entities;
using GestionTickets.Domain.Enums;
using GestionTickets.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GestionTickets.Infrastructure.Tests;

public sealed class PersistenceIntegrationTests(PostgresFixture fixture)
    : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture = fixture;

    [Fact]
    public async Task Migration_creates_schema_and_seed()
    {
        await using var db = _fixture.CreateContext();

        var tables = await db.Database
            .SqlQueryRaw<string>(
                "SELECT table_name::text AS \"Value\" FROM information_schema.tables "
                + "WHERE table_schema = 'public' AND table_type = 'BASE TABLE'")
            .ToListAsync();

        Assert.Contains("users", tables);
        Assert.Contains("user_area_memberships", tables);
        Assert.Contains("roles", tables);
        Assert.Contains("permissions", tables);
        Assert.Contains("role_permissions", tables);
        Assert.Contains("directions", tables);
        Assert.Contains("areas", tables);
        Assert.Contains("tickets", tables);
        Assert.Contains("ticket_closures", tables);
        Assert.Contains("ticket_receipts", tables);
        Assert.Contains("ticket_timeline_entries", tables);
        Assert.Contains("audit_entries", tables);
        Assert.Contains("security_events", tables);
        Assert.Contains("system_settings", tables);

        Assert.Equal(4, await db.Roles.CountAsync());
        Assert.Equal(41, await db.Permissions.CountAsync());
        Assert.Equal(104, await db.RolePermissions.CountAsync());

        var roleManage = await db.Permissions.SingleAsync(permission => permission.Code == "P-ROLE_MANAGE");
        Assert.False(await db.RolePermissions.AnyAsync(rolePermission => rolePermission.PermissionId == roleManage.Id));

        var superuser = await db.Users.SingleAsync(user => user.Id == SeedData.SuperuserId);
        Assert.Equal("BOOTSTRAP-SUPERUSER", superuser.Legajo);
        Assert.Equal("superuser", superuser.Username);
        Assert.Equal("superuser@organizacion", superuser.Email);
        Assert.Null(superuser.PasswordHash);
        Assert.Null(superuser.PasswordSetAt);

        var membership = await db.UserAreaMemberships.SingleAsync(item => item.UserId == SeedData.SuperuserId);
        Assert.True(membership.IsActive);
        Assert.Equal(SeedData.AreaId, membership.AreaId);
        Assert.Equal(RoleCode.SUPERUSER, (await db.Roles.SingleAsync(role => role.Id == membership.RoleId)).Code);

        Assert.Equal(3, await db.SystemSettings.CountAsync());

        var setting = await db.SystemSettings.SingleAsync(item => item.Key == SettingKey.TIMEZONE);
        Assert.Equal("America/Argentina/Buenos_Aires", setting.Value);

        var sequenceCount = await db.Database
            .SqlQueryRaw<int>(
                "SELECT count(*)::int AS \"Value\" FROM information_schema.sequences "
                + "WHERE sequence_name = 'ticket_number_seq'")
            .SingleAsync();
        Assert.Equal(1, sequenceCount);
    }

    [Fact]
    public async Task User_identity_fields_are_unique_case_insensitively()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var user = CreateUser(suffix);

        await using (var db = _fixture.CreateContext())
        {
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        await AssertUniqueViolationAsync(
            CreateUser(Guid.NewGuid().ToString("N"), legajo: user.Legajo.ToUpperInvariant()));
        await AssertUniqueViolationAsync(
            CreateUser(Guid.NewGuid().ToString("N"), username: user.Username.ToUpperInvariant()));
        await AssertUniqueViolationAsync(
            CreateUser(Guid.NewGuid().ToString("N"), email: user.Email.ToUpperInvariant()));
    }

    [Fact]
    public async Task Username_case_variants_cannot_coexist()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var user = CreateUser(suffix, username: $"User-{suffix}");

        await using (var db = _fixture.CreateContext())
        {
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        await AssertUniqueViolationAsync(
            CreateUser(Guid.NewGuid().ToString("N"), username: user.Username.ToUpperInvariant()));
    }

    [Fact]
    public async Task Only_one_active_membership_is_allowed_per_user_and_area()
    {
        var user = CreateUser(Guid.NewGuid().ToString("N"));
        Guid roleId;

        await using (var db = _fixture.CreateContext())
        {
            db.Users.Add(user);
            roleId = (await db.Roles.SingleAsync(role => role.Code == RoleCode.AGENT)).Id;
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            db.UserAreaMemberships.Add(CreateMembership(user.Id, SeedData.AreaId, roleId));
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            db.UserAreaMemberships.Add(CreateMembership(user.Id, SeedData.AreaId, roleId));
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal("23505", Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        }

        await using (var db = _fixture.CreateContext())
        {
            var current = await db.UserAreaMemberships.SingleAsync(item => item.UserId == user.Id);
            current.IsActive = false;
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            db.UserAreaMemberships.Add(CreateMembership(user.Id, SeedData.AreaId, roleId));
            await db.SaveChangesAsync();
            Assert.Equal(2, await db.UserAreaMemberships.CountAsync(item => item.UserId == user.Id));
        }
    }

    [Fact]
    public async Task Direction_code_is_unique_among_active_records()
    {
        var code = $"DIR-{Guid.NewGuid():N}";
        var first = CreateDirection(code, isActive: true);

        await using (var db = _fixture.CreateContext())
        {
            db.Directions.Add(first);
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            db.Directions.Add(CreateDirection(code, isActive: true));
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal("23505", Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        }

        await using (var db = _fixture.CreateContext())
        {
            var current = await db.Directions.SingleAsync(direction => direction.Id == first.Id);
            current.IsActive = false;
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            db.Directions.Add(CreateDirection(code, isActive: true));
            await db.SaveChangesAsync();
            Assert.Equal(2, await db.Directions.CountAsync(direction => direction.Code == code));
        }
    }

    [Fact]
    public async Task Area_code_is_globally_unique()
    {
        var code = $"AREA-{Guid.NewGuid():N}";

        await using (var db = _fixture.CreateContext())
        {
            db.Areas.Add(CreateArea(code, isActive: true));
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            db.Areas.Add(CreateArea(code, isActive: false));
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal("23505", Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        }
    }

    [Fact]
    public async Task Ticket_closure_requires_solution_or_cancellation_reason()
    {
        var ticket = CreateTicket();

        await using (var db = _fixture.CreateContext())
        {
            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();
            Assert.True(ticket.TicketNumber > 0);
        }

        await using (var db = _fixture.CreateContext())
        {
            db.TicketClosures.Add(CreateClosure(ticket.Id, ClosureType.COMPLETED, solution: null, cancellationReason: null));
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal("23514", Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        }

        await using (var db = _fixture.CreateContext())
        {
            db.TicketClosures.Add(CreateClosure(ticket.Id, ClosureType.CANCELLED, solution: null, cancellationReason: null));
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal("23514", Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        }

        Guid closureId;

        await using (var db = _fixture.CreateContext())
        {
            var closure = CreateClosure(ticket.Id, ClosureType.COMPLETED, solution: "Resuelto", cancellationReason: null);
            db.TicketClosures.Add(closure);
            await db.SaveChangesAsync();
            closureId = closure.Id;
        }

        await using (var db = _fixture.CreateContext())
        {
            var current = await db.Tickets.SingleAsync(item => item.Id == ticket.Id);
            current.LastClosureId = closureId;
            current.Status = TicketStatus.COMPLETED;
            await db.SaveChangesAsync();
            Assert.Equal(closureId, current.LastClosureId);
        }
    }

    [Fact]
    public async Task Ticket_numbers_are_generated_by_the_sequence_and_unique()
    {
        var first = CreateTicket();
        var second = CreateTicket();

        await using (var db = _fixture.CreateContext())
        {
            db.Tickets.Add(first);
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            db.Tickets.Add(second);
            await db.SaveChangesAsync();
        }

        Assert.True(first.TicketNumber > 0);
        Assert.True(second.TicketNumber > first.TicketNumber);
        Assert.NotEqual(first.TicketNumber, second.TicketNumber);
    }

    [Fact]
    public async Task Expected_indexes_exist()
    {
        await using var db = _fixture.CreateContext();

        var indexes = await db.Database
            .SqlQueryRaw<string>(
                "SELECT indexname::text AS \"Value\" FROM pg_indexes WHERE schemaname = 'public'")
            .ToListAsync();

        Assert.Contains("uq_users_legajo_lower", indexes);
        Assert.Contains("uq_users_username_lower", indexes);
        Assert.Contains("uq_users_email_lower", indexes);
        Assert.Contains("uq_directions_code_active", indexes);
        Assert.Contains("uq_areas_code", indexes);
        Assert.Contains("uq_user_area_memberships_user_id_area_id_active", indexes);
        Assert.Contains("uq_tickets_ticket_number", indexes);
    }

    [Fact]
    public async Task Timeline_rejects_CLOSED_event_and_accepts_REOPENED()
    {
        var ticket = CreateTicket();

        await using (var db = _fixture.CreateContext())
        {
            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                db.Database.ExecuteSqlRawAsync(
                    "INSERT INTO ticket_timeline_entries "
                    + "(id, ticket_id, event_type, occurred_at, actor_user_id) "
                    + "VALUES ({0}, {1}, 'CLOSED', now(), {2})",
                    Guid.NewGuid(),
                    ticket.Id,
                    SeedData.SuperuserId));

            Assert.Equal("23514", exception.SqlState);
        }

        await using (var db = _fixture.CreateContext())
        {
            var rows = await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO ticket_timeline_entries "
                + "(id, ticket_id, event_type, occurred_at, actor_user_id) "
                + "VALUES ({0}, {1}, 'REOPENED', now(), {2})",
                Guid.NewGuid(),
                ticket.Id,
                SeedData.SuperuserId);

            Assert.Equal(1, rows);
        }
    }

    [Fact]
    public async Task System_setting_key_is_persisted_as_TIMEZONE()
    {
        await using var db = _fixture.CreateContext();

        var key = await db.Database
            .SqlQueryRaw<string>("SELECT key AS \"Value\" FROM system_settings WHERE key = 'TIMEZONE'")
            .SingleAsync();

        Assert.Equal("TIMEZONE", key);

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync(
                "INSERT INTO system_settings "
                + "(key, value, updated_at, updated_by_user_id, version) "
                + "VALUES ('timezone', 'UTC', now(), {0}, 1)",
                SeedData.SuperuserId));

        Assert.Equal("23514", exception.SqlState);
    }

    [Fact]
    public async Task Version_is_configured_as_concurrency_token()
    {
        var ticket = CreateTicket();

        await using (var db = _fixture.CreateContext())
        {
            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            var current = await db.Tickets.SingleAsync(item => item.Id == ticket.Id);
            current.Description = "updated";
            current.Version++;
            await db.SaveChangesAsync();
            Assert.Equal(2, current.Version);
        }

        ticket.Description = "stale update";

        await using (var db = _fixture.CreateContext())
        {
            db.Tickets.Attach(ticket);
            db.Entry(ticket).Property(item => item.Description).IsModified = true;

            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task Ticket_closure_reference_must_belong_to_same_ticket()
    {
        var first = CreateTicket();
        var second = CreateTicket();

        await using (var db = _fixture.CreateContext())
        {
            db.Tickets.AddRange(first, second);
            await db.SaveChangesAsync();
        }

        Guid closureId;

        await using (var db = _fixture.CreateContext())
        {
            var closure = CreateClosure(first.Id, ClosureType.COMPLETED, solution: "Resuelto", cancellationReason: null);
            db.TicketClosures.Add(closure);
            await db.SaveChangesAsync();
            closureId = closure.Id;
        }

        await using (var db = _fixture.CreateContext())
        {
            var current = await db.Tickets.SingleAsync(item => item.Id == second.Id);
            current.LastClosureId = closureId;

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            Assert.Equal("23503", Assert.IsType<PostgresException>(exception.InnerException).SqlState);
        }

        await using (var db = _fixture.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                db.Database.ExecuteSqlRawAsync(
                    "INSERT INTO ticket_timeline_entries "
                    + "(id, ticket_id, event_type, occurred_at, actor_user_id, ticket_closure_id) "
                    + "VALUES ({0}, {1}, 'CREATED', now(), {2}, {3})",
                    Guid.NewGuid(),
                    second.Id,
                    SeedData.SuperuserId,
                    closureId));

            Assert.Equal("23503", exception.SqlState);
        }
    }

    [Fact]
    public async Task Timeline_from_and_to_status_are_validated()
    {
        var ticket = CreateTicket();

        await using (var db = _fixture.CreateContext())
        {
            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();
        }

        await using (var db = _fixture.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                db.Database.ExecuteSqlRawAsync(
                    "INSERT INTO ticket_timeline_entries "
                    + "(id, ticket_id, event_type, occurred_at, actor_user_id, from_status) "
                    + "VALUES ({0}, {1}, 'CREATED', now(), {2}, 'INVALID')",
                    Guid.NewGuid(),
                    ticket.Id,
                    SeedData.SuperuserId));

            Assert.Equal("23514", exception.SqlState);
        }

        await using (var db = _fixture.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<PostgresException>(() =>
                db.Database.ExecuteSqlRawAsync(
                    "INSERT INTO ticket_timeline_entries "
                    + "(id, ticket_id, event_type, occurred_at, actor_user_id, to_status) "
                    + "VALUES ({0}, {1}, 'CREATED', now(), {2}, 'INVALID')",
                    Guid.NewGuid(),
                    ticket.Id,
                    SeedData.SuperuserId));

            Assert.Equal("23514", exception.SqlState);
        }

        await using (var db = _fixture.CreateContext())
        {
            var rows = await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO ticket_timeline_entries "
                + "(id, ticket_id, event_type, occurred_at, actor_user_id, from_status, to_status) "
                + "VALUES ({0}, {1}, 'CREATED', now(), {2}, 'PENDING', 'IN_PROGRESS')",
                Guid.NewGuid(),
                ticket.Id,
                SeedData.SuperuserId);

            Assert.Equal(1, rows);
        }

        await using (var db = _fixture.CreateContext())
        {
            var rows = await db.Database.ExecuteSqlRawAsync(
                "INSERT INTO ticket_timeline_entries "
                + "(id, ticket_id, event_type, occurred_at, actor_user_id, from_status, to_status) "
                + "VALUES ({0}, {1}, 'CREATED', now(), {2}, NULL, NULL)",
                Guid.NewGuid(),
                ticket.Id,
                SeedData.SuperuserId);

            Assert.Equal(1, rows);
        }
    }

    [Fact]
    public void Model_reflects_approved_adjustments()
    {
        Assert.NotNull(typeof(Area).GetProperty(nameof(Area.Code)));
        Assert.NotNull(typeof(User).GetProperty(nameof(User.MembershipVersion)));
        Assert.NotNull(typeof(Direction).GetProperty(nameof(Direction.Version)));
        Assert.NotNull(typeof(Area).GetProperty(nameof(Area.Version)));
        Assert.NotNull(typeof(SystemSetting).GetProperty(nameof(SystemSetting.Version)));
        Assert.Null(typeof(Ticket).GetProperty("LastReopen"));

        var timelineEvents = Enum.GetNames<TimelineEventType>();
        Assert.Contains("COMPLETED", timelineEvents);
        Assert.Contains("REOPENED", timelineEvents);
        Assert.Contains("DELETED", timelineEvents);
        Assert.Contains("RESTORED", timelineEvents);
        Assert.DoesNotContain("CLOSED", timelineEvents);
    }

    private async Task AssertUniqueViolationAsync(User duplicate)
    {
        await using var db = _fixture.CreateContext();
        db.Users.Add(duplicate);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal("23505", Assert.IsType<PostgresException>(exception.InnerException).SqlState);
    }

    private static User CreateUser(
        string suffix,
        string? legajo = null,
        string? username = null,
        string? email = null)
    {
        var now = DateTimeOffset.UtcNow;

        return new User
        {
            Id = Guid.NewGuid(),
            Legajo = legajo ?? $"L-{suffix}",
            Username = username ?? $"u-{suffix}",
            Email = email ?? $"{suffix}@example.com",
            FirstName = "Test",
            LastName = "User",
            Status = UserStatus.ACTIVE,
            MembershipVersion = 1,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };
    }

    private static UserAreaMembership CreateMembership(Guid userId, Guid areaId, Guid roleId, bool isActive = true)
    {
        var now = DateTimeOffset.UtcNow;

        return new UserAreaMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            AreaId = areaId,
            RoleId = roleId,
            IsActive = isActive,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    private static Direction CreateDirection(string code, bool isActive)
    {
        var now = DateTimeOffset.UtcNow;

        return new Direction
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = $"Direction {code}",
            IsActive = isActive,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };
    }

    private static Area CreateArea(string code, bool isActive)
    {
        var now = DateTimeOffset.UtcNow;

        return new Area
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = $"Area {code}",
            DirectionId = SeedData.DirectionId,
            IsActive = isActive,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };
    }

    private static Ticket CreateTicket()
    {
        var now = DateTimeOffset.UtcNow;

        return new Ticket
        {
            Id = Guid.NewGuid(),
            Type = TicketType.INCIDENT,
            Description = "Integration test ticket",
            AreaId = SeedData.AreaId,
            ProblemDate = now,
            Status = TicketStatus.PENDING,
            CreatedByUserId = SeedData.SuperuserId,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1
        };
    }

    private static TicketClosure CreateClosure(
        Guid ticketId,
        ClosureType closureType,
        string? solution,
        string? cancellationReason)
    {
        var now = DateTimeOffset.UtcNow;

        return new TicketClosure
        {
            Id = Guid.NewGuid(),
            TicketId = ticketId,
            ClosureType = closureType,
            ClosedAt = now,
            SolvedAt = closureType == ClosureType.COMPLETED ? now : null,
            CancelledAt = closureType == ClosureType.CANCELLED ? now : null,
            Solution = solution,
            CancellationReason = cancellationReason,
            ClosedByUserId = SeedData.SuperuserId,
            CreatedAt = now
        };
    }
}
