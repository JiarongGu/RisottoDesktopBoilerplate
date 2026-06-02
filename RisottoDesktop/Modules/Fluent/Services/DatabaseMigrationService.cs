using RisottoDesktop.Modules.Core.Helpers;

namespace RisottoDesktop.Modules.Fluent.Services;

/// <summary>
/// Coordinates running database migrations at application startup so the schema is
/// current before any repository touches the database.
/// </summary>
public interface IDatabaseMigrationService
{
    Task RunStartupMigrationsAsync();
    Task<bool> NeedsMigrationAsync();
}

public class DatabaseMigrationService : IDatabaseMigrationService
{
    private readonly IMigrationRunner _migrationRunner;
    private readonly ILogHelper _logger;

    public DatabaseMigrationService(IMigrationRunner migrationRunner, ILogHelper logger)
    {
        _migrationRunner = migrationRunner;
        _logger = logger;
    }

    public async Task RunStartupMigrationsAsync()
    {
        try
        {
            _logger.Info("Starting database migration check", "DatabaseMigrationService");

            if (!await NeedsMigrationAsync())
            {
                _logger.Info("Database is up to date, no migrations needed", "DatabaseMigrationService");
                return;
            }

            _logger.Info("Database needs migration, running pending migrations", "DatabaseMigrationService");
            await _migrationRunner.MigrateToLatestAsync();
            _logger.Info("Database migration completed successfully", "DatabaseMigrationService");
        }
        catch (Exception ex)
        {
            _logger.Error($"Database migration failed: {ex.Message}", "DatabaseMigrationService", ex);
            throw;
        }
    }

    public async Task<bool> NeedsMigrationAsync()
    {
        var isUpToDate = await _migrationRunner.IsDatabaseUpToDateAsync();
        return !isUpToDate;
    }
}
