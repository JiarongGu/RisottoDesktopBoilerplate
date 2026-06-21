/**
 * Type-safe IPC request payload map for the UPDATE module (two-phase staged auto-update).
 */
export interface UpdateIpcRequests {
  CHECK: Record<string, never>;
  /** Download + extract + verify + stage the release; applies on next launch. */
  DOWNLOAD: { downloadUrl: string; version: string };
  GET_STATE: Record<string, never>;
}
