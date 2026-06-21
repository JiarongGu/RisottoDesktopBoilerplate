using System;
using System.Data;
using System.IO;
using Dapper;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Moq;
using RisottoDesktop.Modules.Core.Services;
using Xunit;

namespace RisottoDesktop.Tests.Modules.Core.Services;

/// <summary>
/// Verifies the SQLite connection factory applies the production-hardening PRAGMAs on every
/// connection and round-trips <see cref="DateTimeOffset"/> losslessly through Dapper.
/// </summary>
public class DbConnectionFactoryTests : IDisposable
{
    private readonly string _dbPath;
    private readonly SqliteConnectionFactory _factory;

    public DbConnectionFactoryTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"risotto_dbfactory_{Guid.NewGuid():N}.db");
        var workspace = new Mock<IWorkspaceContext>();
        workspace.Setup(w => w.DatabasePath).Returns(_dbPath);
        workspace.Setup(w => w.RootPath).Returns(Path.GetDirectoryName(_dbPath)!);
        _factory = new SqliteConnectionFactory(workspace.Object);
    }

    [Fact]
    public void CreateConnection_EnablesForeignKeys()
    {
        using var conn = _factory.CreateConnection();
        conn.ExecuteScalar<long>("PRAGMA foreign_keys;").Should().Be(1);
    }

    [Fact]
    public void CreateConnection_SetsBusyTimeout()
    {
        using var conn = _factory.CreateConnection();
        conn.ExecuteScalar<long>("PRAGMA busy_timeout;").Should().Be(8000);
    }

    [Fact]
    public void CreateConnection_UsesWalJournalAndNormalSynchronous()
    {
        using var conn = _factory.CreateConnection();
        conn.ExecuteScalar<string>("PRAGMA journal_mode;").Should().Be("wal");
        // synchronous NORMAL == 1
        conn.ExecuteScalar<long>("PRAGMA synchronous;").Should().Be(1);
    }

    [Fact]
    public void DateTimeOffset_RoundTrips_PreservingOffset()
    {
        var original = new DateTimeOffset(2026, 6, 21, 14, 3, 0, TimeSpan.FromHours(8));

        using var conn = _factory.CreateConnection();
        conn.Execute("CREATE TABLE t (id INTEGER PRIMARY KEY, at TEXT NOT NULL);");
        conn.Execute("INSERT INTO t (id, at) VALUES (1, @At);", new { At = original });

        var read = conn.ExecuteScalar<DateTimeOffset>("SELECT at FROM t WHERE id = 1;");

        read.Should().Be(original);
        read.Offset.Should().Be(TimeSpan.FromHours(8));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { if (File.Exists(_dbPath)) File.Delete(_dbPath); } catch { /* best effort */ }
    }
}
