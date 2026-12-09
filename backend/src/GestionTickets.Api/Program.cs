using GestionTickets.Api.Configuration;
using GestionTickets.Api.Endpoints;
using GestionTickets.Api.Middleware;
using GestionTickets.Application.Features.Passwords;
using GestionTickets.Infrastructure.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiConfiguration(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiAuthentication();
builder.Services.AddApiCsrf(builder.Configuration);

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("Bootstrap:Superuser") && Environment.UserInteractive)
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<ISuperuserBootstrapService>().BootstrapAsync();
}

app.UseMiddleware<ApiErrorHandlingMiddleware>();
app.UseHttpsRedirection();
app.UseRouting();
app.UseCors(CorsSettings.PolicyName);
app.UseAuthentication();
app.UseMiddleware<CsrfMiddleware>();

app.MapAuthEndpoints();

app.Run();

// Exposes the entry point to the integration tests.
public partial class Program
{
}
