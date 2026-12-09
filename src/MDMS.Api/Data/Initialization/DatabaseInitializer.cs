using MDMS.Api.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MDMS.Api.Data.Initialization;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var options = provider
            .GetRequiredService<IOptions<DatabaseInitializationOptions>>()
            .Value;
        var logger = provider.GetRequiredService<ILoggerFactory>()
            .CreateLogger("DatabaseInitializer");

        if (!options.ApplyMigrationsOnStartup)
        {
            logger.LogInformation("Automatic database migrations are disabled.");
            return;
        }

        using var timeout = CancellationTokenSource
            .CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.StartupTimeoutSeconds));

        try
        {
            var db = provider.GetRequiredService<ApplicationDbContext>();
            logger.LogInformation("Checking PostgreSQL migrations.");
            var pending = (await db.Database
                .GetPendingMigrationsAsync(timeout.Token)).ToArray();

            if (pending.Length == 0)
            {
                logger.LogInformation("Database schema is up to date.");
                return;
            }

            logger.LogInformation(
                "Applying {MigrationCount} pending migrations.", pending.Length);
            foreach (var migration in pending)
            {
                logger.LogInformation("Pending migration: {Migration}", migration);
            }

            await db.Database.MigrateAsync(timeout.Token);
            logger.LogInformation("Database migrations completed successfully.");
        }
        catch (Exception exception)
        {
            logger.LogCritical(exception, "Database initialization failed.");
            throw;
        }
    }
}
