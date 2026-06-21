using RisottoDesktop.Modules.Core;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Core.Models;
using RisottoDesktop.Modules.Jobs.Models;
using RisottoDesktop.Modules.Jobs.Services;

namespace RisottoDesktop.Modules.Jobs;

/// <summary>
/// IPC facade for the Jobs module — the frontend Process Manager talks to this.
/// Thin: parse payload, delegate to the service. No business logic, no event emission.
/// IPC module: JOBS
/// </summary>
public interface IJobFacade : IModuleFacade
{
    Task<List<Job>> GetJobsAsync();
}

public class JobFacade : BaseFacade, IJobFacade
{
    protected override string ModuleName => "JobFacade";

    private readonly IJobService _service;
    private readonly IPayloadHelper _payloadHelper;

    public JobFacade(IJobService service, IPayloadHelper payloadHelper, ILogHelper logger)
        : base(logger)
    {
        _service = service;
        _payloadHelper = payloadHelper;
    }

    protected override async Task<object?> RouteMessageAsync(IpcRequest request)
    {
        return request.Type switch
        {
            "GET_JOBS" => await GetJobsAsync(),
            "PAUSE" => await _service.PauseAsync(JobId(request)),
            "RESUME" => await _service.ResumeAsync(JobId(request)),
            "CANCEL" => await _service.CancelAsync(JobId(request)),
            "RETRY" => await _service.RetryAsync(JobId(request)),
            "DELETE" => await _service.DeleteAsync(JobId(request)),
            "CLEAR_COMPLETED" => new { cleared = await _service.ClearCompletedAsync() },
            "GET_MAX_ACTIVE" => new { maxActive = _service.GetMaxActive(), cap = _service.MaxActiveCap },
            "SET_MAX_ACTIVE" => new { maxActive = _service.SetMaxActive(_payloadHelper.GetRequiredValue<int>(request.Payload, "maxActive")) },
            _ => throw new InvalidOperationException($"Unknown message type: {request.Type}")
        };
    }

    public Task<List<Job>> GetJobsAsync() => _service.GetJobsAsync();

    private string JobId(IpcRequest request) => _payloadHelper.GetRequiredValue<string>(request.Payload, "jobId");
}
