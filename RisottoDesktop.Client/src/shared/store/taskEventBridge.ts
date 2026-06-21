/**
 * Global bridge: backend job events → jobStore (Process Manager) + taskStore (status bar).
 *
 * Call `initTaskEventBridge()` once at app startup (App.tsx does this). It keeps long-running
 * background work visible in the status bar even when the screen that started it is closed, and
 * keeps the Process Manager's job list current.
 *
 * The boilerplate's process system models every long operation as a durable Job, so this one
 * bridge covers downloads, AI tasks, and any future job type — feature modules don't wire their
 * own progress plumbing.
 */
import { eventBus, Module, JobEventType } from '../services/eventBus';
import { useTaskStore } from './taskStore';
import { useJobStore } from '../../modules/jobs/store/jobStore';
import { isTerminalStatus, Job } from '../types/job.types';

const taskId = (jobId: string) => `job-${jobId}`;

/** Mirror a job's state into the status-bar task list (active jobs only). */
function syncStatusBarTask(job: Job): void {
  // Container parents roll up children; the children already surface individually, so skip them.
  if (job.isContainer) return;

  const store = useTaskStore.getState();
  const id = taskId(job.id);

  if (isTerminalStatus(job.status)) {
    store.removeTask(id);
    return;
  }

  const progress = job.total > 0 ? Math.round((job.progress / job.total) * 100) : undefined;
  // Job titles are pre-localized by the enqueuer; fall back to the type discriminator.
  const label = job.title ?? job.type;

  if (store.tasks.some((t) => t.id === id)) {
    store.updateTask(id, { label, progress });
  } else {
    store.addTask({ id, label, progress });
  }
}

export function initTaskEventBridge(): () => void {
  const unsubscribers: Array<() => void> = [];

  // A job was added or changed status.
  unsubscribers.push(
    eventBus.subscribe(Module.JOBS, JobEventType.JOB_UPDATED, (e) => {
      const job = e.payload as Job;
      useJobStore.getState().upsertJob(job);
      syncStatusBarTask(job);
    }),
  );

  // Progress tick for a running job.
  unsubscribers.push(
    eventBus.subscribe(Module.JOBS, JobEventType.JOB_PROGRESS, (e) => {
      if (!e.payload) return;
      const { jobId, progress, total } = e.payload;
      useJobStore.getState().applyProgress(jobId, progress, total);
      const store = useTaskStore.getState();
      const id = taskId(jobId);
      if (store.tasks.some((t) => t.id === id)) {
        const pct = total > 0 ? Math.round((progress / total) * 100) : undefined;
        store.updateTask(id, { progress: pct });
      }
    }),
  );

  // The job list changed in bulk (e.g. clear-completed).
  unsubscribers.push(
    eventBus.subscribe(Module.JOBS, JobEventType.JOBS_CHANGED, (e) => {
      const jobs = e.payload as Job[];
      useJobStore.getState().setJobs(jobs);
      // Reconcile the status bar: drop tasks whose jobs are gone or finished, sync the rest.
      const store = useTaskStore.getState();
      const liveIds = new Set(jobs.filter((j) => !isTerminalStatus(j.status) && !j.isContainer).map((j) => taskId(j.id)));
      for (const task of store.tasks) {
        if (task.id.startsWith('job-') && !liveIds.has(task.id)) {
          store.removeTask(task.id);
        }
      }
      jobs.forEach(syncStatusBarTask);
    }),
  );

  return () => unsubscribers.forEach((u) => u());
}
