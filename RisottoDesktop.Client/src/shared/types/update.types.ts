/**
 * Update domain types — mirror of RisottoDesktop.Modules.Update.Models.
 * Two-phase staged auto-update: the app stages + verifies; the native launcher applies on next start.
 */

export interface UpdateInfo {
  available: boolean;
  currentVersion: string;
  latestVersion?: string;
  notes?: string;
  downloadUrl?: string;
  sizeBytes?: number;
}

// camelCase phases (backend uses plain string constants).
export type UpdatePhase = 'idle' | 'checking' | 'downloading' | 'staged' | 'failed';

export interface UpdateState {
  phase: UpdatePhase;
  stagedVersion?: string;
  error?: string;
}
