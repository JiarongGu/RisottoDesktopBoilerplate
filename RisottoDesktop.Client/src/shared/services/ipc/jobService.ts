import { BaseModuleService } from '../baseModuleService';
import { Job, MaxActiveInfo } from '../../types/job.types';
import { JobIpcRequests } from '../../types/ipc/jobIpcRequests';

/**
 * Type-safe IPC client for the JOBS backend module — the Process Manager talks to this.
 * Controls the durable job queue: list, pause/resume/cancel/retry/delete, clear finished,
 * and tune concurrency.
 */
export class JobService extends BaseModuleService {
  constructor() {
    super('JOBS');
  }

  async getJobs(): Promise<Job[]> {
    return this.sendTypedArray<JobIpcRequests, Job>('GET_JOBS', undefined, {});
  }

  async pause(jobId: string): Promise<boolean> {
    return this.sendTypedBoolean<JobIpcRequests>('PAUSE', undefined, { jobId });
  }

  async resume(jobId: string): Promise<boolean> {
    return this.sendTypedBoolean<JobIpcRequests>('RESUME', undefined, { jobId });
  }

  async cancel(jobId: string): Promise<boolean> {
    return this.sendTypedBoolean<JobIpcRequests>('CANCEL', undefined, { jobId });
  }

  async retry(jobId: string): Promise<boolean> {
    return this.sendTypedBoolean<JobIpcRequests>('RETRY', undefined, { jobId });
  }

  async remove(jobId: string): Promise<boolean> {
    return this.sendTypedBoolean<JobIpcRequests>('DELETE', undefined, { jobId });
  }

  async clearCompleted(): Promise<{ cleared: number }> {
    return this.sendTypedMessage<JobIpcRequests, { cleared: number }>('CLEAR_COMPLETED', undefined, {});
  }

  async getMaxActive(): Promise<MaxActiveInfo> {
    return this.sendTypedMessage<JobIpcRequests, MaxActiveInfo>('GET_MAX_ACTIVE', undefined, {});
  }

  async setMaxActive(maxActive: number): Promise<{ maxActive: number }> {
    return this.sendTypedMessage<JobIpcRequests, { maxActive: number }>('SET_MAX_ACTIVE', undefined, { maxActive });
  }
}

export const jobService = new JobService();
