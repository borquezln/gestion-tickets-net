using Microsoft.AspNetCore.Http;

namespace GestionTickets.Application.Abstractions;

public interface ICsrfService
{
    Task<string> GenerateAsync(HttpContext context, CancellationToken cancellationToken = default);

    Task<bool> ValidateAsync(HttpContext context, string token, CancellationToken cancellationToken = default);

    bool ValidatePreSession(string token);

    bool IsOriginAllowed(string? origin);
}
