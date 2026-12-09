namespace GestionTickets.Application.Features.Auth;

public sealed record MembershipInfo(Guid AreaId, string AreaCode, Guid RoleId, string RoleCode, bool IsActive);

public sealed record UserIdentity(
    Guid Id,
    string Legajo,
    string Username,
    string Email,
    string FirstName,
    string LastName,
    DateTimeOffset? LastLoginAt,
    bool PasswordMustChange,
    int MembershipVersion,
    IReadOnlyList<MembershipInfo> Memberships,
    IReadOnlyList<string> Permissions);
