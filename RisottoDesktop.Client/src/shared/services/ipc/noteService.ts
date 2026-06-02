import { BaseModuleService } from '../baseModuleService';
import { Note, CreateNoteRequest, UpdateNoteRequest } from '../../types/note.types';
import { NoteIpcRequests } from '../../types/ipc/noteIpcRequests';

/**
 * Type-safe IPC client for the NOTE backend module (example feature).
 *
 * Extends BaseModuleService and uses `sendTypedMessage<NoteIpcRequests, T>` so the
 * payload for each action is validated against {@link NoteIpcRequests} at compile time.
 */
export class NoteService extends BaseModuleService {
  constructor() {
    super('NOTE');
  }

  async getAll(): Promise<Note[]> {
    return this.sendTypedArray<NoteIpcRequests, Note>('GET_ALL', undefined, {});
  }

  async getById(id: string): Promise<Note | undefined> {
    return this.sendTypedOptional<NoteIpcRequests, Note>('GET_BY_ID', undefined, { id });
  }

  async create(request: CreateNoteRequest): Promise<Note> {
    return this.sendTypedMessage<NoteIpcRequests, Note>('CREATE', undefined, {
      title: request.title,
      content: request.content,
    });
  }

  async update(request: UpdateNoteRequest): Promise<Note> {
    return this.sendTypedMessage<NoteIpcRequests, Note>('UPDATE', undefined, {
      id: request.id,
      title: request.title,
      content: request.content,
    });
  }

  async remove(id: string): Promise<boolean> {
    return this.sendTypedBoolean<NoteIpcRequests>('DELETE', undefined, { id });
  }
}
