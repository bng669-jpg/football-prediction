using Football.Infrastructure.ApiFootball;
using Football.Infrastructure.ApiFootball.Importers;
using Football.Infrastructure.ApiFootball.Options;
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
        // ── PostgreSQL ───────────────────────────────────────────────────────
        var connectionString = configuration.GetConnectionString("FootballDatabase")
            ?? throw new InvalidOperationException(
                "Connection string 'FootballDatabase' is required. " +
                "Set ConnectionStrings__FootballDatabase environment variable.");

        services.AddDbContext<FootballDbContext>(options =>
            options.UseNpgsql(connectionString));

        // ── API-Football ─────────────────────────────────────────────────────
        services.AddOptions<ApiFootballOptions>()
            .BindConfiguration(ApiFootballOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<IApiFootballClient, ApiFootballClient>((sp, client) =>
        {
            var opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ApiFootballOptions>>().Value;

            if (string.IsNullOrWhiteSpace(opts.ApiKey) || opts.ApiKey == "replace_me")
                throw new InvalidOperationException(
                    "ApiFootball__ApiKey no está configurada. " +
                    "Establece la variable de entorno antes de ejecutar el Worker.");

            client.BaseAddress = new Uri(opts.BaseUrl.TrimEnd('/') + "/");
            // Never log this header.
            client.DefaultRequestHeaders.Add("x-apisports-key", opts.ApiKey);
        });

        services.AddScoped<FixtureImporter>();

        return services;
    }
}
