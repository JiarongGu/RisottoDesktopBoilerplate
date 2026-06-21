/**
 * Type-safe IPC request payload map for the DOWNLOAD module.
 */
export interface DownloadIpcRequests {
  /** Enqueue a download job; returns the created Job. */
  START: { url: string; fileName: string; expectedSha256?: string };
  LIST_MANAGED: Record<string, never>;
  CLEANUP_MANAGED: Record<string, never>;
}
