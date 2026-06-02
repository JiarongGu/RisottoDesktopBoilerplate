/**
 * Note module (example feature) public API.
 *
 * This module is a complete, end-to-end reference for building a feature:
 *   components/  — React UI
 *   operations/  — UI -> IPC -> store glue
 *   store/       — Zustand state
 * Backed by: shared/services/ipc/noteService.ts (+ noteIpcRequests.ts) and the
 * RisottoDesktop.Modules.Note backend module.
 *
 * Delete this whole folder when you start your own app.
 */
export { NotesView } from './components/NotesView';
export { useNoteStore } from './store/noteStore';
export * as noteOperations from './operations/noteOperations';
