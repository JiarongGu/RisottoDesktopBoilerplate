using System.Collections.Concurrent;
using System.Threading.Channels;
using RisottoDesktop.Modules.Core.Constants;
using RisottoDesktop.Modules.Core.Event;
using RisottoDesktop.Modules.Core.Exceptions;
using RisottoDesktop.Modules.Core.Helpers;
using RisottoDesktop.Modules.Jobs.Models;

namespace RisottoDesktop.Modules.Jobs.Services;

/// <summary>
/// Durable, resumable job queue — the one path for every long-running task (downloads, AI work,
/// future scans). Jobs are persisted to SQLite, run on a bounded worker pool, and can be
/// paused/resumed/cancelled/retried. On startup <see cref="ResumeInterruptedAsync"/> re-queues jobs
/// that were running/queued when the app last closed, so work survives close/crash. The actual work
/// is delegated to the first registered <see cref="IJobHandler"/> that can handle the job type.
///
/// This is the boilerplate's "process system": every background operation becomes a Job, so the
/// frontend Process Manager / status bar has a single source of truth.
/// </summary>
public interface IJobService
{
    Task<Job> EnqueueAsync(EnqueueJobRequest request);
    Task<List<Job>> GetJobsAsync();
    Task<bool> PauseAsync(string jobId);
    Task<bool> ResumeAsync(string jobId);
    Task<bool> CancelAsync(string jobId);
    Task<bool> RetryAsync(string jobId);

    /// <summary>Remove a single FINISHED job (completed/failed/cancelled) from the list. Running/queued
    /// jobs must be cancelled first. True if removed.</summary>
    Task<bool> DeleteAsync(string jobId);

    Task<int> ClearCompletedAsync();

    /// <summary>Startup hook: re-queue jobs interrupted by the previous close/crash.</summary>
    Task ResumeInterruptedAsync();

    /// <summary>Jobs allowed to run concurrently (the live concurrency knob).</summary>
    int GetMaxActive();

    /// <summary>Set the concurrency limit (clamped to [1, <see cref="MaxActiveCap"/>]); applied live.
    /// Returns the applied value.</summary>
    int SetMaxActive(int maxActive);

    /// <summary>Hard ceiling for <see cref="SetMaxActive"/> (also the worker-pool size).</summary>
    int MaxActiveCap { get; }
}

public class JobService : IJobService, IDisposable
{
    /// <summary>Per-running-job control: cancellation + whether the cancel was a pause request.</summary>
    private sealed class JobControl
    {
        public CancellationTokenSource Cts { get; } = new();
        public volatile bool PauseRequested;
    }

    /// <summary>Job types that must NOT auto-resume when found RUNNING after a restart (no safe
    /// checkpoint — re-running could crash-loop). Empty by default in the boilerplate; a feature with
    /// unrecoverable work (e.g. a GPU render) adds its type here. QUEUED instances re-queue normally.</summary>
    private static readonly HashSet<string> NoAutoResumeWhenRunning =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly IReadOnlyList<IJobHandler> _handlers;
    private readonly IJobRepository _repository;
    private readonly IEventEmitter _eventEmitter;
    private readonly ILogHelper _logger;

    private readonly Channel<string> _queue = Channel.CreateUnbounded<string>();
    private readonly ConcurrentDictionary<string, JobControl> _running = new();
    private readonly List<Task> _workers = new();

