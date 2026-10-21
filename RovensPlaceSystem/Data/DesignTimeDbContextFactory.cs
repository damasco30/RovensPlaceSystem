using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RovensPlaceSystem.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<RovensPlaceDbContext>
{
    public RovensPlaceDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<RovensPlaceDbContext>()
            .UseSqlite("Data Source=RovensPlace.db")
            .Options;

        return new RovensPlaceDbContext(options);
    }
}

public class PostgresDesignTimeDbContextFactory : IDesignTimeDbContextFactory<RovensPlacePostgresMigrationsDbContext>
{
    public RovensPlacePostgresMigrationsDbContext CreateDbContext(string[] args)
    {
        var configuredUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
        var connectionString = string.IsNullOrWhiteSpace(configuredUrl)
            ? "Host=localhost;Database=rovensplace;Username=postgres;Password=design-time-only;SSL Mode=Require"
            : PostgresConnectionString.Normalize(configuredUrl);
        var options = new DbContextOptionsBuilder<RovensPlacePostgresMigrationsDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new RovensPlacePostgresMigrationsDbContext(options);
    }
}
