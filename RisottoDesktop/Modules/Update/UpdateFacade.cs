using RisottoDesktop.Modules.Core;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Models;
using RisottoDesktop.Modules.Update.Models;
using RisottoDesktop.Modules.Update.Services;

namespace RisottoDesktop.Modules.Update;

/// <summary>
/// IPC facade for the Update module. Thin: parse payload, delegate to the service.
/// IPC module: UPDATE
/// </summary>
public interface IUpdateFacade : IModuleFacade
{
    Task<UpdateInfo> CheckAsync();
}

public class UpdateFacade : BaseFacade, IUpdateFacade
{
    protected override string ModuleName => "UpdateFacade";

    private readonly IUpdateService _service;
    private readonly IPayloadHelper _payloadHelper;

    public UpdateFacade(IUpdateService service, IPayloadHelper payloadHelper, ILogHelper logger)
        : base(logger)
    {
        _service = service;
        _payloadHelper = payloadHelper;
    }

    protected override async Task<object?> RouteMessageAsync(IpcRequest request)
    {
        return request.Type switch
        {
            "CHECK" => await CheckAsync(),
            "DOWNLOAD" => await DownloadAsync(request),
            "GET_STATE" => _service.GetState(),
            _ => throw new InvalidOperationException($"Unknown message type: {request.Type}")
        };
    }

    public Task<UpdateInfo> CheckAsync() => _service.CheckForUpdateAsync();

    private Task<UpdateState> DownloadAsync(IpcRequest request)
    {
        var url = _payloadHelper.GetRequiredValue<string>(request.Payload, "downloadUrl");
        var version = _payloadHelper.GetRequiredValue<string>(request.Payload, "version");
        return _service.DownloadAndStageAsync(url, version);
    }
}
