using GestionTickets.Application.Features.Passwords;
using GestionTickets.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestionTickets.Infrastructure.Security;

internal sealed class SuperuserBootstrapService : ISuperuserBootstrapService
{
    private readonly GestionTicketsDbContext _db;
    private readonly IPasswordHashService _passwordHashService;
    private readonly IPasswordPolicyService _passwordPolicyService;
    private readonly IProvisionalPasswordGenerator _passwordGenerator;
    private readonly IProvisionalCredentialDelivery _delivery;

    public SuperuserBootstrapService(
        GestionTicketsDbContext db,
        IPasswordHashService passwordHashService,
        IPasswordPolicyService passwordPolicyService,
        IProvisionalPasswordGenerator passwordGenerator,
        IProvisionalCredentialDelivery delivery)
    {
        _db = db;
        _passwordHashService = passwordHashService;
        _passwordPolicyService = passwordPolicyService;
        _passwordGenerator = passwordGenerator;
        _delivery = delivery;
    }

    public async Task<SuperuserBootstrapResult> BootstrapAsync(CancellationToken cancellationToken = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == SeedData.SuperuserId, cancellationToken);

        if (user is null || user.PasswordHash is not null)
        {
            return new SuperuserBootstrapResult(false, null);
        }

        var password = _passwordGenerator.Generate();
        var options = await _passwordPolicyService.GetOptionsAsync(cancellationToken);
        var issuedAt = DateTimeOffset.UtcNow;
        var hash = _passwordHashService.Hash(password, user);
        var expiresAt = ProvisionalPasswordExpiry.Calculate(issuedAt, options);

        var affected = await _db.Users
            .Where(item => item.Id == SeedData.SuperuserId && item.PasswordHash == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.PasswordHash, hash)
                    .SetProperty(item => item.PasswordSetAt, issuedAt)
                    .SetProperty(item => item.PasswordMustChange, true)
                    .SetProperty(item => item.ProvisionalPasswordExpiresAt, expiresAt),
                cancellationToken);

        if (affected == 0)
        {
            return new SuperuserBootstrapResult(false, null);
        }

        _delivery.Deliver(password);
        return new SuperuserBootstrapResult(true, password);
    }
}
