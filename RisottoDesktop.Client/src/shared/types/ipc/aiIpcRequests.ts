import { ChatRequest, SaveEndpointRequest } from '../ai.types';

/**
 * Type-safe IPC request payload map for the AI module.
 */
export interface AiIpcRequests {
  LIST_ENDPOINTS: Record<string, never>;
  SAVE_ENDPOINT: { endpoint: SaveEndpointRequest };
  DELETE_ENDPOINT: { id: string };
  /** Dispatch a chat turn; tokens stream back via AI.STREAM_DELTA events. */
  SEND: { request: ChatRequest };
}
