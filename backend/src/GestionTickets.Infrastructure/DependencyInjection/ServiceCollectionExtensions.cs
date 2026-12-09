using GestionTickets.Application.Abstractions;
using GestionTickets.Application.Features.Auth;
using GestionTickets.Application.Features.Passwords;
using GestionTickets.Application.Features.Users;
using GestionTickets.Infrastructure.Persistence;
using GestionTickets.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTickets.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("Default");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Default is required. Configure it with User Secrets or environment variables.");
        }

        services.AddDbContext<GestionTicketsDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(
                    typeof(GestionTicketsDbContext).Assembly.GetName().Name!)));

        services.AddDataProtection()
            .PersistKeysToDbContext<GestionTicketsDbContext>()
            .SetApplicationName("GestionTickets");
        services.Configure<KeyManagementOptions>(options => options.AutoGenerateKeys = true);
        services.AddSingleton<ITicketStore, PostgresTicketStore>();
        services.AddScoped<ISessionRevalidationService, SessionRevalidationService>();

        services.AddScoped<ISystemSettingReader, SystemSettingReader>();
        services.AddScoped<ISystemSettingWriter, SystemSettingWriter>();
        services.AddScoped<IPasswordPolicyService, PasswordPolicyService>();
        services.AddSingleton<IPasswordHashService, PasswordHashService>();
        services.AddSingleton<IProvisionalPasswordGenerator, ProvisionalPasswordGenerator>();
        services.AddScoped<IUserIdentityRules, UserIdentityRules>();
        services.AddSingleton<IProvisionalCredentialDelivery, ConsoleProvisionalCredentialDelivery>();
        services.AddScoped<ISuperuserBootstrapService, SuperuserBootstrapService>();
        services.AddScoped<ILoginAttemptService, LoginAttemptService>();
        services.AddScoped<ISecurityEventService, SecurityEventService>();
        services.AddScoped<IUserAccountRepository, UserAccountRepository>();
        services.AddScoped<ILoginService, LoginService>();

        return services;
    }
}
