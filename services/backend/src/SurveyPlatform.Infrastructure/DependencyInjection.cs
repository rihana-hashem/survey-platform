using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SurveyPlatform.Application.Abstractions;
using SurveyPlatform.Infrastructure.Persistence;

namespace SurveyPlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("SurveyPlatform");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Configure ConnectionStrings:SurveyPlatform before starting the API.");
        }

        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.AddDbContext<SurveyPlatformDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<SurveyPlatformDbContext>());
        return services;
    }
}
