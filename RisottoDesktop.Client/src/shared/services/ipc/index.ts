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
export * from './noteService';

// Import classes for creating singleton instances
import { SettingsService } from './settingsService';
import { LanguageService } from './languageService';
import { SystemService } from './systemService';
import { NoteService } from './noteService';

/**
 * Consolidated API with all IPC services
 */
export const api = {
  settings: new SettingsService(),
  language: new LanguageService(),
  system: new SystemService(),
  // Example feature module (boilerplate). Replace/extend with your own modules.
  note: new NoteService(),
} as const;

// Named singleton exports
export const settingsService = api.settings;
export const languageService = api.language;
export const systemService = api.system;
export const noteService = api.note;
