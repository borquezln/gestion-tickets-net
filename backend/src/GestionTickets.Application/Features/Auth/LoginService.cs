using GestionTickets.Application.Abstractions;
using GestionTickets.Application.Features.Passwords;
using GestionTickets.Domain.Entities;
using GestionTickets.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace GestionTickets.Application.Features.Auth;

public interface ILoginService
{
    Task<LoginResult> LoginAsync(
        string identifier,
        string password,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    Task<UserIdentity?> CompleteSuccessfulLoginAsync(
        Guid userId,
        string identifier,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);
}

public sealed class LoginService(
    IUserAccountRepository accounts,
    IPasswordHashService passwordHashService,
    ILoginAttemptService attempts,
    ISecurityEventService securityEvents) : ILoginService
{
    public async Task<LoginResult> LoginAsync(
        string identifier,
        string password,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var normalizedIdentifier = NormalizeIdentifier(identifier);
        var ipKey = NormalizeIp(ipAddress);

        var ipResult = await attempts.CheckAsync(LoginAttemptScope.IP, ipKey, cancellationToken);
        if (ipResult.Blocked)
        {
            await securityEvents.RecordAsync(
                SecurityEventType.RATE_LIMITED,
                false,
                identifier: normalizedIdentifier,
                ipAddress: ipKey,
                userAgent: userAgent,
                cancellationToken: cancellationToken);
            return new LoginResult(LoginStatus.RateLimited, RetryAfter: ipResult.RetryAfter);
        }

        var identifierResult = await attempts.CheckAsync(
            LoginAttemptScope.IDENTIFIER,
            normalizedIdentifier,
            cancellationToken);
        if (identifierResult.Blocked)
        {
            await securityEvents.RecordAsync(
                SecurityEventType.ACCOUNT_LOCKED,
                false,
                identifier: normalizedIdentifier,
                ipAddress: ipKey,
                userAgent: userAgent,
                cancellationToken: cancellationToken);
            return new LoginResult(LoginStatus.RateLimited, RetryAfter: identifierResult.RetryAfter);
        }

        var account = await accounts.FindByIdentifierAsync(normalizedIdentifier, cancellationToken);
        var verification = VerifyPassword(account, password);

        if (verification != PasswordVerificationResult.Success
            && verification != PasswordVerificationResult.SuccessRehashNeeded)
        {
            // La comprobación previa no alcanza bajo concurrencia: varias
            // solicitudes pueden pasar CheckAsync antes de que alguna registre
            // el fallo. RecordAsync es atómico y devuelve si esta solicitud
            // quedó dentro del límite; las que pierden la carrera se rechazan
            // sin incrementar el contador.
            var ipAttempt = await attempts.RecordAsync(
                LoginAttemptScope.IP,
                ipKey,
                cancellationToken);
            if (ipAttempt.Blocked)
            {
                await securityEvents.RecordAsync(
                    SecurityEventType.RATE_LIMITED,
                    false,
                    identifier: normalizedIdentifier,
                    ipAddress: ipKey,
                    userAgent: userAgent,
                    cancellationToken: cancellationToken);
                return new LoginResult(LoginStatus.RateLimited, RetryAfter: ipAttempt.RetryAfter);
            }

            var identifierAttempt = await attempts.RecordAsync(
                LoginAttemptScope.IDENTIFIER,
                normalizedIdentifier,
                cancellationToken);
            if (identifierAttempt.Blocked)
            {
                await securityEvents.RecordAsync(
                    SecurityEventType.ACCOUNT_LOCKED,
                    false,
                    identifier: normalizedIdentifier,
                    ipAddress: ipKey,
                    userAgent: userAgent,
                    cancellationToken: cancellationToken);
                return new LoginResult(
                    LoginStatus.RateLimited,
                    RetryAfter: identifierAttempt.RetryAfter);
            }

            await securityEvents.RecordAsync(
                SecurityEventType.LOGIN_FAILURE,
                false,
                account?.Id,
                normalizedIdentifier,
                ipKey,
                userAgent,
                cancellationToken);
            return new LoginResult(LoginStatus.InvalidCredentials);
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded
            && account!.PasswordHash is not null)
        {
            var replacementHash = passwordHashService.Hash(password, new User { Id = account.Id });
            await accounts.UpdatePasswordHashAsync(
                account.Id,
                account.PasswordHash,
                replacementHash,
                cancellationToken);
        }

        var identity = await accounts.GetIdentityAsync(account!.Id, cancellationToken);
        return identity is null
            ? new LoginResult(LoginStatus.InvalidCredentials)
            : new LoginResult(LoginStatus.Success, identity);
    }

    public async Task<UserIdentity?> CompleteSuccessfulLoginAsync(
        Guid userId,
        string identifier,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var normalizedIdentifier = NormalizeIdentifier(identifier);
        var ipKey = NormalizeIp(ipAddress);

        await accounts.RecordSuccessfulLoginAsync(userId, DateTimeOffset.UtcNow, cancellationToken);

        var identity = await accounts.GetIdentityAsync(userId, cancellationToken);
        if (identity is null)
        {
            return null;
        }

        await attempts.ResetAsync(LoginAttemptScope.IDENTIFIER, normalizedIdentifier, cancellationToken);
        await attempts.ResetAsync(LoginAttemptScope.IP, ipKey, cancellationToken);
        await securityEvents.RecordAsync(
            SecurityEventType.LOGIN_SUCCESS,
            true,
            userId,
            normalizedIdentifier,
            ipKey,
            userAgent,
            cancellationToken);

        return identity;
    }

    private PasswordVerificationResult VerifyPassword(UserAccount? account, string password)
    {
        if (account is null
            || account.Status != UserStatus.ACTIVE
            || account.PasswordHash is null
            || !account.Memberships.Any(membership => membership.IsActive)
            || (account.PasswordMustChange
                && account.ProvisionalPasswordExpiresAt is not null
                && account.ProvisionalPasswordExpiresAt <= DateTimeOffset.UtcNow))
        {
            // Se verifica siempre un hash ficticio para que los rechazos por
            // identificador inexistente o estado inválido tengan un coste
            // criptográfico equivalente al de una verificación real.
            passwordHashService.VerifyDummyHash(password);
            return PasswordVerificationResult.Failed;
        }

        var user = new User { PasswordHash = account.PasswordHash };
        return passwordHashService.Verify(user, password);
    }

    private static string NormalizeIdentifier(string identifier) => identifier.Trim().ToLowerInvariant();

    private static string NormalizeIp(string? ipAddress) =>
        string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress.Trim();
}
