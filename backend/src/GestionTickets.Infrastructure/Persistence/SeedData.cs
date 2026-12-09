using GestionTickets.Application.Features.Passwords;
using GestionTickets.Domain.Entities;
using GestionTickets.Domain.Enums;

namespace GestionTickets.Infrastructure.Persistence;

internal static class SeedData
{
    public static readonly DateTimeOffset Timestamp = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static readonly Guid DirectionId = Guid.Parse("d4ce0cbd-bbdd-4d24-aeb9-ddb6b4d1b06d");
    public static readonly Guid AreaId = Guid.Parse("8add9a59-f439-4b84-baef-8d067c988614");
    public static readonly Guid SuperuserId = Guid.Parse("3b24326f-5e40-4d5e-81eb-e58adb8eebfd");
    public static readonly Guid MembershipId = Guid.Parse("d670172d-b33b-42ac-a12e-3f85ffb47121");

    public static readonly Role[] Roles =
    [
        new()
        {
            Id = Guid.Parse("46eef386-a7b1-4016-a4f3-e916bcfe5583"),
            Code = RoleCode.SUPERUSER,
            Name = "Administrador"
        },
        new()
        {
            Id = Guid.Parse("c594886c-a931-4e11-b230-a2d03814a7f5"),
            Code = RoleCode.ADMINISTRATIVE,
            Name = "Administrativo"
        },
        new()
        {
            Id = Guid.Parse("6d1de914-a717-4f96-9829-ac4045056be0"),
            Code = RoleCode.AREA_MANAGER,
            Name = "Responsable de área"
        },
        new()
        {
            Id = Guid.Parse("a0abdeb5-40f6-40ab-b7d0-5c88435c0bf9"),
            Code = RoleCode.AGENT,
            Name = "Agente"
        }
    ];

