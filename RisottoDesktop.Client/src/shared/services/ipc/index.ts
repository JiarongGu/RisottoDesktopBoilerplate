/**
 * Consolidated IPC Service API
 *
 * Each backend module has a typed client here. Add a new feature by creating a
 * `xxxService.ts` (extending BaseModuleService) and registering it on `api` below.
 */

// Re-export all services, types, and enums
export * from './settingsService';
export * from './languageService';
export * from './systemService';
export * from './jobService';
export * from './downloadService';
export * from './sqliteAdminService';
export * from './updateService';
export * from './aiService';
export * from './noteService';

// Import classes for creating singleton instances
import { SettingsService } from './settingsService';
import { LanguageService } from './languageService';
import { SystemService } from './systemService';
import { JobService } from './jobService';
import { DownloadService } from './downloadService';
import { SqliteAdminService } from './sqliteAdminService';
import { UpdateService } from './updateService';
import { AiService } from './aiService';
import { NoteService } from './noteService';

/**
 * Consolidated API with all IPC services
 */
export const api = {
  settings: new SettingsService(),
  language: new LanguageService(),
  system: new SystemService(),
  // Process system: durable job queue (Process Manager) + HTTP downloads.
  job: new JobService(),
  download: new DownloadService(),
  // Built-in SQLite management UI.
  sqliteAdmin: new SqliteAdminService(),
  // Two-phase staged auto-update.
  update: new UpdateService(),
  // AI engine (chat + endpoints).
  ai: new AiService(),
  // Example feature module (boilerplate). Replace/extend with your own modules.
  note: new NoteService(),
} as const;

// Named singleton exports
export const settingsService = api.settings;
export const languageService = api.language;
export const systemService = api.system;
export const jobService = api.job;
export const downloadService = api.download;
export const sqliteAdminService = api.sqliteAdmin;
export const updateService = api.update;
export const aiService = api.ai;
export const noteService = api.note;
