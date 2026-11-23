using GestionTickets.Api.Configuration;
using GestionTickets.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiConfiguration(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors(CorsSettings.PolicyName);

app.Run();

// Exposes the entry point to the integration tests.
public partial class Program
{
}
