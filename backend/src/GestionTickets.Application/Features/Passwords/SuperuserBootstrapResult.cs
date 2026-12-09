namespace GestionTickets.Application.Features.Passwords;

public sealed record SuperuserBootstrapResult(bool CredentialGenerated, string? ProvisionalPassword);

public interface ISuperuserBootstrapService
{
    Task<SuperuserBootstrapResult> BootstrapAsync(CancellationToken cancellationToken = default);
}
