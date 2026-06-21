namespace RisottoDesktop.Modules.Jobs.Models;

/// <summary>
/// Job lifecycle states. Plain string constants (camelCase) so the wire value the frontend's
/// string union sees is exact — see .claude/rules/enum-serialization.md.
/// </summary>
public static class JobStatuses
{
    public const string Queued = "queued";
    public const string Running = "running";
    public const string Paused = "paused";
    public const string Completed = "completed";
    public const string Failed = "failed";
    public const string Cancelled = "cancelled";

    /// <summary>States from which a job will never run again (terminal).</summary>
    public static bool IsTerminal(string status) =>
        status is Completed or Failed or Cancelled;
}

/// <summary>
/// A persisted, resumable unit of long-running work. The generic substrate the boilerplate uses
/// for downloads, AI tasks, and any future scan/analyze work. The concrete work is done by the
/// <see cref="Services.IJobHandler"/> registered for <see cref="Type"/>.
/// </summary>
public class Job
{
    public string Id { get; set; } = string.Empty;

    /// <summary>Handler discriminator (e.g. "download"). camelCase to match the frontend union.</summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>Human-readable label for the Jobs panel (already localized by the enqueuer).</summary>
    public string? Title { get; set; }

    /// <summary>One of <see cref="JobStatuses"/>.</summary>
    public string Status { get; set; } = JobStatuses.Queued;

    /// <summary>Units processed so far (paired with <see cref="Total"/> for a determinate bar).</summary>
    public int Progress { get; set; }

    /// <summary>Total units, or 0 for an indeterminate job.</summary>
    public int Total { get; set; }

    /// <summary>JSON of type-specific input (e.g. download url + file name).</summary>
    public string? Params { get; set; }

    /// <summary>JSON checkpoint persisted by the handler so an interrupted job resumes mid-way.</summary>
    public string? Checkpoint { get; set; }

    public string? Error { get; set; }

    /// <summary>On-disk artifact the finished job produced (downloaded file / folder), for an
    /// "open folder" action. Null until a handler sets it.</summary>
    public string? ResultPath { get; set; }

    /// <summary>The CONTAINER parent this job is a child of, or null for a top-level job. A parent
    /// fans out into per-item children; its status/progress roll up from its children.</summary>
    public string? ParentJobId { get; set; }

    /// <summary>True for a container parent: never dispatched to a worker (it has no handler) — its
    /// lifecycle is driven purely by rolling up its children.</summary>
    public bool IsContainer { get; set; }

    /// <summary>JSON { module, entityId, label } describing where this job came from, so the UI can
    /// navigate back to the source. Null when the job has no navigable origin.</summary>
    public string? Origin { get; set; }

    public string CreatedAt { get; set; } = string.Empty;
    public string UpdatedAt { get; set; } = string.Empty;
}

/// <summary>Request to enqueue a new job.</summary>
public class EnqueueJobRequest
{
    public string Type { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Params { get; set; }
    public int Total { get; set; }

    /// <summary>Set to enqueue this job as a CHILD of a container parent.</summary>
    public string? ParentJobId { get; set; }

    /// <summary>Set to enqueue a CONTAINER parent (not dispatched; rolls up its children).</summary>
    public bool IsContainer { get; set; }

    /// <summary>JSON { module, entityId, label } for navigating back to the job's source.</summary>
    public string? Origin { get; set; }
}
