/**
 * Note store (example feature) — Zustand + immer.
 *
 * This is the canonical state-management pattern for a feature module:
 *  - state + actions in one store
 *  - immer middleware for safe immutable updates
 *  - selector-based subscriptions in components (only re-render on relevant change)
 */
import { create } from 'zustand';
import { immer } from 'zustand/middleware/immer';
import { Note } from '../../../shared/types/note.types';

export interface NoteState {
  notes: Note[];
  loading: boolean;
  selectedNoteId: string | undefined;

  setNotes: (notes: Note[]) => void;
  upsertNote: (note: Note) => void;
  removeNote: (id: string) => void;
  setLoading: (loading: boolean) => void;
  setSelectedNoteId: (id: string | undefined) => void;
}

export const useNoteStore = create<NoteState>()(
  immer((set) => ({
    notes: [],
    loading: false,
    selectedNoteId: undefined,

    setNotes: (notes) =>
      set((state) => {
        state.notes = notes;
      }),

    upsertNote: (note) =>
      set((state) => {
        const index = state.notes.findIndex((n) => n.id === note.id);
        if (index >= 0) {
          state.notes[index] = note;
        } else {
          state.notes.unshift(note);
        }
      }),

    removeNote: (id) =>
      set((state) => {
        state.notes = state.notes.filter((n) => n.id !== id);
        if (state.selectedNoteId === id) {
          state.selectedNoteId = undefined;
        }
      }),

    setLoading: (loading) =>
      set((state) => {
        state.loading = loading;
      }),

    setSelectedNoteId: (id) =>
      set((state) => {
        state.selectedNoteId = id;
      }),
  })),
);
