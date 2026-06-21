using RisottoDesktop.Modules.Core;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Models;
using RisottoDesktop.Modules.SqliteAdmin.Models;
using RisottoDesktop.Modules.SqliteAdmin.Services;

namespace RisottoDesktop.Modules.SqliteAdmin;

/// <summary>
/// IPC facade for the SQLite management UI. Thin: parse payload, delegate to the service.
/// IPC module: SQLITE_ADMIN
/// </summary>
public interface ISqliteAdminFacade : IModuleFacade
{
    Task<List<string>> ListTablesAsync();
}

public class SqliteAdminFacade : BaseFacade, ISqliteAdminFacade
{
    protected override string ModuleName => "SqliteAdminFacade";

    private readonly ISqliteAdminService _service;
    private readonly IPayloadHelper _payloadHelper;

    public SqliteAdminFacade(ISqliteAdminService service, IPayloadHelper payloadHelper, ILogHelper logger)
        : base(logger)
    {
        _service = service;
        _payloadHelper = payloadHelper;
    }

    protected override async Task<object?> RouteMessageAsync(IpcRequest request)
    {
        return request.Type switch
        {
            "LIST_TABLES" => await ListTablesAsync(),
            "GET_SCHEMA" => await _service.GetSchemaAsync(
                _payloadHelper.GetRequiredValue<string>(request.Payload, "table")),
            "GET_ROWS" => await GetRowsAsync(request),
            "RUN_QUERY" => await _service.RunQueryAsync(
                _payloadHelper.GetRequiredValue<string>(request.Payload, "sql")),
            "MIGRATION_STATUS" => await _service.GetMigrationStatusAsync(),
            _ => throw new InvalidOperationException($"Unknown message type: {request.Type}")
        };
    }

    public Task<List<string>> ListTablesAsync() => _service.ListTablesAsync();

    private Task<SqliteRowsResult> GetRowsAsync(IpcRequest request)
    {
        var table = _payloadHelper.GetRequiredValue<string>(request.Payload, "table");
        var limit = _payloadHelper.GetOptionalValue<int?>(request.Payload, "limit") ?? 100;
        var offset = _payloadHelper.GetOptionalValue<int?>(request.Payload, "offset") ?? 0;
        return _service.GetRowsAsync(table, limit, offset);
    }
}
