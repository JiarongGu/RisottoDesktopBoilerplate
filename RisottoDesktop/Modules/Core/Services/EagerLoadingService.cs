using RisottoDesktop.Modules.Core.Helpers;

namespace RisottoDesktop.Modules.Core.Services;

/// <summary>
/// Performs eager-loading work during the splash screen to improve perceived startup
/// performance (pre-warming caches, opening connections, etc.).
///
/// The boilerplate ships an empty hook. When you add a feature with an expensive first
/// load, warm it here — e.g. dispatch a GET_ALL to fill a cache:
///   await _messageDispatcher.SendAsync("MY_MODULE", "GET_ALL", null, null);
/// </summary>
public interface IEagerLoadingService
{
    Task EagerLoadAsync(IProgress<EagerLoadingProgress>? progress = null);
}

/// <summary>Progress information for eager loading operations.</summary>
public class EagerLoadingProgress
{
    public string Operation { get; set; } = string.Empty;
    public int Percent { get; set; }
    public bool IsComplete { get; set; }
}

public class EagerLoadingService : IEagerLoadingService
{
    private readonly ILogHelper _logger;
    private readonly IMessageDispatcher _messageDispatcher;

    public EagerLoadingService(ILogHelper logger, IMessageDispatcher messageDispatcher)
    {
        _logger = logger;
        _messageDispatcher = messageDispatcher;
    }

    public Task EagerLoadAsync(IProgress<EagerLoadingProgress>? progress = null)
    {
        _logger.Verbose("Eager loading: nothing to warm (boilerplate)", "EagerLoading");
        progress?.Report(new EagerLoadingProgress { Operation = "Ready", Percent = 100, IsComplete = true });
        return Task.CompletedTask;
    }
}
