using System.Data;
using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;

namespace RisottoDesktop.Modules.Core.Services;

/// <summary>
/// Creates SQLite connections for the current workspace database.
/// Repositories depend on this (not on a hard-coded path), so when the workspace
/// is re-pointed (e.g. attached to a profile) every repository follows automatically.
/// </summary>
public interface IDbConnectionFactory
{
    /// <summary>Open a new connection to the workspace SQLite database.</summary>
    IDbConnection CreateConnection();
}

public class SqliteConnectionFactory : IDbConnectionFactory
{
    private readonly IWorkspaceContext _workspace;

    static SqliteConnectionFactory()
    {
        // Map snake_case columns (created_at) to PascalCase properties (CreatedAt) in Dapper.
        Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;

        // SQLite has no native DateTimeOffset type. Dapper would otherwise stringify/parse it
        // inconsistently (losing the offset). Persist as round-trippable ISO-8601 TEXT so values
        // survive a write→read cycle exactly. Mirrors the sibling apps' connection factories.
        SqlMapper.AddTypeHandler(new DateTimeOffsetTypeHandler());
    }

    public SqliteConnectionFactory(IWorkspaceContext workspace)
    {
        _workspace = workspace;
    }

    public IDbConnection CreateConnection()
    {
        var connection = new SqliteConnection($"Data Source={_workspace.DatabasePath}");
        connection.Open();
        ApplyPragmas(connection);
        return connection;
    }

    /// <summary>
    /// Apply per-connection SQLite tuning. Without these the database is fragile under
    /// concurrent access (no WAL, locks fail instantly instead of waiting) and foreign-key
    /// constraints are silently ignored — SQLite disables them by default on every connection.
    /// </summary>
    private static void ApplyPragmas(SqliteConnection connection)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText =
            // Write-Ahead Logging: readers don't block writers (and vice-versa); crash-safe.
            // Persisted in the DB header, but harmless (and explicit) to set every connection.
            "PRAGMA journal_mode = WAL;" +
            // Wait up to 8s for a lock to clear instead of throwing 'database is locked' immediately.
            "PRAGMA busy_timeout = 8000;" +
            // NORMAL is the recommended durability/speed balance when using WAL.
            "PRAGMA synchronous = NORMAL;" +
            // SQLite defaults foreign-key enforcement OFF per connection — turn it on so FK
            // constraints in migrations actually hold.
            "PRAGMA foreign_keys = ON;";
        cmd.ExecuteNonQuery();
    }
}

/// <summary>
/// Dapper type handler that stores <see cref="DateTimeOffset"/> as round-trippable ISO-8601 TEXT
/// ("O" format, e.g. 2026-06-21T14:03:00.0000000+00:00) and parses it back preserving the offset.
/// </summary>
public sealed class DateTimeOffsetTypeHandler : SqlMapper.TypeHandler<DateTimeOffset>
{
    public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
    {
        parameter.DbType = DbType.String;
        parameter.Value = value.ToString("O", CultureInfo.InvariantCulture);
    }

    public override DateTimeOffset Parse(object value)
    {
        return value switch
        {
            DateTimeOffset dto => dto,
            DateTime dt => new DateTimeOffset(dt),
            string s => DateTimeOffset.Parse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
            _ => throw new DataException($"Cannot convert {value?.GetType().Name ?? "null"} to DateTimeOffset")
        };
    }
}
