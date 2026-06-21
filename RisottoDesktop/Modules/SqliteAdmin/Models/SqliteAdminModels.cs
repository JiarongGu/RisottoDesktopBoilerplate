namespace RisottoDesktop.Modules.SqliteAdmin.Models;

/// <summary>
/// Result shapes for the SqliteAdmin DB inspector (IPC module SQLITE_ADMIN).
/// These are read-only views over the existing workspace SQLite database — no new
/// schema, no migration. Property names serialize to camelCase over IPC.
/// </summary>

/// <summary>A column definition from PRAGMA table_info.</summary>
public class SqliteColumnInfo
{
    /// <summary>Column ordinal (cid).</summary>
    public int Cid { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Declared type (e.g. TEXT, INTEGER).</summary>
    public string Type { get; set; } = string.Empty;
    /// <summary>True if the column has a NOT NULL constraint.</summary>
    public bool NotNull { get; set; }
    /// <summary>Default value expression, or null when none.</summary>
    public string? DefaultValue { get; set; }
    /// <summary>Primary-key position (0 = not part of the PK).</summary>
    public int PrimaryKey { get; set; }
}

/// <summary>An index definition from PRAGMA index_list.</summary>
public class SqliteIndexInfo
{
    public string Name { get; set; } = string.Empty;
    /// <summary>True if the index enforces uniqueness.</summary>
    public bool Unique { get; set; }
    /// <summary>How the index was created: "c" (CREATE INDEX), "u" (UNIQUE), "pk" (primary key).</summary>
    public string Origin { get; set; } = string.Empty;
    /// <summary>True if this is a partial index.</summary>
    public bool Partial { get; set; }
}

/// <summary>Full schema for a single table: its columns and indexes.</summary>
public class SqliteTableSchema
{
    public string Table { get; set; } = string.Empty;
    public List<SqliteColumnInfo> Columns { get; set; } = new();
    public List<SqliteIndexInfo> Indexes { get; set; } = new();
}

/// <summary>
/// A paged result set: rows as ordered column/value dictionaries plus the total row count.
/// </summary>
public class SqliteRowsResult
{
    public string Table { get; set; } = string.Empty;
    /// <summary>Column names in select order.</summary>
    public List<string> Columns { get; set; } = new();
    /// <summary>Each row as a column -> value map (values may be null).</summary>
    public List<Dictionary<string, object?>> Rows { get; set; } = new();
    /// <summary>Total rows in the table (ignores limit/offset).</summary>
    public long Total { get; set; }
    public int Limit { get; set; }
    public int Offset { get; set; }
}

/// <summary>Result of an ad-hoc read-only query: column headers plus capped rows.</summary>
public class SqliteQueryResult
{
    public List<string> Columns { get; set; } = new();
    public List<Dictionary<string, object?>> Rows { get; set; } = new();
    /// <summary>Number of rows returned (after the safety cap).</summary>
    public int RowCount { get; set; }
    /// <summary>True if the result was truncated to the cap.</summary>
    public bool Truncated { get; set; }
}

/// <summary>One migration entry that has been applied to the database.</summary>
public class AppliedMigration
{
    public long Version { get; set; }
    public string? Description { get; set; }
    /// <summary>ISO-8601 timestamp the migration was applied, or null when unknown.</summary>
    public string? AppliedAt { get; set; }
}

/// <summary>One discovered migration that has not yet been applied.</summary>
public class PendingMigration
{
    public long Version { get; set; }
    public string? Description { get; set; }
}

/// <summary>Migration status: which versions are applied versus still pending.</summary>
public class MigrationStatus
{
    public List<AppliedMigration> Applied { get; set; } = new();
    public List<PendingMigration> Pending { get; set; } = new();
}