    public static readonly Permission[] Permissions =
    [
        CreatePermission(Codes.UserView, "User", "VIEW", "059234ab-0edd-4f3f-afe1-01dc1d812f1a"),
        CreatePermission(Codes.UserCreate, "User", "CREATE", "b4995294-1d92-4220-b437-7a0bcdf13d0b"),
        CreatePermission(Codes.UserEdit, "User", "EDIT", "7bba0318-a6d8-48b9-a4b6-1e5811feef74"),
        CreatePermission(Codes.UserChangeRole, "User", "CHANGE_ROLE", "cf698e9d-fc5a-4bf5-8118-796a61d7445a"),
        CreatePermission(Codes.UserDeactivate, "User", "DEACTIVATE", "c2fa3060-0136-4a20-81dd-af890fa4aba4"),
        CreatePermission(Codes.UserReactivate, "User", "REACTIVATE", "216af296-f767-442f-8657-481282ff57a5"),
        CreatePermission(Codes.UserResetPassword, "User", "RESET_PASSWORD", "851a2d83-6528-40b8-b766-856fe5088713"),
        CreatePermission(Codes.UserViewAssignable, "User", "VIEW_ASSIGNABLE", "a1a5a8e3-147d-4b32-9188-5dc94086e6c0"),
        CreatePermission(Codes.RoleView, "Role", "VIEW", "e09470b7-4de7-432b-8336-cc3cad33d4e6"),
        CreatePermission(Codes.RoleManage, "Role", "MANAGE", "f1438f98-c075-4740-83fa-61f2ec2c892d"),
        CreatePermission(Codes.DirectionView, "Direction", "VIEW", "07e97890-a152-437e-b42b-45317ffbdd9a"),
        CreatePermission(Codes.DirectionManage, "Direction", "MANAGE", "dd232e8e-e63f-42d6-97eb-7ecfa7e6b951"),
        CreatePermission(Codes.AreaView, "Area", "VIEW", "88025a69-21ea-40c5-b920-e2a0f186d42b"),
        CreatePermission(Codes.AreaManage, "Area", "MANAGE", "544f4e5b-7669-4d88-a719-55bbea1853d5"),
        CreatePermission(Codes.TicketView, "Ticket", "VIEW", "09b0f468-d5db-4677-8347-d1d45994ccb2"),
        CreatePermission(Codes.TicketViewDeleted, "Ticket", "VIEW_DELETED", "354d8b0e-4993-4c90-8c60-2e6eafc44b95"),
        CreatePermission(Codes.TicketCreate, "Ticket", "CREATE", "f1285c2d-2ac0-451c-b2e5-df26230c4346"),
        CreatePermission(Codes.TicketEdit, "Ticket", "EDIT", "d69fb811-f948-44cb-982b-44f0207d5150"),
        CreatePermission(Codes.TicketAssign, "Ticket", "ASSIGN", "bc4262f5-2cb3-470d-8592-605477fb1183"),
        CreatePermission(Codes.TicketReassign, "Ticket", "REASSIGN", "78a495bf-be41-4755-875d-716da4989de5"),
        CreatePermission(Codes.TicketTake, "Ticket", "TAKE", "5a8b80a7-8b21-476f-94d0-8541d5a1d8e1"),
        CreatePermission(Codes.TicketStart, "Ticket", "START", "ca4c7fa3-0f19-4aed-bcb7-9f531f34d14c"),
        CreatePermission(Codes.TicketComplete, "Ticket", "COMPLETE", "871d28bf-7fd0-425b-8d3b-2b8f3d2586c7"),
        CreatePermission(Codes.TicketCancel, "Ticket", "CANCEL", "fc9c01eb-e9bb-4021-b18f-98ac673a96d3"),
        CreatePermission(Codes.TicketDelete, "Ticket", "DELETE", "0cb657b4-0e6a-4461-80be-ce81be5c3c70"),
        CreatePermission(Codes.TicketRestore, "Ticket", "RESTORE", "f2d39a6a-3193-4494-992a-ff6bcc2c06b2"),
        CreatePermission(Codes.TicketReopen, "Ticket", "REOPEN", "eddf782f-9be6-4158-a4f7-981d5433c7cb"),
        CreatePermission(Codes.TicketViewHistory, "Ticket", "VIEW_HISTORY", "8edc7fe5-0fba-4e13-a3ad-259379810d8b"),
        CreatePermission(Codes.TicketExport, "Ticket", "EXPORT", "d1b62dc8-0365-4bcb-a71a-3b5e319b2025"),
        CreatePermission(Codes.ReceiptView, "Receipt", "VIEW", "a563f471-7352-47de-9c4f-46932ee2143d"),
        CreatePermission(Codes.ReceiptDownload, "Receipt", "DOWNLOAD", "b067bd2d-6969-4098-9567-4d4df7200280"),
        CreatePermission(Codes.ReceiptUpload, "Receipt", "UPLOAD", "bba33725-2a2c-4a5f-91a0-ef62592914b0"),
        CreatePermission(Codes.StatisticsView, "Statistics", "VIEW", "04c154c5-63ed-4daf-b63c-42b802ec4ad8"),
        CreatePermission(Codes.StatisticsViewGlobal, "Statistics", "VIEW_GLOBAL", "165ce3a6-84a8-4fb2-83d1-908d0427ef04"),
        CreatePermission(Codes.StatisticsExport, "Statistics", "EXPORT", "00f5d841-66d5-40eb-9178-7a99b82437fb"),
        CreatePermission(Codes.AuditView, "Audit", "VIEW", "cac50f10-8258-48bb-9701-6ccaebad79f9"),
        CreatePermission(Codes.AuditViewGlobal, "Audit", "VIEW_GLOBAL", "4d064bda-bfb9-45af-afc3-0ce5412d17dd"),
        CreatePermission(Codes.ProfileView, "Profile", "VIEW", "85fb3be2-d39a-42d6-8b35-5756ab9add1f"),
        CreatePermission(Codes.ProfileEdit, "Profile", "EDIT", "dacb56af-2e69-4c44-bcfa-e384c671bbf9"),
        CreatePermission(Codes.ProfileChangePassword, "Profile", "CHANGE_PASSWORD", "b7d99040-7dba-44cb-b7aa-2674f2bb14a5"),
        CreatePermission(Codes.SettingsManage, "Settings", "MANAGE", "e887ffa1-fa5f-4505-a9b1-7116803c54ff")
    ];

    public static readonly RolePermission[] RolePermissions = BuildRolePermissions();

