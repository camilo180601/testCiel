using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TriviaGame.Application.Common.Interfaces;
using TriviaGame.Application.Services;
using TriviaGame.Infrastructure.Persistence;

namespace TriviaGame.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<TriviaDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("TriviaDb")));

        services.AddScoped<ITriviaDbContext>(provider => provider.GetRequiredService<TriviaDbContext>());
        services.AddScoped<IGameService, GameService>();
        services.AddScoped<IConfigurationService, ConfigurationService>();

        return services;
    }
}
