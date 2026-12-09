using GestionTickets.Application.Abstractions;
using GestionTickets.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;

namespace GestionTickets.Api.Configuration;

public static class CsrfConfiguration
{
    public static IServiceCollection AddApiCsrf(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var origins = configuration
            .GetSection(CorsSettings.SectionName)
            .Get<CorsSettings>()?
            .AllowedOrigins ?? [];

        services.AddSingleton<ICsrfService>(sp => new CsrfService(
            sp.GetRequiredService<IDataProtectionProvider>(),
            origins));

        return services;
    }
}
