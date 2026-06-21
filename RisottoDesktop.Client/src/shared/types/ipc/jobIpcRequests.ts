/**
 * Type-safe IPC request payload map for the JOBS module (the Process Manager backend).
 */
export interface JobIpcRequests {
  GET_JOBS: Record<string, never>;
  PAUSE: { jobId: string };
  RESUME: { jobId: string };
  CANCEL: { jobId: string };
  RETRY: { jobId: string };
  DELETE: { jobId: string };
  CLEAR_COMPLETED: Record<string, never>;
  GET_MAX_ACTIVE: Record<string, never>;
  SET_MAX_ACTIVE: { maxActive: number };
}
