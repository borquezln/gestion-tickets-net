using GestionTickets.Application.Features.Passwords;

namespace GestionTickets.Infrastructure.Security;

internal sealed class ConsoleProvisionalCredentialDelivery : IProvisionalCredentialDelivery
{
    public void Deliver(string password)
    {
        // Solo sesión interactiva controlada. Nunca ILogger ni sinks persistentes (PD-007).
        // En CI o arranque no interactivo no se escribe nada, evitando captura en logs.
        if (!Environment.UserInteractive)
        {
            return;
        }

        Console.Out.WriteLine("SUPERUSER provisional password (shown once): " + password);
    }
}
