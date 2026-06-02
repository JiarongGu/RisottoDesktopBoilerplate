/**
 * Note domain types (example feature for the boilerplate).
 * Mirror of the backend RisottoDesktop.Modules.Note.Models.Note.
 */
export interface Note {
  id: string;
  title: string;
  content: string;
  /** ISO-8601 UTC timestamp */
  createdAt: string;
  /** ISO-8601 UTC timestamp */
  updatedAt: string;
}

export interface CreateNoteRequest {
  title: string;
  content?: string;
}

export interface UpdateNoteRequest {
  id: string;
  title?: string;
  content?: string;
}
