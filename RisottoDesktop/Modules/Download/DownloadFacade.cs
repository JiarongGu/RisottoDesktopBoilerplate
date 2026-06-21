using RisottoDesktop.Modules.Core;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Models;
using RisottoDesktop.Modules.Core.Utilities;
using RisottoDesktop.Modules.Download.Models;
using RisottoDesktop.Modules.Download.Services;
using RisottoDesktop.Modules.Jobs.Models;
using RisottoDesktop.Modules.Jobs.Services;

namespace RisottoDesktop.Modules.Download;

/// <summary>
/// IPC facade for the Download module. Thin: parse payload, delegate. Downloads are enqueued as
/// durable Jobs so they show up in the Process Manager and survive restart.
/// IPC module: DOWNLOAD
/// </summary>
public interface IDownloadFacade : IModuleFacade
{
    Task<Job> StartAsync(DownloadJobParams request);
}

public class DownloadFacade : BaseFacade, IDownloadFacade
{
    protected override string ModuleName => "DownloadFacade";

    private readonly IDownloadService _downloadService;
    private readonly IJobService _jobService;
    private readonly IPayloadHelper _payloadHelper;

    public DownloadFacade(
        IDownloadService downloadService,
        IJobService jobService,
        IPayloadHelper payloadHelper,
        ILogHelper logger) : base(logger)
    {
        _downloadService = downloadService;
        _jobService = jobService;
        _payloadHelper = payloadHelper;
    }

    protected override async Task<object?> RouteMessageAsync(IpcRequest request)
    {
        return request.Type switch
        {
            "START" => await StartAsync(request),
            "LIST_MANAGED" => _downloadService.ListManaged(),
            "CLEANUP_MANAGED" => _downloadService.CleanupManaged(),
            _ => throw new InvalidOperationException($"Unknown message type: {request.Type}")
        };
    }

    public Task<Job> StartAsync(DownloadJobParams request)
    {
        return _jobService.EnqueueAsync(new EnqueueJobRequest
        {
            Type = DownloadJobHandler.JobType,
            Title = request.FileName,
            Params = JsonHelper.Serialize(request),
            Total = 0, // set live from Content-Length once streaming starts
        });
    }

    private Task<Job> StartAsync(IpcRequest request)
    {
        var url = _payloadHelper.GetRequiredValue<string>(request.Payload, "url");
        var fileName = _payloadHelper.GetRequiredValue<string>(request.Payload, "fileName");
        var expectedSha256 = _payloadHelper.GetOptionalValue<string>(request.Payload, "expectedSha256");
        return StartAsync(new DownloadJobParams { Url = url, FileName = fileName, ExpectedSha256 = expectedSha256 });
    }
}
