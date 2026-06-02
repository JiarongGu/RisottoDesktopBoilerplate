/**
 * Type-safe IPC request payload map for the NOTE module.
 *
 * Each key is a message `type` the backend NoteFacade handles, and the value is
 * the exact payload shape. `sendTypedMessage<NoteIpcRequests, T>(type, ...)` then
 * enforces — at compile time — that the payload matches the action.
 *
 * This is the pattern every feature module follows. Copy it for your own module.
 */
export interface NoteIpcRequests {
  GET_ALL: Record<string, never>;
  GET_BY_ID: { id: string };
  CREATE: { title: string; content?: string };
  UPDATE: { id: string; title?: string; content?: string };
  DELETE: { id: string };
}
