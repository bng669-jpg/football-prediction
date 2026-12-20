using Football.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Football.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("FootballDatabase")
            ?? throw new InvalidOperationException(
                "Connection string 'FootballDatabase' is required. " +
                "Set ConnectionStrings__FootballDatabase environment variable.");

        services.AddDbContext<FootballDbContext>(options =>
            options.UseNpgsql(connectionString));

        return services;
    }
}
