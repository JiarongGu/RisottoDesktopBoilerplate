/**
 * Note operations (example feature).
 *
 * Operations are the bridge between UI and IPC: they call the typed `api.note`
 * client, update the Zustand store, surface errors via the shared error handler,
 * and show success notifications. Components call these — they don't call IPC directly.
 */
import { api } from '../../../shared/services/ipc';
import { handleError } from '../../../shared/utils/errorHandler';
import { notification } from '../../../shared/utils/notification';
import i18n from '../../../shared/services/i18n';
import { useNoteStore } from '../store/noteStore';

export async function loadNotes(): Promise<void> {
  const store = useNoteStore.getState();
  store.setLoading(true);
  try {
    const notes = await api.note.getAll();
    store.setNotes(notes);
  } catch (error) {
    handleError(error);
  } finally {
    store.setLoading(false);
  }
}

export async function createNote(title: string, content: string): Promise<boolean> {
  try {
    const note = await api.note.create({ title, content });
    // The backend also emits a NOTE/CREATED event; upserting here keeps the UI
    // instant even before the event round-trips.
    useNoteStore.getState().upsertNote(note);
    useNoteStore.getState().setSelectedNoteId(note.id);
    notification.success(i18n.t('note.created'));
    return true;
  } catch (error) {
    handleError(error);
    return false;
  }
}

export async function updateNote(id: string, title: string, content: string): Promise<boolean> {
  try {
    const note = await api.note.update({ id, title, content });
    useNoteStore.getState().upsertNote(note);
    notification.success(i18n.t('note.saved'));
    return true;
  } catch (error) {
    handleError(error);
    return false;
  }
}

export async function deleteNote(id: string): Promise<boolean> {
  try {
    await api.note.remove(id);
    useNoteStore.getState().removeNote(id);
    notification.success(i18n.t('note.deleted'));
    return true;
  } catch (error) {
    handleError(error);
    return false;
  }
}
