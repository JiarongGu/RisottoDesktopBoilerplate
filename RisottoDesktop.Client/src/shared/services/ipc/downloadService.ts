import { BaseModuleService } from '../baseModuleService';
import { Job } from '../../types/job.types';
import { DownloadJobParams, ManagedDownloadInfo, DownloadCleanupResult } from '../../types/download.types';
import { DownloadIpcRequests } from '../../types/ipc/downloadIpcRequests';

/**
 * Type-safe IPC client for the DOWNLOAD backend module.
 * Starting a download enqueues a durable Job (tracked by the Process Manager); progress arrives
 * via JOBS module events. Also manages the kept-downloads directory.
 */
export class DownloadService extends BaseModuleService {
  constructor() {
    super('DOWNLOAD');
  }

  /** Enqueue a download; returns the created Job (watch its progress via JOB_PROGRESS events). */
  async start(params: DownloadJobParams): Promise<Job> {
    return this.sendTypedMessage<DownloadIpcRequests, Job>('START', undefined, {
      url: params.url,
      fileName: params.fileName,
      expectedSha256: params.expectedSha256,
    });
  }

  async listManaged(): Promise<ManagedDownloadInfo[]> {
    return this.sendTypedArray<DownloadIpcRequests, ManagedDownloadInfo>('LIST_MANAGED', undefined, {});
  }

  async cleanupManaged(): Promise<DownloadCleanupResult> {
    return this.sendTypedMessage<DownloadIpcRequests, DownloadCleanupResult>('CLEANUP_MANAGED', undefined, {});
  }
}

export const downloadService = new DownloadService();
