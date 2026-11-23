namespace GestionTickets.Domain.Enums;

public enum AuditAction
{
    CREATE,
    UPDATE,
    DELETE,
    RESTORE,
    ASSIGN,
    REASSIGN,
    TAKE,
    START,
    COMPLETE,
    CANCEL,
    REOPEN,
    DEACTIVATE,
    REACTIVATE,
    ROLE_CHANGE,
    MEMBERSHIP_CHANGE,
    SETTING_CHANGE
}
