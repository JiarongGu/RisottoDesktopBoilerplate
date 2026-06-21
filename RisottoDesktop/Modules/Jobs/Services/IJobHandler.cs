using RisottoDesktop.Modules.Jobs.Models;

namespace RisottoDesktop.Modules.Jobs.Services;

/// <summary>
/// Runtime context handed to an <see cref="IJobHandler"/> while it runs one job. The handler
/// reports progress and persists a checkpoint through this so the work is resumable after
/// pause/close/crash.
/// </summary>
public interface IJobContext
{
    /// <summary>The job being run (read <see cref="Job.Params"/> and <see cref="Job.Checkpoint"/>).</summary>
    Job Job { get; }

    /// <summary>The resume checkpoint JSON from a previous run, or null on first run.</summary>
    string? Checkpoint { get; }

    /// <summary>Report determinate progress; persisted (throttled) + emitted as JOB_PROGRESS.
    /// Optional <paramref name="stage"/> is a short human-readable description of the current step,
    /// shown live on the job card (carried on the event, not persisted).</summary>
    Task ReportProgressAsync(int processed, int total, string? stage = null);

    /// <summary>Persist a JSON checkpoint so an interrupted job resumes mid-way. Call after each
    /// safely-restartable unit of work.</summary>
    Task SaveCheckpointAsync(string checkpointJson);

    /// <summary>Record the on-disk artifact this job produced so the UI can offer an "open folder"
    /// action. Persisted to the job row.</summary>
    Task SetResultPathAsync(string resultPath);
}

/// <summary>
/// Pluggable worker for one job <see cref="Job.Type"/>. Register implementations in DI;
/// <see cref="JobService"/> dispatches each job to the first handler whose <see cref="CanHandle"/>
/// matches. Handlers MUST honor the <see cref="CancellationToken"/> (cancellation backs both cancel
/// AND pause) and should checkpoint frequently so a paused/crashed job resumes with minimal lost work.
/// </summary>
public interface IJobHandler
{
    bool CanHandle(string type);

    /// <summary>
    /// Do the work. Throw <see cref="OperationCanceledException"/> promptly on cancellation (the
    /// service decides paused-vs-cancelled). Any other exception fails the job with its message.
    /// </summary>
    Task RunAsync(IJobContext context, CancellationToken cancellationToken);
}
