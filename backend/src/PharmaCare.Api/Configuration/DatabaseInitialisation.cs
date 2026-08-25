using Microsoft.EntityFrameworkCore;
using PharmaCare.Infrastructure.Persistence;

namespace PharmaCare.Api.Configuration;

public static class DatabaseInitialisation
{
    /// <summary>
    /// Applies pending migrations and seeds reference data when
    /// <c>Database:MigrateOnStartup</c> / <c>Database:SeedOnStartup</c> are enabled.
    /// </summary>
    public static async Task InitialiseDatabaseAsync(this WebApplication app)
    {
        var configuration = app.Configuration;
        var migrate = configuration.GetValue("Database:MigrateOnStartup", false);
        var seed = configuration.GetValue("Database:SeedOnStartup", false);

        if (!migrate && !seed)
        {
            return;
        }

        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        try
        {
            if (migrate)
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                await context.Database.MigrateAsync();
                logger.LogInformation("Database migrations applied");
            }

            if (seed)
            {
                var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
                await seeder.SeedAsync();
            }
        }
        catch (Exception exception)
        {
            logger.LogCritical(exception, "Database initialisation failed");
            throw;
        }
    }
}