    public static readonly Direction Direction = new()
    {
        Id = DirectionId,
        Code = "BOOTSTRAP",
        Name = "Dirección inicial",
        IsActive = true,
        CreatedAt = Timestamp,
        UpdatedAt = Timestamp,
        Version = 1
    };

    public static readonly Area Area = new()
    {
        Id = AreaId,
        Code = "BOOTSTRAP",
        Name = "Área inicial",
        DirectionId = DirectionId,
        IsActive = true,
        CreatedAt = Timestamp,
        UpdatedAt = Timestamp,
        Version = 1
    };

    public static readonly User Superuser = new()
    {
        Id = SuperuserId,
        Legajo = "BOOTSTRAP-SUPERUSER",
        Username = "superuser",
        Email = "superuser@organizacion",
        FirstName = "Superusuario",
        LastName = "Inicial",
        PasswordHash = null,
        PasswordSetAt = null,
        Status = UserStatus.ACTIVE,
        MembershipVersion = 1,
        CreatedAt = Timestamp,
        UpdatedAt = Timestamp,
        Version = 1
    };

    public static readonly UserAreaMembership Membership = new()
    {
        Id = MembershipId,
        UserId = SuperuserId,
        AreaId = AreaId,
        RoleId = Roles.Single(role => role.Code == RoleCode.SUPERUSER).Id,
        IsActive = true,
        CreatedAt = Timestamp,
        UpdatedAt = Timestamp
    };

    public static readonly SystemSetting Timezone = new()
    {
        Key = SettingKey.TIMEZONE,
        Value = "America/Argentina/Buenos_Aires",
        UpdatedAt = Timestamp,
        UpdatedByUserId = SuperuserId,
        Version = 1
    };

    public static readonly SystemSetting PasswordPolicy = new()
    {
        Key = SettingKey.PASSWORD_POLICY,
        Value = PasswordPolicyOptions.DefaultJson,
        UpdatedAt = Timestamp,
        UpdatedByUserId = SuperuserId,
        Version = 1
    };

    public static readonly SystemSetting EmailDomains = new()
    {
        Key = SettingKey.EMAIL_DOMAINS,
        Value = "organizacion",
        UpdatedAt = Timestamp,
        UpdatedByUserId = SuperuserId,
        Version = 1
    };

    private static Permission CreatePermission(string code, string resource, string action, string id) =>
        new()
        {
            Id = Guid.Parse(id),
            Code = code,
            Resource = resource,
            Action = action
        };

    private static RolePermission[] BuildRolePermissions()
    {
        var roles = Roles.ToDictionary(role => role.Code);
        var permissions = Permissions.ToDictionary(permission => permission.Code);

        var assignments = new Dictionary<RoleCode, string[]>
        {
            [RoleCode.SUPERUSER] = Permissions
                .Select(permission => permission.Code)
                .Where(code => code != Codes.RoleManage)
                .ToArray(),
            [RoleCode.ADMINISTRATIVE] =
            [
                Codes.UserViewAssignable,
                Codes.RoleView,
                Codes.DirectionView,
                Codes.AreaView,
                Codes.TicketView,
                Codes.TicketViewDeleted,
                Codes.TicketCreate,
                Codes.TicketEdit,
                Codes.TicketAssign,
                Codes.TicketStart,
                Codes.TicketReopen,
                Codes.TicketViewHistory,
                Codes.TicketExport,
                Codes.ReceiptView,
                Codes.ReceiptDownload,
                Codes.StatisticsView,
                Codes.StatisticsExport,
                Codes.AuditView,
                Codes.ProfileView,
                Codes.ProfileEdit,
                Codes.ProfileChangePassword
            ],
            [RoleCode.AREA_MANAGER] =
            [
                Codes.UserViewAssignable,
                Codes.RoleView,
                Codes.DirectionView,
                Codes.AreaView,
                Codes.TicketView,
                Codes.TicketViewDeleted,
                Codes.TicketCreate,
                Codes.TicketEdit,
                Codes.TicketAssign,
                Codes.TicketReassign,
                Codes.TicketStart,
                Codes.TicketComplete,
                Codes.TicketCancel,
                Codes.TicketDelete,
                Codes.TicketRestore,
                Codes.TicketReopen,
                Codes.TicketViewHistory,
                Codes.TicketExport,
                Codes.ReceiptView,
                Codes.ReceiptDownload,
                Codes.ReceiptUpload,
                Codes.StatisticsView,
                Codes.StatisticsExport,
                Codes.AuditView,
                Codes.ProfileView,
                Codes.ProfileEdit,
                Codes.ProfileChangePassword
            ],
            [RoleCode.AGENT] =
            [
                Codes.RoleView,
                Codes.DirectionView,
                Codes.AreaView,
                Codes.TicketView,
                Codes.TicketTake,
                Codes.TicketStart,
                Codes.TicketComplete,
                Codes.TicketCancel,
                Codes.TicketViewHistory,
                Codes.ReceiptView,
                Codes.ReceiptDownload,
                Codes.ReceiptUpload,
                Codes.AuditView,
                Codes.ProfileView,
                Codes.ProfileEdit,
                Codes.ProfileChangePassword
            ]
        };

        return assignments
            .SelectMany(assignment => assignment.Value.Select(code => new RolePermission
            {
                RoleId = roles[assignment.Key].Id,
                PermissionId = permissions[code].Id
            }))
            .ToArray();
    }

