using System.Data;
using System.Text.RegularExpressions;
using Dapper;
using FluentMigrator;
using RisottoDesktop.Modules.Core.Constants;
using RisottoDesktop.Modules.Core.Exceptions;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Services;
using RisottoDesktop.Modules.Fluent.Services;
using RisottoDesktop.Modules.SqliteAdmin.Models;

namespace RisottoDesktop.Modules.SqliteAdmin.Services;

/// <summary>
/// Read-only inspector for the workspace SQLite database — backs the built-in SQLite management UI.
/// Lists tables, reads schema/rows, runs ad-hoc READ-ONLY queries (writes are rejected), and reports
/// migration status. Depends only on <see cref="IDbConnectionFactory"/> + the Fluent migration layer,
/// so it follows the workspace database wherever it points.
/// </summary>
public interface ISqliteAdminService
{
    Task<List<string>> ListTablesAsync();
    Task<SqliteTableSchema> GetSchemaAsync(string table);
    Task<SqliteRowsResult> GetRowsAsync(string table, int limit, int offset);
    Task<SqliteQueryResult> RunQueryAsync(string sql);
    Task<MigrationStatus> GetMigrationStatusAsync();
}

public class SqliteAdminService : ISqliteAdminService
{
    /// <summary>Hard cap on rows returned by browse + ad-hoc query, regardless of requested limit.</summary>
    private const int MaxRows = 500;

    // A read-only statement must start with one of these (after trimming/uppercasing).
    private static readonly string[] AllowedPrefixes = { "SELECT", "WITH", "PRAGMA", "EXPLAIN" };

