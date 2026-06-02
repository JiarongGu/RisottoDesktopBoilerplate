using System.Data;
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
    }

    public SqliteConnectionFactory(IWorkspaceContext workspace)
    {
        _workspace = workspace;
    }

    public IDbConnection CreateConnection()
    {
        var connection = new SqliteConnection($"Data Source={_workspace.DatabasePath}");
        connection.Open();
        return connection;
    }
}
