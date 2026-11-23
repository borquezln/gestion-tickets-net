namespace GestionTickets.Domain.Enums;

public enum SecurityEventType
{
    LOGIN_SUCCESS,
    LOGIN_FAILURE,
    LOGOUT,
    ACCOUNT_LOCKED,
    RATE_LIMITED,
    SESSION_INVALIDATED
}
