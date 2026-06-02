using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Services;

namespace RisottoDesktop.Modules.Fluent.Services;

public interface IMigrationRunner
{
    /// <summary>Run all pending migrations for the current workspace database.</summary>
    Task MigrateToLatestAsync();

    /// <summary>Migrate to a specific version.</summary>
    Task MigrateToVersionAsync(long targetVersion);

    /// <summary>Get the list of pending (unapplied) migration types.</summary>
    Task<List<Type>> GetPendingMigrationsAsync();

    /// <summary>Check whether the database has no pending migrations.</summary>
    Task<bool> IsDatabaseUpToDateAsync();
}

/// <summary>
/// Runs database migrations using FluentMigrator against the current workspace database.
/// The connection string is derived from <see cref="IWorkspaceContext.DatabasePath"/>, so the
/// database location follows the workspace (default root today, per-profile later).
/// </summary>
public class MigrationRunner : IMigrationRunner
{
    private readonly ILogHelper _logger;
    private readonly string _connectionString;

    public MigrationRunner(IWorkspaceContext workspace, ILogHelper logger)
    {
        _logger = logger;

        var path = workspace.DatabasePath;
        _connectionString = path.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
            ? path
            : $"Data Source={path}";
    }

    public Task<List<Type>> GetPendingMigrationsAsync()
    {
        try
        {
            var serviceProvider = CreateServices();
            using var scope = serviceProvider.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<FluentMigrator.Runner.IMigrationRunner>();
            var versionLoader = scope.ServiceProvider.GetRequiredService<IVersionLoader>();

            var appliedVersions = versionLoader.VersionInfo.AppliedMigrations();
            var allMigrations = runner.MigrationLoader.LoadMigrations();
            var pendingMigrations = allMigrations
                .Where(m => !appliedVersions.Contains(m.Key))
                .Select(m => m.Value.Migration.GetType())
                .ToList();

            return Task.FromResult(pendingMigrations);
        }
        catch (Exception ex)
        {
            _logger.Error($"Failed to check pending migrations: {ex.Message}", "MigrationRunner", ex);
            // If we can't determine, assume migrations are needed to be safe
            return Task.FromResult(new List<Type> { typeof(object) });
        }
    }

    public async Task<bool> IsDatabaseUpToDateAsync()
    {
        var pending = await GetPendingMigrationsAsync();
        return pending.Count == 0;
    }

    public Task MigrateToLatestAsync()
    {
        _logger.Info("Starting migration to latest version", "MigrationRunner");
        try
        {
            var serviceProvider = CreateServices();
            using var scope = serviceProvider.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<FluentMigrator.Runner.IMigrationRunner>();
            runner.MigrateUp();

            _logger.Info("Migration completed successfully", "MigrationRunner");
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.Error($"Migration failed: {ex.Message}", "MigrationRunner", ex);
            throw;
        }
    }

    public Task MigrateToVersionAsync(long targetVersion)
    {
        _logger.Info($"Migrating to version {targetVersion}", "MigrationRunner");
        try
        {
            var serviceProvider = CreateServices();
            using var scope = serviceProvider.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<FluentMigrator.Runner.IMigrationRunner>();
            runner.MigrateUp(targetVersion);

            _logger.Info($"Migration to version {targetVersion} completed successfully", "MigrationRunner");
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.Error($"Migration to version {targetVersion} failed: {ex.Message}", "MigrationRunner", ex);
            throw;
        }
    }

    private IServiceProvider CreateServices()
    {
        // Migrations live in this assembly (RisottoDesktop) under Modules/Fluent/Migrations.
        var migrationAssembly = typeof(MigrationRunner).Assembly;

        var services = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddSQLite()
                .WithGlobalConnectionString(_connectionString)
                .ScanIn(migrationAssembly).For.Migrations())
            .AddLogging(lb => { /* no console logging */ });

        var provider = services.BuildServiceProvider(false);
        _logger.Info($"FluentMigrator configured with connection: {_connectionString}", "MigrationRunner");
        return provider;
    }
}
