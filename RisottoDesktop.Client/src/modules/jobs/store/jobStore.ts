/**
 * Job store (Process Manager) — Zustand + immer.
 *
 * Holds the live list of durable jobs. Backend job events drive it through the global
 * taskEventBridge; components subscribe with selectors. This is the single source of truth the
 * Process Manager panel and the status bar read from.
 */
import { create } from 'zustand';
import { immer } from 'zustand/middleware/immer';
import { Job } from '../../../shared/types/job.types';

export interface JobState {
  jobs: Job[];
  loading: boolean;

  setJobs: (jobs: Job[]) => void;
  upsertJob: (job: Job) => void;
  removeJob: (id: string) => void;
  /** Apply a JOB_PROGRESS tick without replacing the whole job object. */
  applyProgress: (jobId: string, progress: number, total: number) => void;
  setLoading: (loading: boolean) => void;
}

export const useJobStore = create<JobState>()(
  immer((set) => ({
    jobs: [],
    loading: false,

    setJobs: (jobs) =>
      set((state) => {
        state.jobs = jobs;
      }),

    upsertJob: (job) =>
      set((state) => {
        const index = state.jobs.findIndex((j) => j.id === job.id);
        if (index >= 0) {
          state.jobs[index] = job;
        } else {
          state.jobs.unshift(job);
        }
      }),

    removeJob: (id) =>
      set((state) => {
        state.jobs = state.jobs.filter((j) => j.id !== id);
      }),

    applyProgress: (jobId, progress, total) =>
      set((state) => {
        const job = state.jobs.find((j) => j.id === jobId);
        if (job) {
          job.progress = progress;
          job.total = total;
        }
      }),

    setLoading: (loading) =>
      set((state) => {
        state.loading = loading;
      }),
  })),
);
