namespace GestionTickets.Infrastructure.Security;

public static class SessionTicketKeys
{
    public const string ProtectorPurpose = "GestionTickets.SessionTicket";

    public const string UserId = "user_id";

    public const string MembershipVersion = "membership_version";

    public const string SessionId = "session_id";

    public const string PasswordMustChange = "password_must_change";
}
