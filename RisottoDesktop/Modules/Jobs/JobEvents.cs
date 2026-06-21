namespace RisottoDesktop.Modules.Jobs;

/// <summary>Event types emitted by the Jobs module on the EventBus (bridged to the frontend).</summary>
public static class JobEvents
{
    /// <summary>A job was added or its status changed; payload is the full <c>Job</c>.</summary>
    public const string JOB_UPDATED = "JOB_UPDATED";

    /// <summary>Progress tick for a running job; payload is <c>{ jobId, progress, total, stage }</c>.</summary>
    public const string JOB_PROGRESS = "JOB_PROGRESS";

    /// <summary>The job list changed in bulk (e.g. clear-completed); payload is the full list.</summary>
    public const string JOBS_CHANGED = "JOBS_CHANGED";
}