    // Write/DDL keywords that must never appear as a statement verb in an ad-hoc query.
    private static readonly Regex ForbiddenVerb = new(
        @"(?<![\w])(INSERT|UPDATE|DELETE|DROP|ALTER|CREATE|REPLACE|TRUNCATE|ATTACH|DETACH|REINDEX|VACUUM|GRANT|REVOKE)(?![\w])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly IDbConnectionFactory _connectionFactory;
    private readonly IMigrationRunner _migrationRunner;
    private readonly ILogHelper _logger;

    public SqliteAdminService(
        IDbConnectionFactory connectionFactory,
        IMigrationRunner migrationRunner,
        ILogHelper logger)
    {
        _connectionFactory = connectionFactory;
        _migrationRunner = migrationRunner;
        _logger = logger;
    }

    public async Task<List<string>> ListTablesAsync()
    {
        using var c = _connectionFactory.CreateConnection();
        var names = await c.QueryAsync<string>(
            @"SELECT name FROM sqlite_master
              WHERE type = 'table' AND name NOT LIKE 'sqlite_%'
              ORDER BY name");
        return names.ToList();
    }

    public async Task<SqliteTableSchema> GetSchemaAsync(string table)
    {
        await EnsureKnownTableAsync(table).ConfigureAwait(false);

        using var c = _connectionFactory.CreateConnection();

        // PRAGMA can't be parameterized; the identifier is validated against the real table list above
        // and re-quoted here, so there is no injection surface.
        var quoted = QuoteIdentifier(table);

        var columns = (await c.QueryAsync($"PRAGMA table_info({quoted})"))
            .Select(r =>
            {
                var d = (IDictionary<string, object?>)r;
                return new SqliteColumnInfo
                {
                    Cid = Convert.ToInt32(d["cid"]),
                    Name = (string)d["name"]!,
                    Type = d["type"] as string ?? string.Empty,
                    NotNull = Convert.ToInt64(d["notnull"]) != 0,
                    DefaultValue = d["dflt_value"] as string,
                    PrimaryKey = Convert.ToInt32(d["pk"]),
                };
            })
            .ToList();

        var indexes = (await c.QueryAsync($"PRAGMA index_list({quoted})"))
            .Select(r =>
            {
                var d = (IDictionary<string, object?>)r;
                return new SqliteIndexInfo
                {
                    Name = (string)d["name"]!,
                    Unique = Convert.ToInt64(d["unique"]) != 0,
                    Origin = d.TryGetValue("origin", out var o) ? o as string ?? string.Empty : string.Empty,
                    Partial = d.TryGetValue("partial", out var p) && Convert.ToInt64(p) != 0,
                };
            })
            .ToList();

        return new SqliteTableSchema { Table = table, Columns = columns, Indexes = indexes };
    }

    public async Task<SqliteRowsResult> GetRowsAsync(string table, int limit, int offset)
    {
        await EnsureKnownTableAsync(table).ConfigureAwait(false);

        var cappedLimit = Math.Clamp(limit <= 0 ? MaxRows : limit, 1, MaxRows);
        var safeOffset = Math.Max(0, offset);
        var quoted = QuoteIdentifier(table);

        using var c = _connectionFactory.CreateConnection();

        var total = await c.ExecuteScalarAsync<long>($"SELECT COUNT(*) FROM {quoted}");
        var rows = (await c.QueryAsync(
                $"SELECT * FROM {quoted} LIMIT @limit OFFSET @offset",
                new { limit = cappedLimit, offset = safeOffset }))
            .Cast<IDictionary<string, object?>>()
            .ToList();

        var columns = rows.Count > 0
            ? rows[0].Keys.ToList()
            // Empty page → fall back to the schema column order.
            : (await GetSchemaAsync(table).ConfigureAwait(false)).Columns.Select(col => col.Name).ToList();

        return new SqliteRowsResult
        {
            Table = table,
            Columns = columns,
            Rows = rows.Select(r => new Dictionary<string, object?>(r)).ToList(),
            Total = total,
            Limit = cappedLimit,
            Offset = safeOffset,
        };
    }

    public async Task<SqliteQueryResult> RunQueryAsync(string sql)
    {
        var trimmed = (sql ?? string.Empty).Trim().TrimEnd(';').Trim();
        if (trimmed.Length == 0)
        {
            throw new OperationException(ErrorCodes.SQL_QUERY_FAILED, "reason", "Query is empty.");
        }

        // Single-statement only: reject anything containing an inner ';' (statement separator).
        if (trimmed.Contains(';'))
        {
            throw new OperationException(ErrorCodes.SQL_WRITE_REJECTED, "reason", "Only a single statement is allowed.");
        }

        var verb = trimmed.Split([' ', '\t', '\r', '\n', '('], 2, StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault()?.ToUpperInvariant() ?? string.Empty;
        if (!AllowedPrefixes.Contains(verb) || ForbiddenVerb.IsMatch(StripStringLiterals(trimmed)))
        {
            throw new OperationException(ErrorCodes.SQL_WRITE_REJECTED, "reason",
                "Only read-only SELECT / WITH / PRAGMA / EXPLAIN queries are allowed.");
        }

        try
        {
            using var c = _connectionFactory.CreateConnection();
            var raw = (await c.QueryAsync(trimmed)).Cast<IDictionary<string, object?>>().ToList();

            var truncated = raw.Count > MaxRows;
            var capped = truncated ? raw.Take(MaxRows).ToList() : raw;
            var columns = capped.Count > 0 ? capped[0].Keys.ToList() : new List<string>();

            return new SqliteQueryResult
            {
                Columns = columns,
                Rows = capped.Select(r => new Dictionary<string, object?>(r)).ToList(),
                RowCount = capped.Count,
                Truncated = truncated,
            };
        }
        catch (OperationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new OperationException(ErrorCodes.SQL_QUERY_FAILED, "reason", ex.Message);
        }
    }

    public async Task<MigrationStatus> GetMigrationStatusAsync()
    {
        var status = new MigrationStatus();

        // Applied: FluentMigrator's default VersionInfo table. Best-effort — may not exist on a brand-new DB.
        try
        {
            using var c = _connectionFactory.CreateConnection();
            var exists = await c.ExecuteScalarAsync<long>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='VersionInfo'");
            if (exists > 0)
            {
                var applied = (await c.QueryAsync(
                        "SELECT Version, AppliedOn, Description FROM VersionInfo ORDER BY Version"))
                    .Cast<IDictionary<string, object?>>()
                    .Select(r => new AppliedMigration
                    {
                        Version = Convert.ToInt64(r["Version"]),
                        Description = r.TryGetValue("Description", out var d) ? d as string : null,
                        AppliedAt = r.TryGetValue("AppliedOn", out var a) ? a?.ToString() : null,
                    });
                status.Applied.AddRange(applied);
            }
        }
        catch (Exception ex)
        {
            _logger.Warn($"Could not read applied migrations: {ex.Message}", "SqliteAdminService");
        }

        // Pending: reflect the [Migration] attribute off the unapplied migration types.
        try
        {
            var pendingTypes = await _migrationRunner.GetPendingMigrationsAsync().ConfigureAwait(false);
            foreach (var type in pendingTypes)
            {
                var attr = type.GetCustomAttributes(typeof(MigrationAttribute), false)
                    .OfType<MigrationAttribute>()
                    .FirstOrDefault();
                if (attr == null) continue; // skip the typeof(object) "unknown" sentinel
                status.Pending.Add(new PendingMigration { Version = attr.Version, Description = attr.Description });
            }
        }
        catch (Exception ex)
        {
            _logger.Warn($"Could not read pending migrations: {ex.Message}", "SqliteAdminService");
        }

        return status;
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private async Task EnsureKnownTableAsync(string table)
    {
        var tables = await ListTablesAsync().ConfigureAwait(false);
        if (!tables.Contains(table, StringComparer.Ordinal))
        {
            throw new OperationException(ErrorCodes.SQL_TABLE_NOT_FOUND, "table", table ?? string.Empty);
        }
    }

    /// <summary>Quote a SQLite identifier (double-quote, escaping embedded quotes). The name is already
    /// whitelisted against the live table list before this is called.</summary>
    private static string QuoteIdentifier(string name) => "\"" + name.Replace("\"", "\"\"") + "\"";

    /// <summary>Blank out single/double-quoted string literals so a forbidden keyword inside a literal
    /// (e.g. a column value "delete") doesn't trip the write-rejection guard.</summary>
    private static string StripStringLiterals(string sql) =>
        Regex.Replace(sql, @"'(?:[^']|'')*'|""(?:[^""]|"""")*""", " ");
}
