using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Football.Infrastructure.Persistence;

// Used by `dotnet ef` at design time (migrations). Not used at runtime.
internal sealed class FootballDbContextFactory : IDesignTimeDbContextFactory<FootballDbContext>
{
    public FootballDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__FootballDatabase")
            ?? "Host=localhost;Port=5432;Database=football_dev;Username=football_app;Password=change_me";

        var options = new DbContextOptionsBuilder<FootballDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new FootballDbContext(options);
    }
}
