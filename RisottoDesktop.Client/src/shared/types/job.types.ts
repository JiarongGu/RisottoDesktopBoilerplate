/**
 * Job domain types — mirror of the backend RisottoDesktop.Modules.Jobs.Models.Job.
 *
 * These back the Process Manager: every long-running operation (download, AI task, future
 * scan) is a durable Job, so there is one source of truth for background activity.
 */

// NOTE: status values are camelCase because the backend uses plain camelCase string constants
// (and IpcHandler serializes enums camelCase) — see .claude/rules/enum-serialization.md.
export type JobStatus =
  | 'queued'
  | 'running'
  | 'paused'
  | 'completed'
  | 'failed'
  | 'cancelled';

export interface Job {
  id: string;
  /** Handler discriminator (e.g. "download"). */
  type: string;
  /** Human-readable, already-localized label for the Process Manager. */
  title?: string;
  status: JobStatus;
  /** Units processed so far (paired with {@link total} for a determinate bar). */
  progress: number;
  /** Total units, or 0 for an indeterminate job. */
  total: number;
  /** JSON of type-specific input. */
  params?: string;
  /** JSON resume checkpoint persisted by the handler. */
  checkpoint?: string;
  error?: string;
  /** On-disk artifact the finished job produced (for an "open folder" action). */
  resultPath?: string;
  /** The container parent this job is a child of, or undefined for a top-level job. */
  parentJobId?: string;
  /** True for a container parent (rolls up its children; never dispatched). */
  isContainer: boolean;
  /** JSON { module, entityId, label } for navigating back to the job's source. */
  origin?: string;
  /** ISO-8601 UTC timestamp */
  createdAt: string;
  /** ISO-8601 UTC timestamp */
  updatedAt: string;
}

/** Payload of the JOB_PROGRESS event. */
export interface JobProgressEvent {
  jobId: string;
  progress: number;
  total: number;
  /** Short description of the current step, shown live on the job card. */
  stage?: string;
}

/** Result of GET_MAX_ACTIVE: the live concurrency limit and its hard ceiling. */
export interface MaxActiveInfo {
  maxActive: number;
  cap: number;
}

/** A finished terminal status no longer runs. */
export function isTerminalStatus(status: JobStatus): boolean {
  return status === 'completed' || status === 'failed' || status === 'cancelled';
}
