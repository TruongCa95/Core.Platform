using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

public class MySqlDBContextFactory : IDesignTimeDbContextFactory<MySqlDBContext>
{
    /// <summary>The host project's UserSecretsId (Core.Platform.csproj), so dotnet ef finds the same connection string.</summary>
    private const string HostUserSecretsId = "73e622e6-3176-4323-b05b-b0576afccdde";

    public MySqlDBContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";

        // Set the base path to the directory where appsettings.json is located
        var basePath = Path.Combine(Directory.GetCurrentDirectory(), @"..\Core.Platform");

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            // The connection string is not in appsettings: the host's user-secrets (local) or the environment.
            .AddUserSecrets(HostUserSecretsId)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("CorePlatformConnectionString");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:CorePlatformConnectionString is not set (user-secrets of Core.Platform, or the environment).");

        var optionsBuilder = new DbContextOptionsBuilder<MySqlDBContext>();
        optionsBuilder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));

        return new MySqlDBContext(optionsBuilder.Options);
    }
}