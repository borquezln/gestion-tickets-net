using System.Security.Cryptography;
using System.Text;
using GestionTickets.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTickets.Infrastructure.Tests;

public sealed class CsrfCryptographyTests
{
    private const string ApplicationName = "GestionTickets.Csrf.CryptoTests";

    private const string LegacyPurpose = "GestionTickets.Csrf.Session";

    [Fact]
    public void Token_is_validated_by_a_different_instance_sharing_the_keyring()
    {
        var directory = Directory.CreateTempSubdirectory("gestion-tickets-csrf-");

        try
        {
            using var provider = BuildProvider(directory.FullName);
            var dataProtection = provider.GetRequiredService<IDataProtectionProvider>();
            var issuer = new CsrfService(dataProtection, []);
            var validator = new CsrfService(dataProtection, []);
            var sessionId = Guid.NewGuid().ToString("N");

            var token = issuer.GenerateForSession(sessionId);

            Assert.True(validator.ValidateSessionToken(sessionId, token));
            Assert.False(validator.ValidateSessionToken(Guid.NewGuid().ToString("N"), token));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Knowing_the_key_id_does_not_allow_forging_a_token()
    {
        var directory = Directory.CreateTempSubdirectory("gestion-tickets-csrf-");

        try
        {
            using var provider = BuildProvider(directory.FullName);
            var dataProtection = provider.GetRequiredService<IDataProtectionProvider>();
            var service = new CsrfService(dataProtection, []);
            var sessionId = Guid.NewGuid().ToString("N");
            var realToken = service.GenerateForSession(sessionId);

            var keyId = provider.GetRequiredService<IKeyManager>()
                .GetAllKeys()
                .First(key => !key.IsRevoked)
                .KeyId;

            var reconstructedKey = HMACSHA256.HashData(
                keyId.ToByteArray(),
                Encoding.UTF8.GetBytes(LegacyPurpose));
            var forgedToken = ToBase64Url(
                HMACSHA256.HashData(reconstructedKey, Encoding.UTF8.GetBytes(sessionId)));

            Assert.True(service.ValidateSessionToken(sessionId, realToken));
            Assert.False(service.ValidateSessionToken(sessionId, forgedToken));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Token_remains_valid_after_key_rotation()
    {
        var directory = Directory.CreateTempSubdirectory("gestion-tickets-csrf-");

        try
        {
            using var provider = BuildProvider(directory.FullName);
            var dataProtection = provider.GetRequiredService<IDataProtectionProvider>();
            var keyManager = provider.GetRequiredService<IKeyManager>();
            var issuer = new CsrfService(dataProtection, []);
            var sessionId = Guid.NewGuid().ToString("N");
            var token = issuer.GenerateForSession(sessionId);

            keyManager.CreateNewKey(
                DateTimeOffset.UtcNow.AddMinutes(-1),
                DateTimeOffset.UtcNow.AddDays(30));

            var validator = new CsrfService(dataProtection, []);

            Assert.True(validator.ValidateSessionToken(sessionId, token));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Revoked_keys_stop_validating_existing_tokens()
    {
        var directory = Directory.CreateTempSubdirectory("gestion-tickets-csrf-");

        try
        {
            using var provider = BuildProvider(directory.FullName);
            var dataProtection = provider.GetRequiredService<IDataProtectionProvider>();
            var service = new CsrfService(dataProtection, []);
            var sessionId = Guid.NewGuid().ToString("N");
            var token = service.GenerateForSession(sessionId);

            Assert.True(service.ValidateSessionToken(sessionId, token));

            provider.GetRequiredService<IKeyManager>().RevokeAllKeys(
                DateTimeOffset.UtcNow,
                "Compromiso de clave CSRF");

            using var reloadedProvider = BuildProvider(directory.FullName);
            var reloadedProtection = reloadedProvider.GetRequiredService<IDataProtectionProvider>();
            var validator = new CsrfService(reloadedProtection, []);

            Assert.False(validator.ValidateSessionToken(sessionId, token));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    private static void DeleteDirectory(DirectoryInfo directory)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                directory.Delete(recursive: true);
                return;
            }
            catch (IOException) when (attempt < 10)
            {
                Thread.Sleep(100);
            }
            catch (UnauthorizedAccessException) when (attempt < 10)
            {
                Thread.Sleep(100);
            }
        }
    }

    private static ServiceProvider BuildProvider(string directory)
    {
        var services = new ServiceCollection();
        services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(directory))
            .SetApplicationName(ApplicationName);
        return services.BuildServiceProvider();
    }

    private static string ToBase64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