    private static class Codes
    {
        public const string UserView = "P-USER_VIEW";
        public const string UserCreate = "P-USER_CREATE";
        public const string UserEdit = "P-USER_EDIT";
        public const string UserChangeRole = "P-USER_CHANGE_ROLE";
        public const string UserDeactivate = "P-USER_DEACTIVATE";
        public const string UserReactivate = "P-USER_REACTIVATE";
        public const string UserResetPassword = "P-USER_RESET_PASSWORD";
        public const string UserViewAssignable = "P-USER_VIEW_ASSIGNABLE";
        public const string RoleView = "P-ROLE_VIEW";
        public const string RoleManage = "P-ROLE_MANAGE";
        public const string DirectionView = "P-DIRECTION_VIEW";
        public const string DirectionManage = "P-DIRECTION_MANAGE";
        public const string AreaView = "P-AREA_VIEW";
        public const string AreaManage = "P-AREA_MANAGE";
        public const string TicketView = "P-TICKET_VIEW";
        public const string TicketViewDeleted = "P-TICKET_VIEW_DELETED";
        public const string TicketCreate = "P-TICKET_CREATE";
        public const string TicketEdit = "P-TICKET_EDIT";
        public const string TicketAssign = "P-TICKET_ASSIGN";
        public const string TicketReassign = "P-TICKET_REASSIGN";
        public const string TicketTake = "P-TICKET_TAKE";
        public const string TicketStart = "P-TICKET_START";
        public const string TicketComplete = "P-TICKET_COMPLETE";
        public const string TicketCancel = "P-TICKET_CANCEL";
        public const string TicketDelete = "P-TICKET_DELETE";
        public const string TicketRestore = "P-TICKET_RESTORE";
        public const string TicketReopen = "P-TICKET_REOPEN";
        public const string TicketViewHistory = "P-TICKET_VIEW_HISTORY";
        public const string TicketExport = "P-TICKET_EXPORT";
        public const string ReceiptView = "P-RECEIPT_VIEW";
        public const string ReceiptDownload = "P-RECEIPT_DOWNLOAD";
        public const string ReceiptUpload = "P-RECEIPT_UPLOAD";
        public const string StatisticsView = "P-STATISTICS_VIEW";
        public const string StatisticsViewGlobal = "P-STATISTICS_VIEW_GLOBAL";
        public const string StatisticsExport = "P-STATISTICS_EXPORT";
        public const string AuditView = "P-AUDIT_VIEW";
        public const string AuditViewGlobal = "P-AUDIT_VIEW_GLOBAL";
        public const string ProfileView = "P-PROFILE_VIEW";
        public const string ProfileEdit = "P-PROFILE_EDIT";
        public const string ProfileChangePassword = "P-PROFILE_CHANGE_PASSWORD";
        public const string SettingsManage = "P-SETTINGS_MANAGE";
    }
}
