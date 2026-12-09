using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace GestionTickets.Application.Abstractions;

public interface ISessionRevalidationService
{
    Task<bool> RevalidateAsync(
        ClaimsPrincipal principal,
        AuthenticationProperties properties,
        CancellationToken cancellationToken = default);
}