    /// <summary>Hard ceiling on concurrent jobs (also the worker count). The live "max active" knob caps
    /// concurrency below this via a resizable gate.</summary>
    private const int MaxConcurrencyCap = 8;
    private static readonly int DefaultMaxActive = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);

    // Resizable concurrency gate: a worker acquires a permit before running a handler. SetMaxActive
    // resizes it live — increasing releases permits; decreasing swallows them (immediately if free, else
    // as running jobs release, via _toReduce), so lowering the limit doesn't kill in-flight work.
    private readonly object _gateLock = new();
    private readonly SemaphoreSlim _gate = new(DefaultMaxActive, MaxConcurrencyCap);
    private int _maxActive = DefaultMaxActive;
    private int _toReduce;
    private readonly CancellationTokenSource _shutdown = new();

    public JobService(
        IEnumerable<IJobHandler> handlers,
        IJobRepository repository,
        IEventEmitter eventEmitter,
        ILogHelper logger)
    {
        _handlers = handlers.ToList();
        _repository = repository;
        _eventEmitter = eventEmitter;
        _logger = logger;

        for (var i = 0; i < MaxConcurrencyCap; i++)
            _workers.Add(Task.Run(WorkerLoopAsync));
    }

    public async Task<Job> EnqueueAsync(EnqueueJobRequest request)
    {
        var now = DateTime.UtcNow.ToString("o");
        var job = new Job
        {
            Id = Guid.NewGuid().ToString(),
            Type = request.Type,
            Title = request.Title,
            Status = JobStatuses.Queued,
            Progress = 0,
            Total = request.Total,
            Params = request.Params,
            ParentJobId = request.ParentJobId,
            IsContainer = request.IsContainer,
            Origin = request.Origin,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _repository.AddAsync(job).ConfigureAwait(false);
        await EmitUpdatedAsync(job).ConfigureAwait(false);
        // A CONTAINER parent is never dispatched (it has no handler) — its lifecycle rolls up from its
        // children. Everything else goes on the worker queue. A new child rolls up its parent immediately.
        if (job.IsContainer)
            return job;
        await _queue.Writer.WriteAsync(job.Id).ConfigureAwait(false);
        if (job.ParentJobId != null) await RollUpParentAsync(job.ParentJobId).ConfigureAwait(false);
        return job;
    }

    public Task<List<Job>> GetJobsAsync() => _repository.GetAllAsync();

    public async Task<bool> PauseAsync(string jobId)
    {
        var job = await RequireAsync(jobId).ConfigureAwait(false);
        if (job.IsContainer)
        {
            var children = await _repository.GetByParentAsync(jobId).ConfigureAwait(false);
            foreach (var child in children.Where(c => !JobStatuses.IsTerminal(c.Status)))
                await PauseAsync(child.Id).ConfigureAwait(false);
            await RollUpParentAsync(jobId).ConfigureAwait(false);
            return true;
        }
        if (_running.TryGetValue(jobId, out var control))
        {
            control.PauseRequested = true;
            control.Cts.Cancel(); // worker marks Paused, keeping the handler's checkpoint
            return true;
        }
        if (job.Status == JobStatuses.Queued)
        {
            await TransitionAsync(job, JobStatuses.Paused).ConfigureAwait(false);
            return true;
        }
        return false;
    }

    public async Task<bool> ResumeAsync(string jobId)
    {
        var job = await RequireAsync(jobId).ConfigureAwait(false);
        if (job.IsContainer)
        {
            var children = await _repository.GetByParentAsync(jobId).ConfigureAwait(false);
            foreach (var child in children.Where(c => c.Status == JobStatuses.Paused))
                await ResumeAsync(child.Id).ConfigureAwait(false);
            await RollUpParentAsync(jobId).ConfigureAwait(false);
            return true;
        }
        if (job.Status != JobStatuses.Paused) return false;
        await TransitionAsync(job, JobStatuses.Queued).ConfigureAwait(false);
        await _queue.Writer.WriteAsync(jobId).ConfigureAwait(false);
        return true;
    }

    public async Task<bool> CancelAsync(string jobId)
    {
        var job = await RequireAsync(jobId).ConfigureAwait(false);
        if (job.IsContainer)
        {
            var children = await _repository.GetByParentAsync(jobId).ConfigureAwait(false);
            foreach (var child in children.Where(c => !JobStatuses.IsTerminal(c.Status)))
                await CancelAsync(child.Id).ConfigureAwait(false);
            await RollUpParentAsync(jobId).ConfigureAwait(false);
            if (!JobStatuses.IsTerminal((await RequireAsync(jobId).ConfigureAwait(false)).Status))
                await TransitionAsync(job, JobStatuses.Cancelled).ConfigureAwait(false);
            return true;
        }
        if (_running.TryGetValue(jobId, out var control))
        {
            control.PauseRequested = false;
            control.Cts.Cancel();
            return true;
        }
        if (job.Status is JobStatuses.Queued or JobStatuses.Paused)
        {
            await TransitionAsync(job, JobStatuses.Cancelled).ConfigureAwait(false);
            return true;
        }
        return false;
    }

    public async Task<bool> RetryAsync(string jobId)
    {
        var job = await RequireAsync(jobId).ConfigureAwait(false);
        if (job.IsContainer)
        {
            var children = await _repository.GetByParentAsync(jobId).ConfigureAwait(false);
            var any = false;
            foreach (var child in children.Where(c => c.Status is JobStatuses.Failed or JobStatuses.Cancelled))
                any |= await RetryAsync(child.Id).ConfigureAwait(false);
            if (any) await RollUpParentAsync(jobId).ConfigureAwait(false);
            return any;
        }
        if (job.Status is not (JobStatuses.Failed or JobStatuses.Cancelled)) return false;
        job.Error = null; // keep the checkpoint so the retry resumes where it left off
        await TransitionAsync(job, JobStatuses.Queued).ConfigureAwait(false);
        await _queue.Writer.WriteAsync(jobId).ConfigureAwait(false);
        return true;
    }

    public async Task<bool> DeleteAsync(string jobId)
    {
        var job = await RequireAsync(jobId).ConfigureAwait(false);
        if (!JobStatuses.IsTerminal(job.Status)) return false; // cancel a running/queued job first
        if (job.IsContainer)
        {
            foreach (var child in await _repository.GetByParentAsync(jobId).ConfigureAwait(false))
                await _repository.DeleteAsync(child.Id).ConfigureAwait(false);
        }
        var removed = await _repository.DeleteAsync(jobId).ConfigureAwait(false);
        if (removed) await EmitJobsChangedAsync().ConfigureAwait(false);
        return removed;
    }

    public async Task<int> ClearCompletedAsync()
    {
        var n = await _repository.DeleteByStatusesAsync(
            JobStatuses.Completed, JobStatuses.Failed, JobStatuses.Cancelled).ConfigureAwait(false);
        await EmitJobsChangedAsync().ConfigureAwait(false);
        return n;
    }

    public int MaxActiveCap => MaxConcurrencyCap;

    public int GetMaxActive() { lock (_gateLock) { return _maxActive; } }

    public int SetMaxActive(int maxActive)
    {
        lock (_gateLock)
        {
            var n = Math.Clamp(maxActive, 1, MaxConcurrencyCap);
            var delta = n - _maxActive;
            _maxActive = n;
            if (delta > 0)
            {
                var cancelReduce = Math.Min(_toReduce, delta);
                _toReduce -= cancelReduce;
                var release = delta - cancelReduce;
                if (release > 0) _gate.Release(release);
            }
            else if (delta < 0)
            {
                _toReduce += -delta;
                while (_toReduce > 0 && _gate.Wait(0)) _toReduce--; // swallow currently-free permits now
            }
            return _maxActive;
        }
    }

    /// <summary>Return a permit when a job finishes — unless a reduction is pending (then swallow it).</summary>
    private void ReleaseSlot()
    {
        lock (_gateLock)
        {
            if (_toReduce > 0) _toReduce--;
            else _gate.Release();
        }
    }

    public async Task ResumeInterruptedAsync()
    {
        // Jobs that were mid-flight or waiting when the app last closed. Paused jobs are left for the
        // user to resume manually.
        var interrupted = await _repository
            .GetByStatusesAsync(JobStatuses.Running, JobStatuses.Queued).ConfigureAwait(false);
        foreach (var job in interrupted.Where(j => !j.IsContainer))
        {
            // Crash-loop guard: a no-safe-checkpoint job that was RUNNING when the app died is marked
            // Failed instead of re-run (the user re-triggers). QUEUED ones never started, so re-queue safely.
            if (job.Status == JobStatuses.Running && NoAutoResumeWhenRunning.Contains(job.Type))
            {
                job.Error = "JOB_INTERRUPTED";
                await TransitionAsync(job, JobStatuses.Failed).ConfigureAwait(false);
                continue;
            }
            if (job.Status != JobStatuses.Queued)
                await TransitionAsync(job, JobStatuses.Queued).ConfigureAwait(false);
            await _queue.Writer.WriteAsync(job.Id).ConfigureAwait(false);
        }
        foreach (var container in interrupted.Where(j => j.IsContainer))
            await RollUpParentAsync(container.Id).ConfigureAwait(false);
        var dispatched = interrupted.Count(j => !j.IsContainer);
        if (dispatched > 0)
            _logger.Info($"Resumed {dispatched} interrupted job(s)", "JobService");
    }

    private async Task WorkerLoopAsync()
    {
        await foreach (var jobId in _queue.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            try
            {
                var job = await _repository.GetByIdAsync(jobId).ConfigureAwait(false);
                if (job == null || job.Status != JobStatuses.Queued) continue; // paused/cancelled/gone

                var handler = _handlers.FirstOrDefault(h => h.CanHandle(job.Type));
                if (handler == null)
                {
                    job.Error = ErrorCodes.JOB_NO_HANDLER;
                    await TransitionAsync(job, JobStatuses.Failed).ConfigureAwait(false);
                    continue;
                }

                await _gate.WaitAsync(_shutdown.Token).ConfigureAwait(false); // honor the max-active limit
                var control = new JobControl();
                _running[jobId] = control;
                await TransitionAsync(job, JobStatuses.Running).ConfigureAwait(false);

                var context = new JobContext(this, job);
                try
                {
                    await handler.RunAsync(context, control.Cts.Token).ConfigureAwait(false);
                    if (job.Total > 0) job.Progress = job.Total;
                    await TransitionAsync(job, JobStatuses.Completed).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // Pause keeps the checkpoint for a later resume; cancel is terminal.
                    await TransitionAsync(job, control.PauseRequested ? JobStatuses.Paused : JobStatuses.Cancelled)
                        .ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.Error($"Job {jobId} ({job.Type}) failed: {ex.Message}", "JobService", ex);
                    job.Error = ex.Message;
                    await TransitionAsync(job, JobStatuses.Failed).ConfigureAwait(false);
                }
                finally
                {
                    _running.TryRemove(jobId, out _);
                    control.Cts.Dispose();
                    ReleaseSlot();
                }
            }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
            {
                break; // app shutting down
            }
            catch (Exception ex)
            {
                _logger.Error($"Worker error for job {jobId}: {ex.Message}", "JobService", ex);
            }
        }
    }

    private async Task<Job> RequireAsync(string jobId)
    {
        var job = await _repository.GetByIdAsync(jobId).ConfigureAwait(false);
        if (job == null) throw new OperationException(ErrorCodes.JOB_NOT_FOUND, "jobId", jobId);
        return job;
    }

    private async Task TransitionAsync(Job job, string status)
    {
        job.Status = status;
        job.UpdatedAt = DateTime.UtcNow.ToString("o");
        await _repository.UpdateAsync(job).ConfigureAwait(false);
        await EmitUpdatedAsync(job).ConfigureAwait(false);
        if (job.ParentJobId != null)
            await RollUpParentAsync(job.ParentJobId).ConfigureAwait(false);
    }

    // Serializes concurrent roll-ups (multiple children can settle at once) so a parent isn't double-
    // completed or resurrected after cancel.
    private readonly SemaphoreSlim _rollupGate = new(1, 1);

    /// <summary>Recompute a container parent's progress + status from its children.</summary>
    private async Task RollUpParentAsync(string parentId)
    {
        await _rollupGate.WaitAsync().ConfigureAwait(false);
        try
        {
            var parent = await _repository.GetByIdAsync(parentId).ConfigureAwait(false);
            if (parent is not { IsContainer: true }) return;
            if (parent.Status == JobStatuses.Cancelled) return; // don't revive a user-cancelled batch

            var children = await _repository.GetByParentAsync(parentId).ConfigureAwait(false);
            var total = children.Count;
            var settled = children.Count(c => JobStatuses.IsTerminal(c.Status));
            var failed = children.Count(c => c.Status == JobStatuses.Failed);
            var cancelled = children.Count(c => c.Status == JobStatuses.Cancelled);
            var paused = children.Count(c => c.Status == JobStatuses.Paused);
            var running = children.Count(c => c.Status == JobStatuses.Running);

            string status;
            if (total > 0 && settled == total)
                status = failed > 0 ? JobStatuses.Failed
                    : cancelled == total ? JobStatuses.Cancelled
                    : JobStatuses.Completed;
            else if (running > 0) status = JobStatuses.Running;
            else if (paused > 0 && paused + settled == total) status = JobStatuses.Paused;
            else status = JobStatuses.Queued;

            var error = failed > 0 ? $"{failed} of {total} item(s) failed" : null;
            if (parent.Progress == settled && parent.Total == total
                && parent.Status == status && parent.Error == error)
                return; // nothing changed — skip the write/emit

            parent.Progress = settled;
            parent.Total = total;
            parent.Error = error;
            await TransitionAsync(parent, status).ConfigureAwait(false);
        }
        finally
        {
            _rollupGate.Release();
        }
    }

    private Task EmitUpdatedAsync(Job job) =>
        _eventEmitter.EmitAsync(ModuleNames.JOBS, JobEvents.JOB_UPDATED, job);

    private async Task EmitJobsChangedAsync()
    {
        var jobs = await _repository.GetAllAsync().ConfigureAwait(false);
        await _eventEmitter.EmitAsync(ModuleNames.JOBS, JobEvents.JOBS_CHANGED, jobs).ConfigureAwait(false);
    }

    public void Dispose()
    {
        _shutdown.Cancel();
        _queue.Writer.TryComplete();
        foreach (var control in _running.Values)
        {
            try { control.Cts.Cancel(); } catch { /* best-effort on shutdown */ }
        }
    }

    /// <summary>
    /// Per-run context: persists progress + checkpoint to the job row and emits progress events.
    /// Progress ticks emit an event (cheap) and flush to SQLite (throttled) so a crashed job shows
    /// accurate progress on resume.
    /// </summary>
    private sealed class JobContext : IJobContext
    {
        private readonly JobService _service;
        private readonly string? _checkpointAtStart;
        private DateTime _lastPersist = DateTime.MinValue;
        private static readonly TimeSpan PersistEvery = TimeSpan.FromSeconds(3);

        public JobContext(JobService service, Job job)
        {
            _service = service;
            Job = job;
            _checkpointAtStart = job.Checkpoint;
        }

        public Job Job { get; }
        public string? Checkpoint => _checkpointAtStart;

        public async Task ReportProgressAsync(int processed, int total, string? stage = null)
        {
            Job.Progress = processed;
            Job.Total = total;
            await _service._eventEmitter.EmitAsync(ModuleNames.JOBS, JobEvents.JOB_PROGRESS,
                new { jobId = Job.Id, progress = processed, total, stage }).ConfigureAwait(false);
            var now = DateTime.UtcNow;
            if (now - _lastPersist >= PersistEvery)
            {
                _lastPersist = now;
                Job.UpdatedAt = now.ToString("o");
                try { await _service._repository.UpdateAsync(Job).ConfigureAwait(false); } catch { /* best-effort */ }
            }
        }

        public async Task SaveCheckpointAsync(string checkpointJson)
        {
            Job.Checkpoint = checkpointJson;
            Job.UpdatedAt = DateTime.UtcNow.ToString("o");
            await _service._repository.UpdateAsync(Job).ConfigureAwait(false);
        }

        public async Task SetResultPathAsync(string resultPath)
        {
            Job.ResultPath = resultPath;
            Job.UpdatedAt = DateTime.UtcNow.ToString("o");
            await _service._repository.UpdateAsync(Job).ConfigureAwait(false);
        }
    }
}
