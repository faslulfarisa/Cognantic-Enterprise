using Cognantic.Application.Common.Interfaces;
using Cognantic.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // ... your existing DbContext registrations
        services.AddScoped<ICognanticDbContext>(provider => provider.GetRequiredService<CognanticDbContext>());

        // ADD THIS LINE:
        services.AddTransient<IEmailService, IEmailService>();

        return services;
    }
}