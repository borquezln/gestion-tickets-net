using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GestionTickets.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "ticket_number_seq");

            migrationBuilder.CreateTable(
                name: "directions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "varchar(50)", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_directions", x => x.id);
                    table.CheckConstraint("ck_directions_version", "version >= 0");
                });

            migrationBuilder.CreateTable(
                name: "permissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "varchar(50)", nullable: false),
                    resource = table.Column<string>(type: "varchar(50)", nullable: false),
                    action = table.Column<string>(type: "varchar(50)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permissions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "varchar(50)", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                    table.CheckConstraint("ck_roles_code", "code IN ('SUPERUSER', 'ADMINISTRATIVE', 'AREA_MANAGER', 'AGENT')");
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    legajo = table.Column<string>(type: "varchar(50)", nullable: false),
                    username = table.Column<string>(type: "varchar(50)", nullable: false),
                    email = table.Column<string>(type: "varchar(254)", nullable: false),
                    first_name = table.Column<string>(type: "text", nullable: false),
                    last_name = table.Column<string>(type: "text", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    password_set_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    status = table.Column<string>(type: "varchar(50)", nullable: false),
                    deactivated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    deactivation_reason = table.Column<string>(type: "text", nullable: true),
                    reactivated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    last_login_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    membership_version = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_membership_version", "membership_version >= 0");
                    table.CheckConstraint("ck_users_status", "status IN ('ACTIVE', 'INACTIVE')");
                    table.CheckConstraint("ck_users_version", "version >= 0");
                });

            migrationBuilder.CreateTable(
                name: "areas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "varchar(50)", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    direction_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_areas", x => x.id);
                    table.CheckConstraint("ck_areas_version", "version >= 0");
                    table.ForeignKey(
                        name: "fk_areas_direction_id",
                        column: x => x.direction_id,
                        principalTable: "directions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role_permissions",
                columns: table => new
                {
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_permissions", x => new { x.role_id, x.permission_id });
                    table.ForeignKey(
                        name: "fk_role_permissions_permission_id",
                        column: x => x.permission_id,
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_role_permissions_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "audit_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    action = table.Column<string>(type: "varchar(50)", nullable: false),
                    entity_type = table.Column<string>(type: "varchar(100)", nullable: false),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                    changes = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_entries", x => x.id);
                    table.CheckConstraint("ck_audit_entries_action", "action IN ('CREATE', 'UPDATE', 'DELETE', 'RESTORE', 'ASSIGN', 'REASSIGN', 'TAKE', 'START', 'COMPLETE', 'CANCEL', 'REOPEN', 'DEACTIVATE', 'REACTIVATE', 'ROLE_CHANGE', 'MEMBERSHIP_CHANGE', 'SETTING_CHANGE')");
                    table.ForeignKey(
                        name: "fk_audit_entries_actor_user_id",
                        column: x => x.actor_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "security_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    event_type = table.Column<string>(type: "varchar(50)", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    identifier = table.Column<string>(type: "varchar(254)", nullable: true),
                    ip_address = table.Column<string>(type: "varchar(45)", nullable: true),
                    user_agent = table.Column<string>(type: "text", nullable: true),
                    success = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_security_events", x => x.id);
                    table.CheckConstraint("ck_security_events_event_type", "event_type IN ('LOGIN_SUCCESS', 'LOGIN_FAILURE', 'LOGOUT', 'ACCOUNT_LOCKED', 'RATE_LIMITED', 'SESSION_INVALIDATED')");
                    table.ForeignKey(
                        name: "fk_security_events_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "system_settings",
                columns: table => new
                {
                    key = table.Column<string>(type: "varchar(50)", nullable: false),
                    value = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_system_settings", x => x.key);
                    table.CheckConstraint("ck_system_settings_key", "key IN ('TIMEZONE')");
                    table.CheckConstraint("ck_system_settings_value", "btrim(value) <> ''");
                    table.CheckConstraint("ck_system_settings_version", "version >= 0");
                    table.ForeignKey(
                        name: "fk_system_settings_updated_by_user_id",
                        column: x => x.updated_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_area_memberships",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    area_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_area_memberships", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_area_memberships_area_id",
                        column: x => x.area_id,
                        principalTable: "areas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_area_memberships_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_area_memberships_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ticket_closures",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    closure_type = table.Column<string>(type: "varchar(50)", nullable: false),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    solved_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    solution = table.Column<string>(type: "text", nullable: true),
                    cancellation_reason = table.Column<string>(type: "text", nullable: true),
                    closed_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ticket_closures", x => x.id);
                    table.UniqueConstraint("uq_ticket_closures_id_ticket_id", x => new { x.id, x.ticket_id });
                    table.CheckConstraint("ck_ticket_closures_cancelled", "closure_type <> 'CANCELLED' OR (cancelled_at IS NOT NULL AND cancellation_reason IS NOT NULL AND btrim(cancellation_reason) <> '' AND solved_at IS NULL AND solution IS NULL)");
                    table.CheckConstraint("ck_ticket_closures_closure_type", "closure_type IN ('COMPLETED', 'CANCELLED')");
                    table.CheckConstraint("ck_ticket_closures_completed", "closure_type <> 'COMPLETED' OR (solved_at IS NOT NULL AND solution IS NOT NULL AND btrim(solution) <> '' AND cancelled_at IS NULL AND cancellation_reason IS NULL)");
                    table.ForeignKey(
                        name: "fk_ticket_closures_closed_by_user_id",
                        column: x => x.closed_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ticket_receipts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticket_closure_id = table.Column<Guid>(type: "uuid", nullable: false),
                    original_file_name = table.Column<string>(type: "varchar(255)", nullable: false),
                    storage_key = table.Column<string>(type: "varchar(200)", nullable: false),
                    content_type = table.Column<string>(type: "varchar(100)", nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    checksum = table.Column<string>(type: "varchar(64)", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ticket_receipts", x => x.id);
                    table.CheckConstraint("ck_ticket_receipts_content_type", "content_type = 'application/pdf'");
                    table.CheckConstraint("ck_ticket_receipts_size_bytes", "size_bytes > 0");
                    table.ForeignKey(
                        name: "fk_ticket_receipts_ticket_closure_id",
                        column: x => x.ticket_closure_id,
                        principalTable: "ticket_closures",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tickets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticket_number = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "nextval('ticket_number_seq')"),
                    type = table.Column<string>(type: "varchar(50)", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    area_id = table.Column<Guid>(type: "uuid", nullable: false),
                    electronic_note_id = table.Column<string>(type: "text", nullable: true),
                    affected_person_name = table.Column<string>(type: "text", nullable: true),
                    affected_phone = table.Column<string>(type: "text", nullable: true),
                    problem_date = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    status = table.Column<string>(type: "varchar(50)", nullable: false),
                    assigned_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    last_closure_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: true),
                    deleted_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    deletion_reason = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tickets", x => x.id);
                    table.CheckConstraint("ck_tickets_deletion", "(is_deleted = false AND deleted_at IS NULL AND deleted_by_user_id IS NULL AND deletion_reason IS NULL) OR (is_deleted = true AND deleted_at IS NOT NULL AND deleted_by_user_id IS NOT NULL AND deletion_reason IS NOT NULL AND btrim(deletion_reason) <> '')");
                    table.CheckConstraint("ck_tickets_status", "status IN ('PENDING', 'IN_PROGRESS', 'COMPLETED', 'CANCELLED')");
                    table.CheckConstraint("ck_tickets_ticket_number", "ticket_number > 0");
                    table.CheckConstraint("ck_tickets_type", "type IN ('INCIDENT', 'TASK')");
                    table.CheckConstraint("ck_tickets_version", "version >= 0");
                    table.ForeignKey(
                        name: "fk_tickets_area_id",
                        column: x => x.area_id,
                        principalTable: "areas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tickets_assigned_user_id",
                        column: x => x.assigned_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tickets_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tickets_deleted_by_user_id",
                        column: x => x.deleted_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_tickets_last_closure_id",
                        columns: x => new { x.last_closure_id, x.id },
                        principalTable: "ticket_closures",
                        principalColumns: new[] { "id", "ticket_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ticket_timeline_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticket_closure_id = table.Column<Guid>(type: "uuid", nullable: true),
                    event_type = table.Column<string>(type: "varchar(50)", nullable: false),
                    from_status = table.Column<string>(type: "varchar(50)", nullable: true),
                    to_status = table.Column<string>(type: "varchar(50)", nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    metadata = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ticket_timeline_entries", x => x.id);
                    table.CheckConstraint("ck_ticket_timeline_entries_event_type", "event_type IN ('CREATED', 'EDITED', 'ASSIGNED', 'REASSIGNED', 'TAKEN', 'STARTED', 'COMPLETED', 'CANCELLED', 'REOPENED', 'DELETED', 'RESTORED')");
                    table.CheckConstraint("ck_ticket_timeline_entries_from_status", "from_status IS NULL OR from_status IN ('PENDING', 'IN_PROGRESS', 'COMPLETED', 'CANCELLED')");
                    table.CheckConstraint("ck_ticket_timeline_entries_to_status", "to_status IS NULL OR to_status IN ('PENDING', 'IN_PROGRESS', 'COMPLETED', 'CANCELLED')");
                    table.ForeignKey(
                        name: "fk_ticket_timeline_entries_actor_user_id",
                        column: x => x.actor_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_ticket_timeline_entries_ticket_closure_id",
                        columns: x => new { x.ticket_closure_id, x.ticket_id },
                        principalTable: "ticket_closures",
                        principalColumns: new[] { "id", "ticket_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_ticket_timeline_entries_ticket_id",
                        column: x => x.ticket_id,
                        principalTable: "tickets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "directions",
                columns: new[] { "id", "code", "created_at", "is_active", "name", "updated_at", "version" },
                values: new object[] { new Guid("d4ce0cbd-bbdd-4d24-aeb9-ddb6b4d1b06d"), "BOOTSTRAP", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, "Dirección inicial", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 });

            migrationBuilder.InsertData(
                table: "permissions",
                columns: new[] { "id", "action", "code", "resource" },
                values: new object[,]
                {
                    { new Guid("00f5d841-66d5-40eb-9178-7a99b82437fb"), "EXPORT", "P-STATISTICS_EXPORT", "Statistics" },
                    { new Guid("04c154c5-63ed-4daf-b63c-42b802ec4ad8"), "VIEW", "P-STATISTICS_VIEW", "Statistics" },
                    { new Guid("059234ab-0edd-4f3f-afe1-01dc1d812f1a"), "VIEW", "P-USER_VIEW", "User" },
                    { new Guid("07e97890-a152-437e-b42b-45317ffbdd9a"), "VIEW", "P-DIRECTION_VIEW", "Direction" },
                    { new Guid("09b0f468-d5db-4677-8347-d1d45994ccb2"), "VIEW", "P-TICKET_VIEW", "Ticket" },
                    { new Guid("0cb657b4-0e6a-4461-80be-ce81be5c3c70"), "DELETE", "P-TICKET_DELETE", "Ticket" },
                    { new Guid("165ce3a6-84a8-4fb2-83d1-908d0427ef04"), "VIEW_GLOBAL", "P-STATISTICS_VIEW_GLOBAL", "Statistics" },
                    { new Guid("216af296-f767-442f-8657-481282ff57a5"), "REACTIVATE", "P-USER_REACTIVATE", "User" },
                    { new Guid("354d8b0e-4993-4c90-8c60-2e6eafc44b95"), "VIEW_DELETED", "P-TICKET_VIEW_DELETED", "Ticket" },
                    { new Guid("4d064bda-bfb9-45af-afc3-0ce5412d17dd"), "VIEW_GLOBAL", "P-AUDIT_VIEW_GLOBAL", "Audit" },
                    { new Guid("544f4e5b-7669-4d88-a719-55bbea1853d5"), "MANAGE", "P-AREA_MANAGE", "Area" },
                    { new Guid("5a8b80a7-8b21-476f-94d0-8541d5a1d8e1"), "TAKE", "P-TICKET_TAKE", "Ticket" },
                    { new Guid("78a495bf-be41-4755-875d-716da4989de5"), "REASSIGN", "P-TICKET_REASSIGN", "Ticket" },
                    { new Guid("7bba0318-a6d8-48b9-a4b6-1e5811feef74"), "EDIT", "P-USER_EDIT", "User" },
                    { new Guid("851a2d83-6528-40b8-b766-856fe5088713"), "RESET_PASSWORD", "P-USER_RESET_PASSWORD", "User" },
                    { new Guid("85fb3be2-d39a-42d6-8b35-5756ab9add1f"), "VIEW", "P-PROFILE_VIEW", "Profile" },
                    { new Guid("871d28bf-7fd0-425b-8d3b-2b8f3d2586c7"), "COMPLETE", "P-TICKET_COMPLETE", "Ticket" },
                    { new Guid("88025a69-21ea-40c5-b920-e2a0f186d42b"), "VIEW", "P-AREA_VIEW", "Area" },
                    { new Guid("8edc7fe5-0fba-4e13-a3ad-259379810d8b"), "VIEW_HISTORY", "P-TICKET_VIEW_HISTORY", "Ticket" },
                    { new Guid("a1a5a8e3-147d-4b32-9188-5dc94086e6c0"), "VIEW_ASSIGNABLE", "P-USER_VIEW_ASSIGNABLE", "User" },
                    { new Guid("a563f471-7352-47de-9c4f-46932ee2143d"), "VIEW", "P-RECEIPT_VIEW", "Receipt" },
                    { new Guid("b067bd2d-6969-4098-9567-4d4df7200280"), "DOWNLOAD", "P-RECEIPT_DOWNLOAD", "Receipt" },
                    { new Guid("b4995294-1d92-4220-b437-7a0bcdf13d0b"), "CREATE", "P-USER_CREATE", "User" },
                    { new Guid("b7d99040-7dba-44cb-b7aa-2674f2bb14a5"), "CHANGE_PASSWORD", "P-PROFILE_CHANGE_PASSWORD", "Profile" },
                    { new Guid("bba33725-2a2c-4a5f-91a0-ef62592914b0"), "UPLOAD", "P-RECEIPT_UPLOAD", "Receipt" },
                    { new Guid("bc4262f5-2cb3-470d-8592-605477fb1183"), "ASSIGN", "P-TICKET_ASSIGN", "Ticket" },
                    { new Guid("c2fa3060-0136-4a20-81dd-af890fa4aba4"), "DEACTIVATE", "P-USER_DEACTIVATE", "User" },
                    { new Guid("ca4c7fa3-0f19-4aed-bcb7-9f531f34d14c"), "START", "P-TICKET_START", "Ticket" },
                    { new Guid("cac50f10-8258-48bb-9701-6ccaebad79f9"), "VIEW", "P-AUDIT_VIEW", "Audit" },
                    { new Guid("cf698e9d-fc5a-4bf5-8118-796a61d7445a"), "CHANGE_ROLE", "P-USER_CHANGE_ROLE", "User" },
                    { new Guid("d1b62dc8-0365-4bcb-a71a-3b5e319b2025"), "EXPORT", "P-TICKET_EXPORT", "Ticket" },
                    { new Guid("d69fb811-f948-44cb-982b-44f0207d5150"), "EDIT", "P-TICKET_EDIT", "Ticket" },
                    { new Guid("dacb56af-2e69-4c44-bcfa-e384c671bbf9"), "EDIT", "P-PROFILE_EDIT", "Profile" },
                    { new Guid("dd232e8e-e63f-42d6-97eb-7ecfa7e6b951"), "MANAGE", "P-DIRECTION_MANAGE", "Direction" },
                    { new Guid("e09470b7-4de7-432b-8336-cc3cad33d4e6"), "VIEW", "P-ROLE_VIEW", "Role" },
                    { new Guid("e887ffa1-fa5f-4505-a9b1-7116803c54ff"), "MANAGE", "P-SETTINGS_MANAGE", "Settings" },
                    { new Guid("eddf782f-9be6-4158-a4f7-981d5433c7cb"), "REOPEN", "P-TICKET_REOPEN", "Ticket" },
                    { new Guid("f1285c2d-2ac0-451c-b2e5-df26230c4346"), "CREATE", "P-TICKET_CREATE", "Ticket" },
                    { new Guid("f1438f98-c075-4740-83fa-61f2ec2c892d"), "MANAGE", "P-ROLE_MANAGE", "Role" },
                    { new Guid("f2d39a6a-3193-4494-992a-ff6bcc2c06b2"), "RESTORE", "P-TICKET_RESTORE", "Ticket" },
                    { new Guid("fc9c01eb-e9bb-4021-b18f-98ac673a96d3"), "CANCEL", "P-TICKET_CANCEL", "Ticket" }
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "id", "code", "name" },
                values: new object[,]
                {
                    { new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583"), "SUPERUSER", "Administrador" },
                    { new Guid("6d1de914-a717-4f96-9829-ac4045056be0"), "AREA_MANAGER", "Responsable de área" },
                    { new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9"), "AGENT", "Agente" },
                    { new Guid("c594886c-a931-4e11-b230-a2d03814a7f5"), "ADMINISTRATIVE", "Administrativo" }
                });

            migrationBuilder.InsertData(
                table: "users",
                columns: new[] { "id", "created_at", "deactivated_at", "deactivation_reason", "email", "first_name", "last_login_at", "last_name", "legajo", "membership_version", "password_hash", "password_set_at", "reactivated_at", "status", "updated_at", "username", "version" },
                values: new object[] { new Guid("3b24326f-5e40-4d5e-81eb-e58adb8eebfd"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "superuser@organizacion", "Superusuario", null, "Inicial", "BOOTSTRAP-SUPERUSER", 1, null, null, null, "ACTIVE", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "superuser", 1 });

            migrationBuilder.InsertData(
                table: "areas",
                columns: new[] { "id", "code", "created_at", "direction_id", "is_active", "name", "updated_at", "version" },
                values: new object[] { new Guid("8add9a59-f439-4b84-baef-8d067c988614"), "BOOTSTRAP", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("d4ce0cbd-bbdd-4d24-aeb9-ddb6b4d1b06d"), true, "Área inicial", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 1 });

            migrationBuilder.InsertData(
                table: "role_permissions",
                columns: new[] { "permission_id", "role_id" },
                values: new object[,]
                {
                    { new Guid("00f5d841-66d5-40eb-9178-7a99b82437fb"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("04c154c5-63ed-4daf-b63c-42b802ec4ad8"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("059234ab-0edd-4f3f-afe1-01dc1d812f1a"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("07e97890-a152-437e-b42b-45317ffbdd9a"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("09b0f468-d5db-4677-8347-d1d45994ccb2"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("0cb657b4-0e6a-4461-80be-ce81be5c3c70"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("165ce3a6-84a8-4fb2-83d1-908d0427ef04"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("216af296-f767-442f-8657-481282ff57a5"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("354d8b0e-4993-4c90-8c60-2e6eafc44b95"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("4d064bda-bfb9-45af-afc3-0ce5412d17dd"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("544f4e5b-7669-4d88-a719-55bbea1853d5"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("5a8b80a7-8b21-476f-94d0-8541d5a1d8e1"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("78a495bf-be41-4755-875d-716da4989de5"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("7bba0318-a6d8-48b9-a4b6-1e5811feef74"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("851a2d83-6528-40b8-b766-856fe5088713"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("85fb3be2-d39a-42d6-8b35-5756ab9add1f"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("871d28bf-7fd0-425b-8d3b-2b8f3d2586c7"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("88025a69-21ea-40c5-b920-e2a0f186d42b"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("8edc7fe5-0fba-4e13-a3ad-259379810d8b"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("a1a5a8e3-147d-4b32-9188-5dc94086e6c0"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("a563f471-7352-47de-9c4f-46932ee2143d"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("b067bd2d-6969-4098-9567-4d4df7200280"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("b4995294-1d92-4220-b437-7a0bcdf13d0b"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("b7d99040-7dba-44cb-b7aa-2674f2bb14a5"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("bba33725-2a2c-4a5f-91a0-ef62592914b0"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("bc4262f5-2cb3-470d-8592-605477fb1183"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("c2fa3060-0136-4a20-81dd-af890fa4aba4"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("ca4c7fa3-0f19-4aed-bcb7-9f531f34d14c"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("cac50f10-8258-48bb-9701-6ccaebad79f9"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("cf698e9d-fc5a-4bf5-8118-796a61d7445a"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("d1b62dc8-0365-4bcb-a71a-3b5e319b2025"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("d69fb811-f948-44cb-982b-44f0207d5150"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("dacb56af-2e69-4c44-bcfa-e384c671bbf9"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("dd232e8e-e63f-42d6-97eb-7ecfa7e6b951"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("e09470b7-4de7-432b-8336-cc3cad33d4e6"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("e887ffa1-fa5f-4505-a9b1-7116803c54ff"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("eddf782f-9be6-4158-a4f7-981d5433c7cb"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("f1285c2d-2ac0-451c-b2e5-df26230c4346"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("f2d39a6a-3193-4494-992a-ff6bcc2c06b2"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("fc9c01eb-e9bb-4021-b18f-98ac673a96d3"), new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583") },
                    { new Guid("00f5d841-66d5-40eb-9178-7a99b82437fb"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("04c154c5-63ed-4daf-b63c-42b802ec4ad8"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("07e97890-a152-437e-b42b-45317ffbdd9a"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("09b0f468-d5db-4677-8347-d1d45994ccb2"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("0cb657b4-0e6a-4461-80be-ce81be5c3c70"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("354d8b0e-4993-4c90-8c60-2e6eafc44b95"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("78a495bf-be41-4755-875d-716da4989de5"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("85fb3be2-d39a-42d6-8b35-5756ab9add1f"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("871d28bf-7fd0-425b-8d3b-2b8f3d2586c7"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("88025a69-21ea-40c5-b920-e2a0f186d42b"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("8edc7fe5-0fba-4e13-a3ad-259379810d8b"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("a1a5a8e3-147d-4b32-9188-5dc94086e6c0"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("a563f471-7352-47de-9c4f-46932ee2143d"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("b067bd2d-6969-4098-9567-4d4df7200280"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("b7d99040-7dba-44cb-b7aa-2674f2bb14a5"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("bba33725-2a2c-4a5f-91a0-ef62592914b0"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("bc4262f5-2cb3-470d-8592-605477fb1183"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("ca4c7fa3-0f19-4aed-bcb7-9f531f34d14c"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("cac50f10-8258-48bb-9701-6ccaebad79f9"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("d1b62dc8-0365-4bcb-a71a-3b5e319b2025"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("d69fb811-f948-44cb-982b-44f0207d5150"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("dacb56af-2e69-4c44-bcfa-e384c671bbf9"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("e09470b7-4de7-432b-8336-cc3cad33d4e6"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("eddf782f-9be6-4158-a4f7-981d5433c7cb"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("f1285c2d-2ac0-451c-b2e5-df26230c4346"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("f2d39a6a-3193-4494-992a-ff6bcc2c06b2"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("fc9c01eb-e9bb-4021-b18f-98ac673a96d3"), new Guid("6d1de914-a717-4f96-9829-ac4045056be0") },
                    { new Guid("07e97890-a152-437e-b42b-45317ffbdd9a"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("09b0f468-d5db-4677-8347-d1d45994ccb2"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("5a8b80a7-8b21-476f-94d0-8541d5a1d8e1"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("85fb3be2-d39a-42d6-8b35-5756ab9add1f"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("871d28bf-7fd0-425b-8d3b-2b8f3d2586c7"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("88025a69-21ea-40c5-b920-e2a0f186d42b"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("8edc7fe5-0fba-4e13-a3ad-259379810d8b"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("a563f471-7352-47de-9c4f-46932ee2143d"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("b067bd2d-6969-4098-9567-4d4df7200280"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("b7d99040-7dba-44cb-b7aa-2674f2bb14a5"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("bba33725-2a2c-4a5f-91a0-ef62592914b0"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("ca4c7fa3-0f19-4aed-bcb7-9f531f34d14c"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("cac50f10-8258-48bb-9701-6ccaebad79f9"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("dacb56af-2e69-4c44-bcfa-e384c671bbf9"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("e09470b7-4de7-432b-8336-cc3cad33d4e6"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("fc9c01eb-e9bb-4021-b18f-98ac673a96d3"), new Guid("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9") },
                    { new Guid("00f5d841-66d5-40eb-9178-7a99b82437fb"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("04c154c5-63ed-4daf-b63c-42b802ec4ad8"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("07e97890-a152-437e-b42b-45317ffbdd9a"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("09b0f468-d5db-4677-8347-d1d45994ccb2"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("354d8b0e-4993-4c90-8c60-2e6eafc44b95"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("85fb3be2-d39a-42d6-8b35-5756ab9add1f"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("88025a69-21ea-40c5-b920-e2a0f186d42b"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("8edc7fe5-0fba-4e13-a3ad-259379810d8b"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("a1a5a8e3-147d-4b32-9188-5dc94086e6c0"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("a563f471-7352-47de-9c4f-46932ee2143d"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("b067bd2d-6969-4098-9567-4d4df7200280"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("b7d99040-7dba-44cb-b7aa-2674f2bb14a5"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("bc4262f5-2cb3-470d-8592-605477fb1183"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("ca4c7fa3-0f19-4aed-bcb7-9f531f34d14c"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("cac50f10-8258-48bb-9701-6ccaebad79f9"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("d1b62dc8-0365-4bcb-a71a-3b5e319b2025"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("d69fb811-f948-44cb-982b-44f0207d5150"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("dacb56af-2e69-4c44-bcfa-e384c671bbf9"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("e09470b7-4de7-432b-8336-cc3cad33d4e6"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("eddf782f-9be6-4158-a4f7-981d5433c7cb"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") },
                    { new Guid("f1285c2d-2ac0-451c-b2e5-df26230c4346"), new Guid("c594886c-a931-4e11-b230-a2d03814a7f5") }
                });

            migrationBuilder.InsertData(
                table: "system_settings",
                columns: new[] { "key", "updated_at", "updated_by_user_id", "value", "version" },
                values: new object[] { "TIMEZONE", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("3b24326f-5e40-4d5e-81eb-e58adb8eebfd"), "America/Argentina/Buenos_Aires", 1 });

            migrationBuilder.InsertData(
                table: "user_area_memberships",
                columns: new[] { "id", "area_id", "created_at", "is_active", "role_id", "updated_at", "user_id" },
                values: new object[] { new Guid("d670172d-b33b-42ac-a12e-3f85ffb47121"), new Guid("8add9a59-f439-4b84-baef-8d067c988614"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, new Guid("46eef386-a7b1-4016-a4f3-e916bcfe5583"), new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("3b24326f-5e40-4d5e-81eb-e58adb8eebfd") });

            migrationBuilder.CreateIndex(
                name: "ix_areas_direction_id",
                table: "areas",
                column: "direction_id");

            migrationBuilder.CreateIndex(
                name: "uq_areas_code",
                table: "areas",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_actor_user_id",
                table: "audit_entries",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_entity_type_entity_id",
                table: "audit_entries",
                columns: new[] { "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_entries_occurred_at",
                table: "audit_entries",
                column: "occurred_at");

            migrationBuilder.CreateIndex(
                name: "uq_directions_code_active",
                table: "directions",
                column: "code",
                unique: true,
                filter: "is_active");

            migrationBuilder.CreateIndex(
                name: "uq_permissions_code",
                table: "permissions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_role_permissions_permission_id",
                table: "role_permissions",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "uq_roles_code",
                table: "roles",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_security_events_event_type",
                table: "security_events",
                column: "event_type");

            migrationBuilder.CreateIndex(
                name: "ix_security_events_occurred_at",
                table: "security_events",
                column: "occurred_at");

            migrationBuilder.CreateIndex(
                name: "ix_security_events_user_id",
                table: "security_events",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_system_settings_updated_by_user_id",
                table: "system_settings",
                column: "updated_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_ticket_closures_closed_by_user_id",
                table: "ticket_closures",
                column: "closed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_ticket_closures_ticket_id_closed_at",
                table: "ticket_closures",
                columns: new[] { "ticket_id", "closed_at" });

            migrationBuilder.CreateIndex(
                name: "uq_ticket_receipts_ticket_closure_id",
                table: "ticket_receipts",
                column: "ticket_closure_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ticket_timeline_entries_actor_user_id",
                table: "ticket_timeline_entries",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_ticket_timeline_entries_ticket_closure_id",
                table: "ticket_timeline_entries",
                column: "ticket_closure_id");

            migrationBuilder.CreateIndex(
                name: "IX_ticket_timeline_entries_ticket_closure_id_ticket_id",
                table: "ticket_timeline_entries",
                columns: new[] { "ticket_closure_id", "ticket_id" });

            migrationBuilder.CreateIndex(
                name: "ix_ticket_timeline_entries_ticket_id_occurred_at",
                table: "ticket_timeline_entries",
                columns: new[] { "ticket_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_tickets_area_id",
                table: "tickets",
                column: "area_id");

            migrationBuilder.CreateIndex(
                name: "ix_tickets_assigned_user_id",
                table: "tickets",
                column: "assigned_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_tickets_created_by_user_id",
                table: "tickets",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_tickets_deleted_by_user_id",
                table: "tickets",
                column: "deleted_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_tickets_is_deleted",
                table: "tickets",
                column: "is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_tickets_last_closure_id",
                table: "tickets",
                column: "last_closure_id");

            migrationBuilder.CreateIndex(
                name: "IX_tickets_last_closure_id_id",
                table: "tickets",
                columns: new[] { "last_closure_id", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_tickets_status",
                table: "tickets",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "uq_tickets_ticket_number",
                table: "tickets",
                column: "ticket_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_area_memberships_area_id",
                table: "user_area_memberships",
                column: "area_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_area_memberships_role_id",
                table: "user_area_memberships",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_area_memberships_user_id",
                table: "user_area_memberships",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "uq_user_area_memberships_user_id_area_id_active",
                table: "user_area_memberships",
                columns: new[] { "user_id", "area_id" },
                unique: true,
                filter: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_users_status",
                table: "users",
                column: "status");

            migrationBuilder.AddForeignKey(
                name: "fk_ticket_closures_ticket_id",
                table: "ticket_closures",
                column: "ticket_id",
                principalTable: "tickets",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Case-insensitive functional uniqueness (raw SQL; EF Core does not model expression indexes).
            migrationBuilder.Sql("CREATE UNIQUE INDEX uq_users_legajo_lower ON users (lower(legajo));");
            migrationBuilder.Sql("CREATE UNIQUE INDEX uq_users_username_lower ON users (lower(username));");
            migrationBuilder.Sql("CREATE UNIQUE INDEX uq_users_email_lower ON users (lower(email));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS uq_users_legajo_lower;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS uq_users_username_lower;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS uq_users_email_lower;");

            migrationBuilder.DropForeignKey(
                name: "fk_areas_direction_id",
                table: "areas");

            migrationBuilder.DropForeignKey(
                name: "fk_ticket_closures_closed_by_user_id",
                table: "ticket_closures");

            migrationBuilder.DropForeignKey(
                name: "fk_tickets_assigned_user_id",
                table: "tickets");

            migrationBuilder.DropForeignKey(
                name: "fk_tickets_created_by_user_id",
                table: "tickets");

            migrationBuilder.DropForeignKey(
                name: "fk_tickets_deleted_by_user_id",
                table: "tickets");

            migrationBuilder.DropForeignKey(
                name: "fk_ticket_closures_ticket_id",
                table: "ticket_closures");

            migrationBuilder.DropTable(
                name: "audit_entries");

            migrationBuilder.DropTable(
                name: "role_permissions");

            migrationBuilder.DropTable(
                name: "security_events");

            migrationBuilder.DropTable(
                name: "system_settings");

            migrationBuilder.DropTable(
                name: "ticket_receipts");

            migrationBuilder.DropTable(
                name: "ticket_timeline_entries");

            migrationBuilder.DropTable(
                name: "user_area_memberships");

            migrationBuilder.DropTable(
                name: "permissions");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "directions");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "tickets");

            migrationBuilder.DropTable(
                name: "areas");

            migrationBuilder.DropTable(
                name: "ticket_closures");

            migrationBuilder.DropSequence(
                name: "ticket_number_seq");
        }
    }
}
