using System;
using System.Data;
using System.IO;
using Microsoft.Data.Sqlite;
using Moq;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Fluent.Services;

namespace RisottoDesktop.Tests.Helpers;

/// <summary>
/// Base class for tests that need a real SQLite database with the app's FluentMigrator
/// migrations applied. Uses a short-lived temp-file database (FluentMigrator and
/// Microsoft.Data.Sqlite don't share an in-memory cache, so a file is used) and the real
/// MigrationRunner, so repository tests run against the actual schema.
///
/// Provides a <see cref="IDbConnectionFactory"/> wired to that database — inject it into
/// your Dapper repositories under test.
/// </summary>
public abstract class InMemoryDatabaseTestBase : IDisposable
{
    private readonly string _dbPath;
    protected readonly IDbConnectionFactory ConnectionFactory;
    protected readonly Mock<ILogHelper> MockLogger = new();

    protected InMemoryDatabaseTestBase()
    {
        Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;

        _dbPath = Path.Combine(Path.GetTempPath(), $"risotto_test_{Guid.NewGuid():N}.db");

        // Workspace pointing at the temp database; the connection factory + migration runner use it.
        var workspace = new Mock<IWorkspaceContext>();
        workspace.Setup(w => w.DatabasePath).Returns(_dbPath);
        workspace.Setup(w => w.RootPath).Returns(Path.GetDirectoryName(_dbPath)!);

        ConnectionFactory = new SqliteConnectionFactory(workspace.Object);

        // Apply real migrations (creates the notes table, etc.).
        new MigrationRunner(workspace.Object, MockLogger.Object).MigrateToLatestAsync().GetAwaiter().GetResult();
    }

    /// <summary>Open a connection to the test database.</summary>
    protected IDbConnection OpenConnection() => ConnectionFactory.CreateConnection();

    public virtual void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { /* best effort */ }
    }
}
